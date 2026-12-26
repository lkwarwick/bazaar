using System;
using System.Collections.Generic;
using System.Reflection;
using Bazaar.TextCore;
using TMPro;
using UnityEditor;
using UnityEngine;
using UnityEngine.TextCore;
using UnityEngine.TextCore.Text;
using Object = UnityEngine.Object;

namespace Bazaar.Editor
{
    [CustomEditor(typeof(SpriteAssetCollection))]
    [CanEditMultipleObjects]
    internal sealed class SpriteAssetCollectionEditor : UnityEditor.Editor
    {
        public override void OnInspectorGUI()
        {
            foreach (Object targetObject in targets)
            {
                var collection = (SpriteAssetCollection)targetObject;
                if (collection.HasLegacySprites && collection.TryMigrateLegacySprites())
                {
                    EditorUtility.SetDirty(collection);
                }
            }

            serializedObject.Update();
            DrawPropertiesExcluding(
                serializedObject,
                "m_Script",
                "generatedSpriteAsset",
                "generatedTmpSpriteAsset",
                "legacySprites");
            serializedObject.ApplyModifiedProperties();

            var targetCollection = (SpriteAssetCollection)target;
            if (targetCollection.HasLegacySprites)
            {
                EditorGUILayout.HelpBox(
                    "The old sprite list could not be migrated. Resolve duplicate or empty sprite names before refreshing.",
                    MessageType.Error);
                EditorGUILayout.PropertyField(serializedObject.FindProperty("legacySprites"), new GUIContent("Unmigrated Sprites"), true);
            }

            EditorGUILayout.Space();
            using (new EditorGUI.DisabledScope(targets.Length != 1))
            {
                if (GUILayout.Button("Refresh Sprite Assets"))
                {
                    SpriteAssetCollectionGenerator.Refresh(targetCollection);
                }
            }

            using (new EditorGUI.DisabledScope(true))
            {
                EditorGUILayout.ObjectField(
                    "Generated UI Toolkit Sprite Asset",
                    ((SpriteAssetCollection)target).GeneratedSpriteAsset,
                    typeof(SpriteAsset),
                    allowSceneObjects: false);
                EditorGUILayout.ObjectField(
                    "Generated TMP Sprite Asset",
                    ((SpriteAssetCollection)target).GeneratedTmpSpriteAsset,
                    typeof(TMP_SpriteAsset),
                    allowSceneObjects: false);
            }
        }
    }

    internal static class SpriteAssetCollectionGenerator
    {
        private static readonly MethodInfo SetSpriteSheet = typeof(SpriteAsset)
            .GetProperty(nameof(SpriteAsset.spriteSheet))
            ?.GetSetMethod(nonPublic: true);
        private static readonly MethodInfo SetFaceInfoMethod = typeof(SpriteAsset)
            .GetProperty(nameof(SpriteAsset.faceInfo))
            ?.GetSetMethod(nonPublic: true);
        private static readonly FieldInfo TmpVersionField = typeof(TMP_SpriteAsset).GetField(
            "m_Version",
            BindingFlags.NonPublic | BindingFlags.Instance);

        private sealed class SpriteGroup
        {
            public Texture2D Texture;
            public readonly List<SpriteEntry> Sprites = new();
        }

        private readonly struct SpriteEntry
        {
            public SpriteEntry(
                string name,
                Sprite sprite,
                Rect glyphRect,
                float glyphWidth,
                float glyphHeight,
                float opaqueHeight,
                float opaqueCenterY)
            {
                Name = name;
                Sprite = sprite;
                GlyphRect = glyphRect;
                GlyphWidth = glyphWidth;
                GlyphHeight = glyphHeight;
                OpaqueHeight = opaqueHeight;
                OpaqueCenterY = opaqueCenterY;
            }

            public string Name { get; }
            public Sprite Sprite { get; }
            public Rect GlyphRect { get; }
            public float GlyphWidth { get; }
            public float GlyphHeight { get; }
            public float OpaqueHeight { get; }
            public float OpaqueCenterY { get; }
        }

