using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.TextCore;

namespace Bazaar.TextMeshPro
{
    /// <summary>
    /// Creates and caches TextMeshPro sprite assets aligned to a text component's font.
    /// </summary>
    public sealed class SpriteAssetCache
    {
        /// <summary>
        /// Shared cache for typical application-wide use.
        /// </summary>
        public static SpriteAssetCache Shared { get; } = new();

        private readonly Dictionary<string, TMP_SpriteAsset> cachedAssets = new();

        /// <summary>
        /// Gets a cached sprite asset or creates one, scaling visible sprite pixels to the font cap height.
        /// </summary>
        /// <param name="textComponent">Text whose font metrics determine sprite size and alignment.</param>
        /// <param name="scale">Multiplier applied after matching visible sprite height to the font cap height.</param>
        /// <param name="sprites">Sprites and names to include in the asset.</param>
        public TMP_SpriteAsset GetOrCreate(TMP_Text textComponent, float scale = 1f, params (Sprite sprite, string name)[] sprites)
        {
            if (textComponent == null || textComponent.font == null)
            {
                Debug.LogError("TextComponent or its font is null. Cannot create TMP_SpriteAsset.");
                return null;
            }

            if (scale <= 0 || float.IsNaN(scale) || float.IsInfinity(scale))
            {
                Debug.LogError($"Invalid sprite scale '{scale}'. Scale must be a finite value greater than zero.");
                return null;
            }

            if (sprites == null || sprites.Length == 0)
            {
                Debug.LogError("No sprites provided. Cannot create TMP_SpriteAsset.");
                return null;
            }

            Sprite firstSprite = sprites[0].sprite;
            if (firstSprite == null)
            {
                Debug.LogError("First sprite is null. Cannot create TMP_SpriteAsset.");
                return null;
            }

            FaceInfo fontFace = textComponent.font.faceInfo;
            float ascent = fontFace.ascentLine - fontFace.baseline;
            float descent = fontFace.descentLine - fontFace.baseline;
            float capHeight = fontFace.capLine - fontFace.baseline;
            if (fontFace.pointSize <= 0 || ascent <= 0)
            {
                Debug.LogError($"Font '{textComponent.font.name}' has invalid face metrics. Cannot align sprite glyphs.");
                return null;
            }

            if (capHeight <= 0)
            {
                capHeight = ascent;
            }

            float lineCenter = (ascent + descent) * 0.5f;
            string cacheKey = GenerateCacheKey(sprites, scale, fontFace);
            if (cachedAssets.TryGetValue(cacheKey, out TMP_SpriteAsset cachedAsset))
            {
                if (cachedAsset != null)
                {
                    return cachedAsset;
                }

                cachedAssets.Remove(cacheKey);
            }

            foreach (var (sprite, _) in sprites)
            {
                if (sprite != null && (sprite.texture == null || !sprite.texture.isReadable))
                {
                    Debug.LogError($"Sprite '{sprite.name}' has no readable texture. Cannot align it to the font.");
                    return null;
                }
            }

            Shader spriteShader = Shader.Find("TextMeshPro/Sprite");
            if (spriteShader == null)
            {
                Debug.LogError("Could not find the TextMeshPro/Sprite shader.");
                return null;
            }

            TMP_SpriteAsset spriteAsset = ScriptableObject.CreateInstance<TMP_SpriteAsset>();
            spriteAsset.spriteSheet = firstSprite.texture;

            Material spriteMaterial = new Material(spriteShader)
            {
                mainTexture = firstSprite.texture
            };
            spriteAsset.material = spriteMaterial;

            var versionField = typeof(TMP_SpriteAsset).GetField(
                "m_Version",
                global::System.Reflection.BindingFlags.NonPublic | global::System.Reflection.BindingFlags.Instance);
            versionField?.SetValue(spriteAsset, "1.1.0");

            for (int i = 0; i < sprites.Length; i++)
            {
                var (sprite, name) = sprites[i];
                if (sprite == null)
                {
                    Debug.LogWarning($"Sprite at index {i} is null. Skipping.");
                    continue;
                }

                if (!TryGetOpaqueBounds(sprite, out float opaqueHeight, out float opaqueCenterY))
                {
                    Debug.LogWarning($"Sprite '{sprite.name}' has no visible pixels. Skipping.");
                    continue;
                }

                float spriteHeight = sprite.rect.height;
                float glyphScale = capHeight * spriteHeight / (ascent * opaqueHeight);
                // TMP scales fallback sprites to the font ascent; compensate and align visible pixels to the line center.
                float bearingY = spriteHeight - opaqueCenterY + (lineCenter * spriteHeight / (ascent * glyphScale * scale));

                var spriteGlyph = new TMP_SpriteGlyph
                {
                    index = (uint)i,
                    sprite = sprite,
                    glyphRect = new GlyphRect(
                        (int)sprite.rect.x,
                        (int)sprite.rect.y,
                        (int)sprite.rect.width,
                        (int)sprite.rect.height),
                    metrics = new GlyphMetrics(
                        sprite.rect.width,
                        sprite.rect.height,
                        0,
                        bearingY,
                        sprite.rect.width),
                    scale = glyphScale
                };

                var spriteCharacter = new TMP_SpriteCharacter
                {
                    name = name,
                    unicode = (uint)(0xFFFE + i),
                    glyphIndex = (uint)i,
                    scale = scale
                };

                spriteAsset.spriteGlyphTable.Add(spriteGlyph);
                spriteAsset.spriteCharacterTable.Add(spriteCharacter);
            }

            spriteAsset.UpdateLookupTables();
            cachedAssets[cacheKey] = spriteAsset;
            return spriteAsset;
        }

