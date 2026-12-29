using UnityEngine;

namespace Bazaar
{
    public static class Vector2Extensions
    {
        /// <summary>
        /// Converts a Vector2 direction to the nearest cardinal direction (Vector2Int).
        /// </summary>
        /// <param name="direction">The input Vector2 direction.</param>
        /// <returns>The nearest cardinal direction as a Vector2Int.</returns>
        public static Vector2Int ToCardinalDirection(this Vector2 direction)
        {
            if (direction == Vector2.zero)
                return Vector2Int.zero;

            if (Mathf.Abs(direction.x) >= Mathf.Abs(direction.y))
                return direction.x >= 0f ? Vector2Int.right : Vector2Int.left;

            return direction.y >= 0f ? Vector2Int.up : Vector2Int.down;
        }

        public static string ToCardinalDirectionString(this Vector2 direction)
        {
            Vector2Int cardinal = direction.ToCardinalDirection();
            if (cardinal == Vector2Int.up) return "Up";
            if (cardinal == Vector2Int.down) return "Down";
            if (cardinal == Vector2Int.left) return "Left";
            if (cardinal == Vector2Int.right) return "Right";
            return "None";
        }
    }
}