        public static void Refresh(SpriteAssetCollection collection)
        {
            if (!collection.TryMigrateLegacySprites())
            {
                return;
            }

            string assetPath = AssetDatabase.GetAssetPath(collection);
            if (string.IsNullOrEmpty(assetPath))
            {
                Debug.LogError("Save the SpriteAssetCollection asset before refreshing it.", collection);
                return;
            }

            if (SetSpriteSheet == null)
            {
                Debug.LogError("Could not access the TextCore SpriteAsset sprite-sheet setter.", collection);
                return;
            }

            if (SetFaceInfoMethod == null)
            {
                Debug.LogError("Could not access the TextCore SpriteAsset face-info setter.", collection);
                return;
            }

            if (TmpVersionField == null)
            {
                Debug.LogError("Could not access the TMP_SpriteAsset version field.", collection);
                return;
            }

            if (!TryGetFontFaceInfo(collection.AlignmentFont, out FaceInfo fontFace))
            {
                return;
            }

            float scale = collection.SpriteScale;
            if (scale <= 0 || float.IsNaN(scale) || float.IsInfinity(scale))
            {
                Debug.LogError($"Invalid sprite scale '{scale}'. Scale must be a finite value greater than zero.", collection);
                return;
            }

            Shader spriteShader = Shader.Find("TextMeshPro/Sprite");
            if (spriteShader == null)
            {
                Debug.LogError("Could not find the TextMeshPro/Sprite shader.", collection);
                return;
            }

            if (!TryBuildGroups(collection.Sprites, collection.RemoveEmptyPixels, out List<SpriteGroup> groups))
            {
                return;
            }

            var serializedCollection = new SerializedObject(collection);
            SerializedProperty generatedAssetProperty = serializedCollection.FindProperty("generatedSpriteAsset");
            SpriteAsset generatedAsset = generatedAssetProperty.objectReferenceValue as SpriteAsset;
            SerializedProperty generatedTmpAssetProperty = serializedCollection.FindProperty("generatedTmpSpriteAsset");
            TMP_SpriteAsset generatedTmpAsset = generatedTmpAssetProperty.objectReferenceValue as TMP_SpriteAsset;

            if (generatedAsset == null || AssetDatabase.GetAssetPath(generatedAsset) != assetPath)
            {
                generatedAsset = ScriptableObject.CreateInstance<SpriteAsset>();
                generatedAsset.name = collection.name;
                AssetDatabase.AddObjectToAsset(generatedAsset, collection);
                generatedAssetProperty.objectReferenceValue = generatedAsset;
            }

            if (generatedTmpAsset == null || AssetDatabase.GetAssetPath(generatedTmpAsset) != assetPath)
            {
                generatedTmpAsset = ScriptableObject.CreateInstance<TMP_SpriteAsset>();
                AssetDatabase.AddObjectToAsset(generatedTmpAsset, collection);
                generatedTmpAssetProperty.objectReferenceValue = generatedTmpAsset;
            }

            generatedTmpAsset.name = collection.name;
            serializedCollection.ApplyModifiedProperties();

            RemoveGeneratedChildren(generatedAsset, assetPath);
            RemoveGeneratedChildren(generatedTmpAsset, assetPath);
            generatedAsset.fallbackSpriteAssets = new List<SpriteAsset>();
            generatedTmpAsset.fallbackSpriteAssets = new List<TMP_SpriteAsset>();

            PopulateSpriteAsset(generatedAsset, groups[0], spriteShader, fontFace, scale, assetPath);
            PopulateTmpSpriteAsset(generatedTmpAsset, groups[0], spriteShader, fontFace, scale, assetPath);

            for (int groupIndex = 1; groupIndex < groups.Count; groupIndex++)
            {
                SpriteGroup group = groups[groupIndex];
                var fallbackAsset = ScriptableObject.CreateInstance<SpriteAsset>();
                fallbackAsset.name = $"{collection.name} Sprites {groupIndex + 1}";
                AssetDatabase.AddObjectToAsset(fallbackAsset, collection);
                PopulateSpriteAsset(fallbackAsset, group, spriteShader, fontFace, scale, assetPath);
                generatedAsset.fallbackSpriteAssets.Add(fallbackAsset);

                var tmpFallbackAsset = ScriptableObject.CreateInstance<TMP_SpriteAsset>();
                tmpFallbackAsset.name = $"{collection.name} Sprites {groupIndex + 1}";
                AssetDatabase.AddObjectToAsset(tmpFallbackAsset, collection);
                PopulateTmpSpriteAsset(tmpFallbackAsset, group, spriteShader, fontFace, scale, assetPath);
                generatedTmpAsset.fallbackSpriteAssets.Add(tmpFallbackAsset);
            }

            generatedAsset.UpdateLookupTables();
            generatedTmpAsset.UpdateLookupTables();
            EditorUtility.SetDirty(generatedAsset);
            EditorUtility.SetDirty(generatedTmpAsset);
            EditorUtility.SetDirty(collection);
            AssetDatabase.SaveAssets();
        }

