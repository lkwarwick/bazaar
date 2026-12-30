namespace Bazaar
{
    using System;
    using UnityEngine;

    /// <summary>
    /// Marks a method to be presented as a button in the Inspector.
    /// </summary>
    [AttributeUsage(AttributeTargets.Method, Inherited = true, AllowMultiple = false)]
    public sealed class ButtonAttribute : Attribute
    {
        /// <summary>
        /// Gets the optional label to display on the button.
        /// </summary>
        public string Label { get; }

        /// <summary>
        /// Initializes the attribute with an optional button label.
        /// </summary>
        /// <param name="label">The button label, or <see langword="null"/> to leave it unspecified.</param>
        public ButtonAttribute(string label = null)
        {
            Label = label;
        }
    }
}