        /// <summary>
        /// Assigns a sprite asset to a text component, using it as a fallback if a primary asset is already set.
        /// </summary>
        public void AssignToText(TMP_Text textComponent, TMP_SpriteAsset spriteAsset)
        {
            if (textComponent == null)
            {
                Debug.LogError("TextComponent is null.");
                return;
            }

            if (spriteAsset == null)
            {
                Debug.LogError("SpriteAsset is null.");
                return;
            }

            if (textComponent.spriteAsset == null)
            {
                textComponent.spriteAsset = spriteAsset;
                return;
            }

            var fallbacks = textComponent.spriteAsset.fallbackSpriteAssets;
            if (fallbacks == null)
            {
                fallbacks = new List<TMP_SpriteAsset>();
                textComponent.spriteAsset.fallbackSpriteAssets = fallbacks;
            }

            if (!fallbacks.Contains(spriteAsset))
            {
                fallbacks.Add(spriteAsset);
            }
        }

        /// <summary>
        /// Destroys cached assets and materials. Call only when no text component is using them.
        /// </summary>
        public void Clear()
        {
            foreach (TMP_SpriteAsset spriteAsset in cachedAssets.Values)
            {
                if (spriteAsset == null)
                {
                    continue;
                }

                DestroyGeneratedObject(spriteAsset.material);
                DestroyGeneratedObject(spriteAsset);
            }

            cachedAssets.Clear();
        }

        private static bool TryGetOpaqueBounds(Sprite sprite, out float opaqueHeight, out float opaqueCenterY)
        {
            opaqueHeight = 0;
            opaqueCenterY = 0;
            if (sprite.rect.height <= 0)
            {
                return false;
            }

            Rect textureRect = sprite.textureRect;
            Color32[] pixels = sprite.texture.GetPixels32();
            int xMin = Mathf.FloorToInt(textureRect.x);
            int yMin = Mathf.FloorToInt(textureRect.y);
            int xMax = Mathf.CeilToInt(textureRect.xMax);
            int yMax = Mathf.CeilToInt(textureRect.yMax);
            int visibleYMin = yMax;
            int visibleYMax = yMin - 1;

            for (int y = yMin; y < yMax; y++)
            {
                for (int x = xMin; x < xMax; x++)
                {
                    if (pixels[y * sprite.texture.width + x].a == 0)
                    {
                        continue;
                    }

                    visibleYMin = Mathf.Min(visibleYMin, y);
                    visibleYMax = Mathf.Max(visibleYMax, y);
                }
            }

            if (visibleYMax < visibleYMin)
            {
                return false;
            }

            opaqueHeight = visibleYMax - visibleYMin + 1;
            opaqueCenterY = (visibleYMin + visibleYMax + 1) * 0.5f - textureRect.y;
            return true;
        }

        private static void DestroyGeneratedObject(Object generatedObject)
        {
            if (generatedObject == null)
            {
                return;
            }

            if (Application.isPlaying)
            {
                Object.Destroy(generatedObject);
            }
            else
            {
                Object.DestroyImmediate(generatedObject);
            }
        }

        private static string GenerateCacheKey((Sprite sprite, string name)[] sprites, float scale, FaceInfo fontFace)
        {
            var keyParts = new List<string>
            {
                scale.ToString("R", global::System.Globalization.CultureInfo.InvariantCulture),
                fontFace.ascentLine.ToString("R", global::System.Globalization.CultureInfo.InvariantCulture),
                fontFace.descentLine.ToString("R", global::System.Globalization.CultureInfo.InvariantCulture),
                fontFace.capLine.ToString("R", global::System.Globalization.CultureInfo.InvariantCulture),
                fontFace.baseline.ToString("R", global::System.Globalization.CultureInfo.InvariantCulture)
            };

            foreach (var (sprite, name) in sprites)
            {
                if (sprite != null && sprite.texture != null)
                {
                    Rect rect = sprite.rect;
                    keyParts.Add($"{sprite.texture.name}_{sprite.name}_{name}_{rect.x}_{rect.y}_{rect.width}_{rect.height}");
                }
            }

            return string.Join("|", keyParts);
        }
    }
}