        private static bool TryBuildGroups(
            IReadOnlyDictionary<string, Sprite> sprites,
            bool removeEmptyPixels,
            out List<SpriteGroup> groups)
        {
            groups = new List<SpriteGroup>();
            var groupsByTexture = new Dictionary<Texture2D, SpriteGroup>();
            var names = new HashSet<string>(StringComparer.OrdinalIgnoreCase);

            foreach (KeyValuePair<string, Sprite> entry in sprites)
            {
                string name = entry.Key;
                Sprite sprite = entry.Value;
                if (sprite == null)
                {
                    continue;
                }

                if (string.IsNullOrWhiteSpace(name) || !names.Add(name))
                {
                    Debug.LogError($"Sprite name '{name}' is empty or duplicated. Sprite names must be unique.", sprite);
                    return false;
                }

                Texture2D texture = sprite.texture;
                if (texture == null)
                {
                    Debug.LogError($"Sprite '{name}' has no texture.", sprite);
                    return false;
                }

                if (!texture.isReadable)
                {
                    Debug.LogError($"Sprite '{name}' has no readable texture. Enable Read/Write to align it.", sprite);
                    return false;
                }

                if (!TryGetOpaqueBounds(sprite, removeEmptyPixels, out Rect opaqueBounds))
                {
                    Debug.LogWarning($"Sprite '{name}' has no visible pixels. Skipping.", sprite);
                    continue;
                }

                Rect sourceRect = sprite.textureRect;
                Rect glyphRect = removeEmptyPixels ? opaqueBounds : sourceRect;
                float glyphWidth = removeEmptyPixels ? opaqueBounds.width : sprite.rect.width;
                float glyphHeight = removeEmptyPixels ? opaqueBounds.height : sprite.rect.height;
                float opaqueHeight = opaqueBounds.height;
                float opaqueCenterY = removeEmptyPixels
                    ? opaqueBounds.height * 0.5f
                    : opaqueBounds.center.y - sourceRect.y;

                if (!groupsByTexture.TryGetValue(texture, out SpriteGroup group))
                {
                    group = new SpriteGroup { Texture = texture };
                    groupsByTexture.Add(texture, group);
                    groups.Add(group);
                }

                group.Sprites.Add(new SpriteEntry(
                    name,
                    sprite,
                    glyphRect,
                    glyphWidth,
                    glyphHeight,
                    opaqueHeight,
                    opaqueCenterY));
            }

            groups.RemoveAll(group => group.Sprites.Count == 0);
            if (groups.Count == 0)
            {
                Debug.LogError("Add at least one sprite before refreshing the SpriteAssetCollection.");
                return false;
            }

            return true;
        }

