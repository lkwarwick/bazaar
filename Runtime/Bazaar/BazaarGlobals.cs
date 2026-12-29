using UnityEngine;
using UnityEngine.UIElements;

namespace Bazaar
{
    public class BazaarGlobals : ProjectGlobals<BazaarGlobals>
    {
        [SerializeField] private Font floatingLabelFont;
        [SerializeField] private PanelSettings sceneTransitionPanelSettings;

        /// <summary>
        /// Gets the UI theme used throughout the game.
        /// </summary>
        public static Font FloatingLabelFont => I.floatingLabelFont;

        /// <summary>
        /// Panel settings cloned for the scene transition overlay.
        /// </summary>
        public static PanelSettings SceneTransitionPanelSettings => I.sceneTransitionPanelSettings;
    }
}