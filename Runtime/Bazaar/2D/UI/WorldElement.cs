namespace Bazaar2D
{
    using UnityEngine;
    using UnityEngine.UIElements;

    [UxmlElement]
    public partial class WorldElement : VisualElement
    {
        [UxmlAttribute]
        public Vector2 WorldPosition { get; set; }

        public WorldElement()
        {
            style.position = Position.Absolute;
            style.left = 0;
            style.top = 0;
            usageHints = UsageHints.DynamicTransform;

            // Runs every UI update while the element is attached to a panel.
            schedule.Execute(UpdatePosition).Every(0);
        }

        private void UpdatePosition()
        {
            var camera = Camera.main;

            // Skip editor panels such as UI Builder.
            if (camera == null || parent == null || panel.contextType != ContextType.Player)
                return;

            Vector2 panelPosition = RuntimePanelUtils.CameraTransformWorldToPanel(panel, WorldPosition, camera);
            Vector2 localPosition = parent.WorldToLocal(panelPosition);
            style.translate = new Translate(localPosition.x, localPosition.y);
        }
    }
}