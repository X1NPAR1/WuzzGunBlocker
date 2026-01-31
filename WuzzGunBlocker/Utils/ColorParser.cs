using System;
using System.Globalization;
using UnityEngine;

namespace WuzzGunBlocker.Utils
{
    public static class ColorParser
    {
        public static string NormalizeHex(string value, string fallback = "#FFFFFF")
        {
            string s = (value ?? string.Empty).Trim();
            if (string.IsNullOrEmpty(s))
                return fallback;

            if (!s.StartsWith("#"))
                s = "#" + s;

            // Allow #RGB or #RRGGBB
            if (s.Length == 4)
            {
                // #RGB => #RRGGBB
                char r = s[1], g = s[2], b = s[3];
                s = $"#{r}{r}{g}{g}{b}{b}";
            }

            if (s.Length != 7)
                return fallback;

            // Validate
            for (int i = 1; i < 7; i++)
            {
                char c = s[i];
                bool ok = (c >= '0' && c <= '9') ||
                          (c >= 'a' && c <= 'f') ||
                          (c >= 'A' && c <= 'F');
                if (!ok) return fallback;
            }

            return s.ToUpperInvariant();
        }

        public static Color ToUnityColor(string hex, Color fallback)
        {
            string s = NormalizeHex(hex);
            try
            {
                int r = int.Parse(s.Substring(1, 2), NumberStyles.HexNumber);
                int g = int.Parse(s.Substring(3, 2), NumberStyles.HexNumber);
                int b = int.Parse(s.Substring(5, 2), NumberStyles.HexNumber);
                return new Color(r / 255f, g / 255f, b / 255f, 1f);
            }
            catch
            {
                return fallback;
            }
        }

        public static string WrapRichText(string hex, string text)
        {
            string h = NormalizeHex(hex);
            return $"<color={h}>{text}</color>";
        }
    }
}