        private static void PopulateSpriteAsset(
            SpriteAsset spriteAsset,
            SpriteGroup group,
            Shader spriteShader,
            FaceInfo fontFace,
            float scale,
            string assetPath)
        {
            SetSpriteSheetInfo(spriteAsset, group.Texture);
            SetFaceInfo(spriteAsset, fontFace);

            Material material = spriteAsset.material;
            if (material == null || AssetDatabase.GetAssetPath(material) != assetPath)
            {
                material = new Material(spriteShader);
                AssetDatabase.AddObjectToAsset(material, assetPath);
                spriteAsset.material = material;
            }

            material.shader = spriteShader;
            material.mainTexture = group.Texture;
            material.name = $"{spriteAsset.name} Material";

            spriteAsset.spriteCharacterTable.Clear();
            spriteAsset.spriteGlyphTable.Clear();
            spriteAsset.fallbackSpriteAssets = new List<SpriteAsset>();

            float ascent = fontFace.ascentLine - fontFace.baseline;
            float descent = fontFace.descentLine - fontFace.baseline;
            float capHeight = fontFace.capLine - fontFace.baseline;
            if (capHeight <= 0)
            {
                capHeight = ascent;
            }

            float lineCenter = (ascent + descent) * 0.5f;

            for (int spriteIndex = 0; spriteIndex < group.Sprites.Count; spriteIndex++)
            {
                SpriteEntry entry = group.Sprites[spriteIndex];
                Sprite sprite = entry.Sprite;
                Rect rect = entry.GlyphRect;
                float spriteHeight = entry.GlyphHeight;
                float glyphScale = capHeight * spriteHeight / (ascent * entry.OpaqueHeight);
                float bearingY = spriteHeight - entry.OpaqueCenterY +
                                 lineCenter * spriteHeight / (ascent * glyphScale * scale);
                var glyph = new SpriteGlyph(
                    (uint)spriteIndex,
                    new GlyphMetrics(
                        entry.GlyphWidth,
                        spriteHeight,
                        0,
                        bearingY,
                        entry.GlyphWidth),
                    new GlyphRect(
                        Mathf.RoundToInt(rect.x),
                        Mathf.RoundToInt(rect.y),
                        Mathf.RoundToInt(rect.width),
                        Mathf.RoundToInt(rect.height)),
                    glyphScale,
                    0)
                {
                    sprite = sprite
                };
                var character = new SpriteCharacter(0xFFFE, spriteAsset, glyph)
                {
                    name = entry.Name,
                    scale = scale
                };

                spriteAsset.spriteGlyphTable.Add(glyph);
                spriteAsset.spriteCharacterTable.Add(character);
            }

            spriteAsset.UpdateLookupTables();
            EditorUtility.SetDirty(spriteAsset);
            EditorUtility.SetDirty(material);
        }

        private static void PopulateTmpSpriteAsset(
            TMP_SpriteAsset spriteAsset,
            SpriteGroup group,
            Shader spriteShader,
            FaceInfo fontFace,
            float scale,
            string assetPath)
        {
            spriteAsset.spriteSheet = group.Texture;
            TmpVersionField.SetValue(spriteAsset, "1.1.0");

            Material material = spriteAsset.material;
            if (material == null || AssetDatabase.GetAssetPath(material) != assetPath)
            {
                material = new Material(spriteShader);
                AssetDatabase.AddObjectToAsset(material, assetPath);
                spriteAsset.material = material;
            }

            material.shader = spriteShader;
            material.mainTexture = group.Texture;
            material.name = $"{spriteAsset.name} Material";

            spriteAsset.spriteCharacterTable.Clear();
            spriteAsset.spriteGlyphTable.Clear();
            spriteAsset.fallbackSpriteAssets = new List<TMP_SpriteAsset>();

            float ascent = fontFace.ascentLine - fontFace.baseline;
            float descent = fontFace.descentLine - fontFace.baseline;
            float capHeight = fontFace.capLine - fontFace.baseline;
            if (capHeight <= 0)
            {
                capHeight = ascent;
            }

            float lineCenter = (ascent + descent) * 0.5f;

            for (int spriteIndex = 0; spriteIndex < group.Sprites.Count; spriteIndex++)
            {
                SpriteEntry entry = group.Sprites[spriteIndex];
                float spriteHeight = entry.GlyphHeight;
                float glyphScale = capHeight * spriteHeight / (ascent * entry.OpaqueHeight);
                float bearingY = spriteHeight - entry.OpaqueCenterY +
                                 lineCenter * spriteHeight / (ascent * glyphScale * scale);
                var glyph = new TMP_SpriteGlyph
                {
                    index = (uint)spriteIndex,
                    sprite = entry.Sprite,
                    glyphRect = new GlyphRect(
                        Mathf.RoundToInt(entry.GlyphRect.x),
                        Mathf.RoundToInt(entry.GlyphRect.y),
                        Mathf.RoundToInt(entry.GlyphRect.width),
                        Mathf.RoundToInt(entry.GlyphRect.height)),
                    metrics = new GlyphMetrics(
                        entry.GlyphWidth,
                        spriteHeight,
                        0,
                        bearingY,
                        entry.GlyphWidth),
                    scale = glyphScale
                };
                var character = new TMP_SpriteCharacter
                {
                    name = entry.Name,
                    unicode = (uint)(0xFFFE + spriteIndex),
                    glyphIndex = (uint)spriteIndex,
                    scale = scale
                };

                spriteAsset.spriteGlyphTable.Add(glyph);
                spriteAsset.spriteCharacterTable.Add(character);
            }

            spriteAsset.UpdateLookupTables();
            EditorUtility.SetDirty(spriteAsset);
            EditorUtility.SetDirty(material);
        }

