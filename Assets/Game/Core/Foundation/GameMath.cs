using System;

namespace Riftborn.Core.Foundation
{
    /// <summary>
    /// Math helpers used by the rules layer.
    /// Core cannot use <c>UnityEngine.Mathf</c>, and centralising these here is also
    /// the seam we would replace if we ever needed fixed-point determinism.
    /// </summary>
    public static class GameMath
    {
        public const float Epsilon = 1e-5f;

        public static float Clamp(float value, float min, float max)
        {
            if (value < min)
            {
                return min;
            }

            return value > max ? max : value;
        }

        public static float Clamp01(float value)
        {
            return Clamp(value, 0f, 1f);
        }

        public static int Clamp(int value, int min, int max)
        {
            if (value < min)
            {
                return min;
            }

            return value > max ? max : value;
        }

        public static float Max(float a, float b)
        {
            return a > b ? a : b;
        }

        public static float Min(float a, float b)
        {
            return a < b ? a : b;
        }

        public static float Lerp(float a, float b, float t)
        {
            return a + (b - a) * Clamp01(t);
        }

        public static bool Approximately(float a, float b)
        {
            return Math.Abs(a - b) < Epsilon;
        }

        /// <summary>
        /// Diminishing-returns mitigation curve. Defence never reaches 100% reduction,
        /// so stacking it stays useful without ever making a character invulnerable.
        /// </summary>
        /// <param name="defense">Target's defence stat.</param>
        /// <param name="constant">Softness of the curve. Higher = defence is worth less.</param>
        public static float DefenseMultiplier(float defense, float constant)
        {
            if (defense <= 0f)
            {
                return 1f;
            }

            return constant / (constant + defense);
        }

        /// <summary>
        /// Compact number formatting for the HUD: 1284 -> "1,284", 18400 -> "18.4K", 2_800_000 -> "2.8M".
        /// Power is on screen constantly, so it gets a dedicated formatter rather than ad-hoc ToString calls.
        /// </summary>
        public static string FormatCompact(double value)
        {
            bool negative = value < 0d;
            double magnitude = negative ? -value : value;
            string result;

            if (magnitude < 10000d)
            {
                result = ((long)Math.Round(magnitude)).ToString("N0", System.Globalization.CultureInfo.InvariantCulture);
            }
            else if (magnitude < 1_000_000d)
            {
                result = FormatUnit(magnitude / 1_000d, "K");
            }
            else if (magnitude < 1_000_000_000d)
            {
                result = FormatUnit(magnitude / 1_000_000d, "M");
            }
            else if (magnitude < 1_000_000_000_000d)
            {
                result = FormatUnit(magnitude / 1_000_000_000d, "B");
            }
            else
            {
                result = FormatUnit(magnitude / 1_000_000_000_000d, "T");
            }

            return negative ? "-" + result : result;
        }

        private static string FormatUnit(double scaled, string suffix)
        {
            string digits = scaled < 100d ? "0.0" : "0";
            return scaled.ToString(digits, System.Globalization.CultureInfo.InvariantCulture) + suffix;
        }
    }
}
