using System;
using System.Collections.Generic;
using System.Linq;

namespace Bazaar
{
    /// <summary>
    /// Extension methods for working with enumerables and read-only lists.
    /// </summary>
    public static class EnumerableExtensions
    {
        /// <summary>
        /// Picks a uniformly random item from a list.
        /// </summary>
        public static T Random<T>(this IReadOnlyList<T> choices)
        {
            return Random(choices, _ => 1f);
        }

        /// <summary>
        /// Picks a random item from a list using the item's weight.
        /// </summary>
        /// <param name="items">The items to choose from.</param>
        /// <param name="weight">Returns a consistent, finite, non-negative weight for each item.</param>
        /// <exception cref="ArgumentException">
        /// The list is empty, a weight is negative or non-finite, or the total weight is not positive and finite.
        /// </exception>
        /// <exception cref="ArgumentNullException"><paramref name="weight"/> is null.</exception>
        public static T Random<T>(this IReadOnlyList<T> items, Func<T, float> weight)
        {
            if (items == null || items.Count == 0)
                throw new ArgumentException("Items collection must contain at least one item.", nameof(items));
            if (weight == null)
                throw new ArgumentNullException(nameof(weight));

            var total = 0f;
            var lastPositiveWeightIndex = -1;
            for (var i = 0; i < items.Count; i++)
            {
                var itemWeight = GetValidWeight(items[i], weight);
                total += itemWeight;
                if (float.IsInfinity(total))
                    throw new ArgumentException("Total weight must be finite.", nameof(weight));
                if (itemWeight > 0f)
                    lastPositiveWeightIndex = i;
            }

            if (total <= 0f)
                throw new ArgumentException("At least one item must have a positive weight.", nameof(weight));

            var pick = UnityEngine.Random.Range(0f, total);
            for (var i = 0; i < items.Count; i++)
            {
                var itemWeight = GetValidWeight(items[i], weight);
                if (pick < itemWeight)
                    return items[i];
                pick -= itemWeight;
            }

            return items[lastPositiveWeightIndex];
        }

        /// <summary>
        /// Joins the string representations of the source items with the specified delimiters.
        /// </summary>
        public static string ToDelimitedString<T>(
            this IEnumerable<T> source,
            string delimiter = ", ",
            string start = "{",
            string end = "}")
        {
            if (source == null)
                return start + end;

            return start + string.Join(delimiter, source.Select(item => item?.ToString())) + end;
        }

        private static float GetValidWeight<T>(T item, Func<T, float> weight)
        {
            var itemWeight = weight(item);
            if (float.IsNaN(itemWeight) || float.IsInfinity(itemWeight) || itemWeight < 0f)
                throw new ArgumentException("Weights must be finite and non-negative.", nameof(weight));

            return itemWeight;
        }
    }
}
