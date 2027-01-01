using UnityEngine;
using UnityEngine.UIElements;

namespace Bazaar
{
    /// <summary>
    /// A VisualElement with lifecycle hooks. They run in game and in UI Builder.
    /// </summary>
    public abstract class LifecycleVisualElement : VisualElement
    {
        private bool _isShown;
        private bool _isDetaching;

        protected bool IsInGame => Application.isPlaying && panel?.contextType == ContextType.Player;

        /// <summary>
        /// Whether the element is being hidden because it is detaching from its panel.
        /// </summary>
        protected bool IsDetaching => _isDetaching;

        protected LifecycleVisualElement()
        {
            RegisterCallback<AttachToPanelEvent>(_ =>
            {
                OnAttach();
                schedule.Execute(UpdateVisibility); // wait so children can be added
            });

            RegisterCallback<DetachFromPanelEvent>(_ =>
            {
                _isDetaching = true;
                try
                {
                    SetShown(false);
                }
                finally
                {
                    _isDetaching = false;
                }
                OnDetach(); // the panel may be gone, so IsInGame is unreliable here
            });

            RegisterCallback<GeometryChangedEvent>(_ => UpdateVisibility());
            RegisterCallback<CustomStyleResolvedEvent>(_ => UpdateVisibility());
        }

        /// <summary>
        /// Invoked when the element is attached to a panel. Use this to gather data and register hooks.
        /// </summary>
        protected abstract void OnAttach();

        /// <summary>
        /// Invoked when the element is detached from its panel. Use this to unregister hooks.
        /// </summary>
        protected abstract void OnDetach();

        /// <summary>
        /// Invoked when the element becomes visible (its resolved display style is not <see cref="DisplayStyle.None"/>).
        /// Use this to start visual effects or other work needed while shown.
        /// </summary>
        protected abstract void OnShow();

        /// <summary>
        /// Invoked when the element becomes hidden or is detached from its panel.
        /// Use this to clean up visual effects.
        /// </summary>
        protected abstract void OnHide();

        private void UpdateVisibility()
        {
            if (panel != null) SetShown(resolvedStyle.display != DisplayStyle.None);
        }

        private void SetShown(bool shown)
        {
            if (shown == _isShown) return;

            _isShown = shown;
            if (shown) OnShow(); else OnHide();
        }
    }
}