namespace Bazaar.Editor
{
    using System.Linq;
    using System.Reflection;
    using UnityEditor;
    using UnityEngine;

    /// <summary>
    /// Adds Inspector buttons for parameterless methods marked with <see cref="ButtonAttribute"/>.
    /// </summary>
    [CanEditMultipleObjects]
    [CustomEditor(typeof(UnityEngine.Object), true)]
    public sealed class ButtonEditor : Editor
    {
        /// <summary>
        /// Draws the default Inspector and buttons for marked methods.
        /// </summary>
        public override void OnInspectorGUI()
        {
            DrawDefaultInspector();

            var flags = BindingFlags.Instance | BindingFlags.Static | BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.DeclaredOnly;
            var methods = target.GetType()
                .GetMethods(flags)
                .Where(m => m.GetCustomAttribute<ButtonAttribute>(true) != null && m.GetParameters().Length == 0)
                .ToArray();

            if (methods.Length == 0)
            {
                return;
            }

            EditorGUILayout.Space();

            foreach (var method in methods)
            {
                var attr = method.GetCustomAttribute<ButtonAttribute>(true);
                var label = string.IsNullOrWhiteSpace(attr.Label) ? ObjectNames.NicifyVariableName(method.Name) : attr.Label;

                if (!GUILayout.Button(label))
                {
                    continue;
                }

                foreach (var obj in targets)
                {
                    Undo.RecordObject(obj, label);
                    var instance = method.IsStatic ? null : obj;
                    method.Invoke(instance, null);
                    EditorUtility.SetDirty(obj);
                }
            }
        }
    }
}