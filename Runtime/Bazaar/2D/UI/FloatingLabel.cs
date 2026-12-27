using Bazaar;
using UnityEngine;
using UnityEngine.UIElements;
using UnityEngine.UIElements.Experimental;

namespace Bazaar2D
{
    /// <summary>
    /// Displays temporary, animated text at a 2D world position.
    /// </summary>
    public static class FloatingLabel
    {
        public static VisualElement Show(
            VisualElement parent,
            string text,
            Vector2 worldPosition,
            Sprite image = null,
            Font font = null,
            float fontSize = 12f,
            float duration = 0.5f,
            float animationDuration = 0.25f,
            float offset = 0.5f,
            Color? textColor = null,
            float maxRotation = 0f)
        {
            var element = new WorldElement
            {
                name = "floating-label",
                pickingMode = PickingMode.Ignore,
                WorldPosition = worldPosition
            };
            element.AddToClassList("bazaar-floating-label");

            // Centre and rotate a child, so WorldElement stays in charge of its own position.
            var content = new VisualElement { pickingMode = PickingMode.Ignore };
            content.style.flexDirection = FlexDirection.Row;
            content.style.alignItems = Align.Center;
            content.style.translate = new Translate(Length.Percent(-50), Length.Percent(-50));
            content.style.rotate = new Rotate(new Angle(Random.Range(-maxRotation, maxRotation), AngleUnit.Degree));
            element.Add(content);

            var label = new Label(text) { name = "label", pickingMode = PickingMode.Ignore };
            label.AddToClassList("bazaar-floating-label__text");
            label.style.fontSize = fontSize;
            label.style.color = textColor ?? Color.white;
            label.style.unityFont = font != null ? font : BazaarGlobals.FloatingLabelFont;
            label.style.whiteSpace = WhiteSpace.NoWrap;
            label.style.marginRight = 0;
            label.style.paddingRight = 0;
            content.Add(label);

            if (image != null)
            {
                var icon = new Image
                {
                    name = "image",
                    sprite = image,
                    scaleMode = ScaleMode.ScaleToFit,
                    pickingMode = PickingMode.Ignore
                };
                icon.AddToClassList("bazaar-floating-label__icon");
                icon.style.aspectRatio = image.rect.width / image.rect.height;
                icon.style.marginLeft = 4;
                content.Add(icon);

                label.RegisterCallback<GeometryChangedEvent>(_ => icon.style.height = label.layout.height);
            }

            parent.Add(element);
            Animate(element, duration, animationDuration, offset);
            return element;
        }

        private static void Animate(WorldElement element, float hold, float fade, float offset)
        {
            Vector2 start = element.WorldPosition;
            float elapsed = 0;
            fade = Mathf.Max(fade, 0.0001f); // avoids dividing by zero
            element.style.opacity = 0;

            element.schedule.Execute(() =>
            {
                elapsed += Time.unscaledDeltaTime;
                float fadeIn = Mathf.Clamp01(elapsed / fade);
                float fadeOut = Mathf.Clamp01((elapsed - fade - hold) / fade);

                element.style.opacity = Mathf.Min(fadeIn, 1 - fadeOut);
                element.WorldPosition = start + Vector2.up * (offset * Easing.OutCubic(fadeIn));

                if (elapsed >= fade * 2 + hold) element.RemoveFromHierarchy();
            }).Every(0);
        }
    }
}