using UnityEditor;
using UnityEngine;

namespace Bazaar.Editor
{
    /// <summary>
    /// Draws properties marked with <see cref="ReadOnlyAttribute"/> as disabled in the Inspector.
    /// </summary>
    [CustomPropertyDrawer(typeof(ReadOnlyAttribute))]
    public class ReadOnlyDrawer : PropertyDrawer
    {
        /// <summary>
        /// Gets the height required to display the property and its children.
        /// </summary>
        /// <param name="property">The serialized property to measure.</param>
        /// <param name="label">The label displayed with the property.</param>
        /// <returns>The height required to display the property.</returns>
        public override float GetPropertyHeight(SerializedProperty property, GUIContent label)
        {
            return EditorGUI.GetPropertyHeight(property, label, true);
        }

        /// <summary>
        /// Draws the property and its children in a disabled state.
        /// </summary>
        /// <param name="position">The area in which to draw the property.</param>
        /// <param name="property">The serialized property to draw.</param>
        /// <param name="label">The label displayed with the property.</param>
        public override void OnGUI(Rect position, SerializedProperty property, GUIContent label)
        {
            GUI.enabled = false;
            EditorGUI.PropertyField(position, property, label, true);
            GUI.enabled = true;
        }
    }
}