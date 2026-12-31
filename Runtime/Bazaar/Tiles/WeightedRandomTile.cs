using System;
using UnityEngine;
using UnityEngine.Tilemaps;

namespace Bazaar
{
    /// <summary>A sprite and its relative selection weight.</summary>
    [Serializable]
    public struct WeightedTileSprite
    {
        /// <summary>The sprite to render; null produces an empty tile.</summary>
        public Sprite Sprite;

        /// <summary>The relative probability of selecting this sprite.</summary>
        public int Weight;
    }

    /// <summary>A tile that selects a weighted sprite deterministically by cell position.</summary>
    [CreateAssetMenu(menuName = "Bazaar/Weighted Random Tile")]
    public class WeightedRandomTile : Tile
    {
        /// <summary>The sprites and their selection weights.</summary>
        public WeightedTileSprite[] Sprites;

        /// <inheritdoc/>
        public override void GetTileData(Vector3Int position, ITilemap tilemap, ref TileData tileData)
        {
            base.GetTileData(position, tilemap, ref tileData);

            if (Sprites == null) return;

            long totalWeight = 0;
            foreach (var sprite in Sprites)
            {
                if (sprite.Weight > 0) totalWeight += sprite.Weight;
            }

            if (totalWeight == 0) return;

            var seed = unchecked(position.x * 73856093 ^ position.y * 19349663 ^ position.z * 83492791);
            var selection = new System.Random(seed).NextDouble() * totalWeight;
            foreach (var sprite in Sprites)
            {
                if (sprite.Weight <= 0) continue;

                selection -= sprite.Weight;
                if (selection < 0)
                {
                    tileData.sprite = sprite.Sprite;
                    return;
                }
            }
        }
    }
}
