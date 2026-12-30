using System.Linq;
using UnityEngine;
using UnityEngine.UIElements;

namespace Bazaar
{
    /// <summary>
    /// Extension methods for the UI Toolkit VisualElement class.
    /// </summary>
    public static class UIToolkitExtensions
    {
        /// <summary>
        /// Start an effect
        /// </summary>
        public static T StartEffect<T>(this VisualElement el, T effect) where T : IVisualElementEffect
        {
            effect.Start(el);
            return effect;
        }

        /// <summary>
        /// Attempt to perform Q.
        /// </summary>
        public static bool TryQ<T>(this VisualElement element, out T result, string name = null, string className = null)
        where T : VisualElement
        {
            result = element.Q<T>(name, className);
            return result != null;
        }

        /// <summary>
        /// Positions the card adjacent to a trigger element, with intelligent placement to avoid screen edges.
        /// </summary>
        public static void PositionNextTo(this VisualElement element, VisualElement trigger, VisualElement rootContainer, float offset = 50f)
        {
            void Position()
            {
                var tb = trigger.worldBound;
                var scale = trigger.resolvedStyle.scale.value;
                var pw = element.worldBound.width;
                var ph = element.worldBound.height;
                var sw = rootContainer.worldBound.width;
                var sh = rootContainer.worldBound.height;

                // Reconstruct unscaled bounds from center
                float centerX = tb.center.x;
                float centerY = tb.center.y;
                float unscaledHalfW = tb.width / scale.x / 2;
                float unscaledHalfH = tb.height / scale.y / 2;

                float unscaledXMin = centerX - unscaledHalfW;
                float unscaledXMax = centerX + unscaledHalfW;

                bool triggerOnLeft = centerX < sw / 2;
                float x = triggerOnLeft ? unscaledXMax + offset : unscaledXMin - pw - offset;
                float y = centerY - (ph / 2);
                y = Mathf.Clamp(y, 8f, sh - ph - 8f);

                element.style.left = x;
                element.style.top = y;
            }

            EventCallback<GeometryChangedEvent> callback = null;
            callback = _ =>
            {
                Position();
                element.UnregisterCallback(callback);
            };
            element.RegisterCallback(callback);

            // Fallback in case geometry doesn't change (card already laid out)
            element.schedule.Execute(() =>
            {
                element.UnregisterCallback(callback);
                Position();
            }).StartingIn(50);
        }

        /// <summary>
        /// Instantiate the asset, optionally setting the parent (via `Add()`), unwrapping the template wrapper, and bringing to front.
        /// </summary>
        public static VisualElement Instantiate(this VisualTreeAsset asset, VisualElement parent = null, bool unwrap = false, bool bringToFront = false)
        {
            var instance = asset.Instantiate();
            var element = unwrap ? instance.Children().First() : instance;
            parent?.Add(element);
            if (bringToFront) element.BringToFront();
            return element;
        }

        /// <summary>
        /// Instantiate with optional parent, unwrapping, bringing to front, and cast to a target type.
        /// </summary>
        public static T Instantiate<T>(this VisualTreeAsset asset, VisualElement parent = null, bool unwrap = false, bool bringToFront = false) where T : VisualElement
        {
            return (T)asset.Instantiate(parent, unwrap, bringToFront);
        }

        /// <summary>
        /// Find a parent based on it's type and class.
        /// </summary>
        public static T FindAncestor<T>(this VisualElement element, string className = null) where T : VisualElement
        {
            VisualElement current = element?.parent;
            while (current != null)
            {
                if (current is T typedElement && (className == null || typedElement.ClassListContains(className)))
                {
                    return typedElement;
                }
                current = current.parent;
            }
            return null;
        }

        /// <summary>
        /// Focus on an element after a 1 ms delay.
        /// </summary>
        public static void UnFocus(this Button element)
        {
            element.schedule.Execute(() => element.Focus()).StartingIn(1);
        }

        /// <summary>
        /// Removes the background color from the row containing the specified element in a ListView.
        /// </summary>
        /// <param name="element">The visual element contained within the ListView row.</param>
        public static void RemoveListViewBackground(this VisualElement element)
        {
            // Find the row that has the hover background
            VisualElement row = element;
            while (row != null && !row.ClassListContains("unity-collection-view__item"))
                row = row.parent;

            if (row != null)
                row.style.backgroundColor = Color.clear;
        }

        /// <summary>
        /// Finds a PanelRenderer in the scene by its object name. Returns null if not found.
        /// </summary>
        /// <param name="objectName">The name of the object to find.</param>
        /// <returns>The PanelRenderer with the specified name, or null if not found.</returns>
        public static PanelRenderer FindPanelRenderer(string objectName)
        {
            if (string.IsNullOrEmpty(objectName))
                return null;

            foreach (PanelRenderer pr in Object.FindObjectsByType<PanelRenderer>(FindObjectsInactive.Include))
                if (pr.name == objectName)
                    return pr;

            return null;
        }
    }
}