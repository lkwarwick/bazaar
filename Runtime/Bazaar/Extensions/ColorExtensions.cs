using UnityEngine;

namespace Bazaar
{
    /// <summary>
    /// Extension methods for adjusting color channels and HSV components.
    /// </summary>
    public static class ColorExtensions
    {
        /// <summary>
        /// Multiplies the red, green, and blue channels while preserving alpha.
        /// </summary>
        public static Color MultiplyRGB(this Color color, float r = 1f, float g = 1f, float b = 1f) =>
            new(color.r * r, color.g * g, color.b * b, color.a);

        /// <summary>
        /// Sets alpha while preserving the RGB channels.
        /// </summary>
        public static Color SetAlpha(this Color color, float alpha) =>
            new(color.r, color.g, color.b, alpha);

        /// <summary>
        /// Multiplies saturation in HSV space while preserving hue, value, and alpha.
        /// </summary>
        public static Color MultiplySaturation(this Color color, float multiplier)
        {
            Color.RGBToHSV(color, out var h, out var s, out var v);
            var result = Color.HSVToRGB(h, s * multiplier, v, true);
            result.a = color.a;
            return result;
        }

        /// <summary>
        /// Multiplies value (brightness) in HSV space while preserving hue, saturation, and alpha.
        /// </summary>
        public static Color MultiplyValue(this Color color, float multiplier)
        {
            Color.RGBToHSV(color, out var h, out var s, out var v);
            var result = Color.HSVToRGB(h, s, v * multiplier, true);
            result.a = color.a;
            return result;
        }

        /// <summary>
        /// Multiplies hue in HSV space while preserving saturation, value, and alpha.
        /// </summary>
        public static Color MultiplyHue(this Color color, float multiplier)
        {
            Color.RGBToHSV(color, out var h, out var s, out var v);
            var result = Color.HSVToRGB(h * multiplier, s, v, true);
            result.a = color.a;
            return result;
        }
    }
}