        private static bool TryGetFontFaceInfo(Font font, out FaceInfo faceInfo)
        {
            faceInfo = default;
            if (font == null)
            {
                Debug.LogError("Assign an alignment font before refreshing the SpriteAssetCollection.");
                return false;
            }

            int pointSize = Mathf.Max(1, font.fontSize);
            font.RequestCharactersInTexture("Hg", pointSize, FontStyle.Normal);
            if (!font.GetCharacterInfo('H', out CharacterInfo capCharacter, pointSize, FontStyle.Normal) ||
                !font.GetCharacterInfo('g', out CharacterInfo descenderCharacter, pointSize, FontStyle.Normal))
            {
                Debug.LogError($"Could not read cap-height metrics from alignment font '{font.name}'.", font);
                return false;
            }

            float ascent = capCharacter.maxY;
            float descent = Mathf.Min(0, descenderCharacter.minY);
            faceInfo = new FaceInfo
            {
                familyName = font.name,
                styleName = "Regular",
                pointSize = pointSize,
                scale = 1,
                unitsPerEM = pointSize,
                lineHeight = ascent - descent,
                ascentLine = ascent,
                capLine = capCharacter.maxY,
                baseline = 0,
                descentLine = descent
            };

            if (faceInfo.pointSize <= 0 || faceInfo.ascentLine <= faceInfo.baseline)
            {
                Debug.LogError($"Alignment font '{font.name}' has invalid face metrics.", font);
                return false;
            }

            return true;
        }

        private static bool TryGetOpaqueBounds(Sprite sprite, bool removeEmptyPixels, out Rect opaqueBounds)
        {
            opaqueBounds = default;
            if (sprite.rect.height <= 0)
            {
                return false;
            }

            Rect textureRect = sprite.textureRect;
            Color32[] pixels = sprite.texture.GetPixels32();
            int xMin = Mathf.FloorToInt(textureRect.x);
            int yMin = Mathf.FloorToInt(textureRect.y);
            int xMax = Mathf.CeilToInt(textureRect.xMax) - 1;
            int yMax = Mathf.CeilToInt(textureRect.yMax) - 1;

            if (removeEmptyPixels)
            {
                while (xMin <= xMax && yMin <= yMax)
                {
                    bool removeLeft = IsTransparentColumn(pixels, sprite.texture.width, xMin, yMin, yMax);
                    bool removeRight = IsTransparentColumn(pixels, sprite.texture.width, xMax, yMin, yMax);
                    bool removeBottom = IsTransparentRow(pixels, sprite.texture.width, yMin, xMin, xMax);
                    bool removeTop = IsTransparentRow(pixels, sprite.texture.width, yMax, xMin, xMax);

                    if (!removeLeft && !removeRight && !removeBottom && !removeTop)
                    {
                        break;
                    }

                    if (removeLeft)
                    {
                        xMin++;
                    }

                    if (removeRight)
                    {
                        xMax--;
                    }

                    if (removeBottom)
                    {
                        yMin++;
                    }

                    if (removeTop)
                    {
                        yMax--;
                    }
                }

                if (xMin > xMax || yMin > yMax)
                {
                    return false;
                }

                opaqueBounds = new Rect(xMin, yMin, xMax - xMin + 1, yMax - yMin + 1);
                return true;
            }

            int visibleXMin = xMax + 1;
            int visibleXMax = xMin - 1;
            int visibleYMin = yMax + 1;
            int visibleYMax = yMin - 1;
            for (int y = yMin; y <= yMax; y++)
            {
                for (int x = xMin; x <= xMax; x++)
                {
                    if (pixels[y * sprite.texture.width + x].a == 0)
                    {
                        continue;
                    }

                    visibleXMin = Mathf.Min(visibleXMin, x);
                    visibleXMax = Mathf.Max(visibleXMax, x);
                    visibleYMin = Mathf.Min(visibleYMin, y);
                    visibleYMax = Mathf.Max(visibleYMax, y);
                }
            }

            if (visibleXMax < visibleXMin || visibleYMax < visibleYMin)
            {
                return false;
            }

            opaqueBounds = new Rect(
                visibleXMin,
                visibleYMin,
                visibleXMax - visibleXMin + 1,
                visibleYMax - visibleYMin + 1);
            return true;
        }

