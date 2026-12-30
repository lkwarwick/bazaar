namespace Bazaar.Editor
{
    using UnityEditor;
    using UnityEngine;

    /// <summary>
    /// Displays an error for required object references or strings that are missing.
    /// </summary>
    [CustomPropertyDrawer(typeof(RequiredAttribute))]
    public sealed class RequiredDrawer : PropertyDrawer
    {
        private const float HelpBoxHeight = 32f;
        private const float Spacing = 2f;

        /// <summary>
        /// Gets the property height, including space for an error message when the value is missing.
        /// </summary>
        /// <param name="property">The serialized property to measure.</param>
        /// <param name="label">The label displayed with the property.</param>
        /// <returns>The height required to display the property.</returns>
        public override float GetPropertyHeight(SerializedProperty property, GUIContent label)
        {
            float fieldHeight = EditorGUI.GetPropertyHeight(property, label, true);
            if (IsMissing(property))
            {
                return fieldHeight + HelpBoxHeight + Spacing;
            }

            return fieldHeight;
        }

        /// <summary>
        /// Draws the property and displays an error message when its required value is missing.
        /// </summary>
        /// <param name="position">The area in which to draw the property.</param>
        /// <param name="property">The serialized property to draw.</param>
        /// <param name="label">The label displayed with the property.</param>
        public override void OnGUI(Rect position, SerializedProperty property, GUIContent label)
        {
            EditorGUI.BeginProperty(position, label, property);

            if (IsMissing(property))
            {
                var requiredAttr = (RequiredAttribute)attribute;
                string errorMessage = string.IsNullOrEmpty(requiredAttr.Message)
                    ? $"{label.text} is required."
                    : requiredAttr.Message;

                Rect helpBoxRect = new Rect(position.x, position.y, position.width, HelpBoxHeight);
                EditorGUI.HelpBox(helpBoxRect, errorMessage, MessageType.Error);

                position.y += HelpBoxHeight + Spacing;
                position.height -= HelpBoxHeight + Spacing;
            }

            EditorGUI.PropertyField(position, property, label, true);
            EditorGUI.EndProperty();
        }

        private static bool IsMissing(SerializedProperty property)
        {
            return property.propertyType switch
            {
                SerializedPropertyType.ObjectReference => property.objectReferenceValue == null,
                SerializedPropertyType.String => string.IsNullOrWhiteSpace(property.stringValue),
                _ => false
            };
        }
    }
}