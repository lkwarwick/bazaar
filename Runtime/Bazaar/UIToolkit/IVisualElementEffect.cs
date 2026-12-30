using UnityEngine.UIElements;

namespace Bazaar
{
    /// <summary>
    /// Interface for UI Toolkit effects.
    /// </summary>
    public interface IVisualElementEffect
    {
        /// <summary>
        /// Start the effect
        /// </summary>
        public void Start(VisualElement el);

        /// <summary>
        /// Stop the effect.
        /// </summary>
        public void Stop();
    }
}