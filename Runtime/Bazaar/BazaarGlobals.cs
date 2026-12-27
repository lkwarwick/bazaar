using UnityEngine;

namespace Bazaar
{
    public class BazaarGlobals : ProjectGlobals<BazaarGlobals>
    {
        [SerializeField] private Font floatingLabelFont;

        /// <summary>
        /// Gets the UI theme used throughout the game.
        /// </summary>
        public static Font FloatingLabelFont => I.floatingLabelFont;
    }
}