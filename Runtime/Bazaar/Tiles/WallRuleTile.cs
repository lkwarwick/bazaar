using UnityEngine;
using UnityEngine.Tilemaps;

namespace Bazaar
{
        /// <summary>
        /// A rule tile that checks for walls and their relation to floor tiles.
        /// </summary>
    [CreateAssetMenu(menuName = "Bazaar/Wall Rule Tile")]
    public class WallRuleTile : RuleTile<WallRuleTile.Neighbor>
    {
        /// <summary>
        /// The name of the floor tilemap to check against.
        /// </summary>
        public string floorTilemapName = "Floor";

        /// <summary>
        /// The neighbor conditions for the wall rule tile.
        /// </summary>
        public class Neighbor : RuleTile.TilingRule.Neighbor
        {
            /// <summary>
            /// Indicates that the neighboring tile is a floor tile.
            /// </summary>
            public const int Floor = 3;
            
            /// <summary>
            /// Indicates that the neighboring tile is not a floor tile.
            /// </summary>
            public const int NotFloor = 4;
        }

        /// <summary>
        /// Determines if the rule matches at the given position in the tilemap.
        /// </summary>
        /// <param name="rule">The tiling rule to check against.</param>
        /// <param name="position">The position in the tilemap to check.</param>
        /// <param name="tilemap">The tilemap containing the tiles.</param>
        /// <param name="transform">The transform matrix for the tile.</param>
        /// <returns>True if the rule matches at the given position, false otherwise.</returns>
        public override bool RuleMatches(TilingRule rule, Vector3Int position,
                                        ITilemap tilemap, ref Matrix4x4 transform)
        {
            Tilemap floor = FindFloor(tilemap);
            int count = Mathf.Min(rule.m_Neighbors.Count, rule.m_NeighborPositions.Count);

            for (int i = 0; i < count; i++)
            {
                int condition = rule.m_Neighbors[i];
                Vector3Int pos = GetOffsetPosition(position, rule.m_NeighborPositions[i]);

                if (condition == Neighbor.Floor || condition == Neighbor.NotFloor)
                {
                    bool hasFloor = floor != null && floor.HasTile(pos);
                    if (hasFloor != (condition == Neighbor.Floor)) return false;
                }
                else if (!RuleMatch(condition, tilemap.GetTile(pos))) return false;
            }

            transform = Matrix4x4.identity;
            return true;
        }

        Tilemap FindFloor(ITilemap tilemap)
        {
            var walls = tilemap.GetComponent<Tilemap>();
            if (walls == null) return null;

            var maps = walls.layoutGrid.GetComponentsInChildren<Tilemap>(true);
            foreach (var map in maps)
            {
                if (string.Equals(map.name.Trim(), floorTilemapName.Trim(),
                                System.StringComparison.OrdinalIgnoreCase))
                    return map;
            }

            var names = string.Join(", ", System.Array.ConvertAll(maps, m => m.name));
            return null;
        }
    }
}