using System;
using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.Serialization;
using UnityEngine.TextCore.Text;

namespace Bazaar.TextCore
{
    /// <summary>
    /// Source sprites and alignment settings for editor-generated TextCore and TMP sprite assets.
    /// </summary>
    [CreateAssetMenu(fileName = "SpriteAssetCollection", menuName = "Bazaar/TextCore/Sprite Asset Collection")]
    public sealed class SpriteAssetCollection : ScriptableObject
    {
        [SerializeField] private Dictionary<string, Sprite> spritesByName = new();
        [SerializeField, Tooltip("Font whose metrics are used to align the generated sprites.")]
        private Font alignmentFont;
        [SerializeField, Min(0.01f), Tooltip("Scale applied to each generated sprite character.")]
        private float spriteScale = 1f;
        [SerializeField, Tooltip("Trim fully transparent rows and columns from generated glyphs without changing source sprites.")]
        private bool removeEmptyPixels;
        [FormerlySerializedAs("sprites"), SerializeField, HideInInspector]
        private List<Sprite> legacySprites = new();
        [SerializeField, HideInInspector] private SpriteAsset generatedSpriteAsset;
        [SerializeField, HideInInspector] private TMP_SpriteAsset generatedTmpSpriteAsset;

        public IReadOnlyDictionary<string, Sprite> Sprites => spritesByName;
        public Font AlignmentFont => alignmentFont;
        public float SpriteScale => spriteScale;
        public bool RemoveEmptyPixels => removeEmptyPixels;
        public SpriteAsset GeneratedSpriteAsset => generatedSpriteAsset;
        public TMP_SpriteAsset GeneratedTmpSpriteAsset => generatedTmpSpriteAsset;
        public bool HasLegacySprites => legacySprites != null && legacySprites.Count > 0;

        public bool TryMigrateLegacySprites()
        {
            if (!HasLegacySprites)
            {
                return true;
            }

            spritesByName ??= new Dictionary<string, Sprite>();
            var keys = new HashSet<string>(spritesByName.Keys, StringComparer.OrdinalIgnoreCase);
            var entries = new List<KeyValuePair<string, Sprite>>(legacySprites.Count);
            foreach (Sprite sprite in legacySprites)
            {
                if (sprite == null)
                {
                    continue;
                }

                string key = sprite.name;
                if (string.IsNullOrWhiteSpace(key) || !keys.Add(key))
                {
                    Debug.LogError(
                        $"Cannot migrate the old sprite list because '{key}' is empty or duplicates another key. Resolve the names and refresh again.",
                        this);
                    return false;
                }

                entries.Add(new KeyValuePair<string, Sprite>(key, sprite));
            }

            foreach (KeyValuePair<string, Sprite> entry in entries)
            {
                spritesByName.Add(entry.Key, entry.Value);
            }

            legacySprites.Clear();
            return true;
        }
    }
}
