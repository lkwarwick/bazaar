namespace Bazaar
{
    using System;
    using UnityEngine;

    /// <summary>
    /// Marks a field as required and provides an optional associated message.
    /// </summary>
    [AttributeUsage(AttributeTargets.Field, Inherited = true, AllowMultiple = false)]
    public sealed class RequiredAttribute : PropertyAttribute
    {
        /// <summary>
        /// Gets the optional message associated with the required field.
        /// </summary>
        public string Message { get; }

        /// <summary>
        /// Initializes the attribute with an optional message.
        /// </summary>
        /// <param name="message">The message associated with the field, or <see langword="null"/> if unspecified.</param>
        public RequiredAttribute(string message = null)
        {
            Message = message;
        }
    }
}