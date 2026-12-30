using System;
using UnityEngine;

namespace Bazaar
{
    /// <summary>
    /// Extension methods for working with Unity objects.
    /// </summary>
    public static class ObjectExtensions
    {
        /// <summary>
        /// Finds a named child transform or path and returns its component of the requested type.
        /// </summary>
        /// <param name="gameObject">The parent GameObject to search from.</param>
        /// <param name="childName">The child name or slash-separated transform path.</param>
        /// <returns>The component on the matching child, or null if no child or component is found.</returns>
        /// <exception cref="ArgumentNullException"><paramref name="gameObject"/> is null.</exception>
        /// <exception cref="ArgumentException"><paramref name="childName"/> is null or empty.</exception>
        public static T GetChildComponent<T>(this GameObject gameObject, string childName) where T : Component
        {
            if (gameObject == null)
                throw new ArgumentNullException(nameof(gameObject));
            if (string.IsNullOrEmpty(childName))
                throw new ArgumentException("Child name must not be null or empty.", nameof(childName));

            var child = gameObject.transform.Find(childName);
            return child == null ? null : child.GetComponent<T>();
        }
    }
}