        private static bool IsTransparentColumn(Color32[] pixels, int textureWidth, int x, int yMin, int yMax)
        {
            for (int y = yMin; y <= yMax; y++)
            {
                if (pixels[y * textureWidth + x].a != 0)
                {
                    return false;
                }
            }

            return true;
        }

        private static bool IsTransparentRow(Color32[] pixels, int textureWidth, int y, int xMin, int xMax)
        {
            for (int x = xMin; x <= xMax; x++)
            {
                if (pixels[y * textureWidth + x].a != 0)
                {
                    return false;
                }
            }

            return true;
        }

        private static bool SetFaceInfo(SpriteAsset spriteAsset, FaceInfo faceInfo)
        {
            if (SetFaceInfoMethod == null)
            {
                return false;
            }

            SetFaceInfoMethod.Invoke(spriteAsset, new object[] { faceInfo });
            return true;
        }

        private static void RemoveGeneratedChildren(SpriteAsset generatedAsset, string assetPath)
        {
            if (generatedAsset.fallbackSpriteAssets == null)
            {
                return;
            }

            foreach (SpriteAsset fallbackAsset in generatedAsset.fallbackSpriteAssets)
            {
                if (fallbackAsset == null || AssetDatabase.GetAssetPath(fallbackAsset) != assetPath)
                {
                    continue;
                }

                RemoveGeneratedChild(fallbackAsset, fallbackAsset.material, assetPath);
            }
        }

        private static void RemoveGeneratedChildren(TMP_SpriteAsset generatedAsset, string assetPath)
        {
            if (generatedAsset.fallbackSpriteAssets == null)
            {
                return;
            }

            foreach (TMP_SpriteAsset fallbackAsset in generatedAsset.fallbackSpriteAssets)
            {
                if (fallbackAsset == null || AssetDatabase.GetAssetPath(fallbackAsset) != assetPath)
                {
                    continue;
                }

                RemoveGeneratedChild(fallbackAsset, fallbackAsset.material, assetPath);
            }
        }

        private static void RemoveGeneratedChild(Object generatedAsset, Material material, string assetPath)
        {
            if (material != null && AssetDatabase.GetAssetPath(material) == assetPath)
            {
                AssetDatabase.RemoveObjectFromAsset(material);
                Object.DestroyImmediate(material, allowDestroyingAssets: true);
            }

            AssetDatabase.RemoveObjectFromAsset(generatedAsset);
            Object.DestroyImmediate(generatedAsset, allowDestroyingAssets: true);
        }

        private static void SetSpriteSheetInfo(SpriteAsset spriteAsset, Texture2D spriteSheet)
        {
            SetSpriteSheet.Invoke(spriteAsset, new object[] { spriteSheet });
        }
    }
}
