using System.Text;
using UnityEngine;

namespace Bazaar
{
    /// <summary>
    /// Helpers for basic word formatting and TextMesh Pro rich-text tags.
    /// </summary>
    public static class StringExtensions
    {
        /// <summary>
        /// Applies basic English suffix rules to form a plural.
        /// </summary>
        public static string ToEnglishPlural(this string word)
        {
            if (string.IsNullOrWhiteSpace(word))
                return word;

            return word switch
            {
                _ when word.EndsWith("s") || word.EndsWith("sh") ||
                       word.EndsWith("ch") || word.EndsWith("x") || word.EndsWith("o") => word + "es",
                _ when word.EndsWith("f") => word[..^1] + "ves",
                _ when word.EndsWith("fe") => word[..^2] + "ves",
                _ when word.Length > 1 && word.EndsWith('y') && !"aeiou".Contains(char.ToLower(word[^2])) =>
                    word[..^1] + "ies",
                _ => word + "s"
            };
        }

        /// <summary>
        /// Inserts spaces at PascalCase word boundaries, including acronym boundaries.
        /// </summary>
        public static string SeparatePascalCase(this string input)
        {
            if (string.IsNullOrEmpty(input))
                return input;

            var sb = new StringBuilder(input.Length * 2);
            sb.Append(input[0]);

            for (var i = 1; i < input.Length; i++)
            {
                var previous = input[i - 1];
                var current = input[i];
                var nextIsLower = i + 1 < input.Length && char.IsLower(input[i + 1]);
                if (char.IsUpper(current) &&
                    (char.IsLower(previous) || (char.IsUpper(previous) && nextIsLower)))
                {
                    sb.Append(' ');
                }

                sb.Append(current);
            }

            return sb.ToString();
        }

        /// <summary>
        /// Parses an HTML color string, logging a warning and returning white if it is invalid.
        /// </summary>
        public static Color ParseHtmlColorOrWhite(this string text)
        {
            if (ColorUtility.TryParseHtmlString(text, out var color))
                return color;

            Debug.LogWarning($"Tried to parse '{text}' as an HTML color, but failed. Returning white.");
            return Color.white;
        }

        /// <summary>
        /// Wraps text in a TextMesh Pro size tag.
        /// </summary>
        public static string WithSizeTag(this string text, int size) => $"<size={size}>{text}</size>";

        /// <summary>
        /// Wraps text in a TextMesh Pro color tag.
        /// </summary>
        public static string WithColorTag(this string text, Color color) =>
            $"<color=#{ColorUtility.ToHtmlStringRGB(color)}>{text}</color>";

        /// <summary>
        /// Wraps text in a TextMesh Pro underline tag.
        /// </summary>
        public static string WithUnderlineTag(this string text) => $"<u>{text}</u>";

        /// <summary>
        /// Wraps text in a TextMesh Pro bold tag.
        /// </summary>
        public static string WithBoldTag(this string text) => $"<b>{text}</b>";

        /// <summary>
        /// Wraps text in a TextMesh Pro strikethrough tag.
        /// </summary>
        public static string WithStrikethroughTag(this string text) => $"<s>{text}</s>";

        /// <summary>
        /// Wraps text in a TextMesh Pro italic tag.
        /// </summary>
        public static string WithItalicTag(this string text) => $"<i>{text}</i>";

        /// <summary>
        /// Creates a TextMesh Pro sprite tag for a named sprite in an asset.
        /// </summary>
        public static string ToTmpSpriteTag(this string asset, string emoji) =>
            $"<sprite=\"{asset}\" name=\"{emoji}\">";

        /// <summary>
        /// Creates TextMesh Pro rich text with the first string left-aligned and the second right-aligned on the next line.
        /// </summary>
        public static string ToTmpTwoLineAlignTag(string left, string right) =>
            $"<align=left>{left}<line-height=0>\n<align=right>{right}<line-height=1em>";
    }
}
