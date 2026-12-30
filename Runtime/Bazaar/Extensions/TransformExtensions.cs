using System;
using System.Collections.Generic;
using UnityEngine;

namespace Bazaar
{
    /// <summary>
    /// Extension methods for working with transforms.
    /// </summary>
    public static class TransformExtensions
    {
        /// <summary>
        /// Finds the closest non-null MonoBehaviour in world space.
        /// </summary>
        /// <typeparam name="T">The component type to search for.</typeparam>
        /// <param name="transform">The transform to measure from.</param>
        /// <param name="monoBehaviours">The candidates to compare.</param>
        /// <returns>The closest candidate, or null when the list contains no valid candidates.</returns>
        /// <exception cref="ArgumentNullException">The transform or candidate list is null.</exception>
        public static T GetClosest<T>(this Transform transform, List<T> monoBehaviours) where T : MonoBehaviour
        {
            if (transform == null)
                throw new ArgumentNullException(nameof(transform));
            if (monoBehaviours == null)
                throw new ArgumentNullException(nameof(monoBehaviours));

            T closest = null;
            var closestDistanceSquared = Mathf.Infinity;
            var position = transform.position;

            for (var i = 0; i < monoBehaviours.Count; i++)
            {
                var candidate = monoBehaviours[i];
                if (candidate == null)
                    continue;

                var distanceSquared = (candidate.transform.position - position).sqrMagnitude;
                if (distanceSquared < closestDistanceSquared)
                {
                    closest = candidate;
                    closestDistanceSquared = distanceSquared;
                }
            }

            return closest;
        }

        /// <summary>
        /// Schedules destruction of all child GameObjects.
        /// </summary>
        /// <param name="transform">The transform whose children are destroyed.</param>
        /// <param name="immediate">Whether to destroy immediately when not in play mode.</param>
        /// <exception cref="ArgumentNullException"><paramref name="transform"/> is null.</exception>
        public static void DestroyChildren(this Transform transform, bool immediate = false)
        {
            if (transform == null)
                throw new ArgumentNullException(nameof(transform));

            var destroyImmediately = immediate && !Application.isPlaying;
            for (var i = transform.childCount - 1; i >= 0; i--)
            {
                var child = transform.GetChild(i).gameObject;
                if (destroyImmediately)
                    UnityEngine.Object.DestroyImmediate(child);
                else
                    UnityEngine.Object.Destroy(child);
            }
        }
    }
}
