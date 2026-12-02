using UnityEngine;
using UnityEngine.UIElements;

namespace Bazaar
{
    public static class VisualTreeAssetExtensions
    {
        public static void SetPanelRenderersEnabled(this VisualTreeAsset uxml, bool enabled)
        {
            if (uxml == null) return;

            foreach (var panel in Object.FindObjectsByType<PanelRenderer>(FindObjectsInactive.Include))
            {
                if (panel.visualTreeAsset != uxml) continue;

                if (enabled) panel.gameObject.SetActive(true);
                panel.enabled = enabled;
            }
        }
    }
}