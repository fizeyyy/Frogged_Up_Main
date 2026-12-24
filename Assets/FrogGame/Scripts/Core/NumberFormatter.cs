using System;
using System.Globalization;

namespace FrogGame
{
    public static class NumberFormatter
    {
        private static readonly string[] Suffixes = { "", "K", "M", "B", "T" };

        /// <summary>950, 1.25K, 3.4M ... then aa, ab, ac after trillions.</summary>
        public static string Format(double value)
        {
            if (double.IsNaN(value) || double.IsInfinity(value)) return "MAX";
            if (value < 0) return "-" + Format(-value);
            if (value < 1000)
            {
                double rounded = Math.Round(value, value < 100 ? 1 : 0);
                if (rounded < 1000) return rounded.ToString("0.#", CultureInfo.InvariantCulture);
            }

            int group = Math.Max(1, (int)Math.Floor(Math.Log10(value) / 3));
            // Truncate so the display never claims more than the player owns.
            double scaled = Math.Floor(value / Math.Pow(1000, group) * 100 + 1e-6) / 100;
            if (scaled >= 1000) { scaled /= 1000; group++; }
            return scaled.ToString(scaled >= 100 ? "0" : "0.##", CultureInfo.InvariantCulture) + Suffix(group);
        }

        public static string FormatDuration(double seconds)
        {
            TimeSpan t = TimeSpan.FromSeconds(Math.Max(0, Math.Min(seconds, 1e9)));
            if (t.TotalHours >= 1) return $"{(int)t.TotalHours}h {t.Minutes}m";
            return t.TotalMinutes >= 1 ? $"{t.Minutes}m {t.Seconds}s" : $"{t.Seconds}s";
        }

        private static string Suffix(int group)
        {
            if (group < Suffixes.Length) return Suffixes[group];
            int index = group - Suffixes.Length;
            return $"{(char)('a' + index / 26 % 26)}{(char)('a' + index % 26)}";
        }
    }
}
