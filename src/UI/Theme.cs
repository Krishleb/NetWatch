using System;
using System.Drawing;

namespace NetWatchApp.UI
{
    /// <summary>Единая палитра и шрифты приложения.</summary>
    public static class Theme
    {
        public static readonly Color Background  = Color.FromArgb(0x0D, 0x0D, 0x0F);
        public static readonly Color Card        = Color.FromArgb(0x19, 0x19, 0x1D);
        public static readonly Color Panel       = Color.FromArgb(0x24, 0x24, 0x29);
        public static readonly Color Border      = Color.FromArgb(0x30, 0x30, 0x38);
        public static readonly Color Accent      = Color.FromArgb(0xD9, 0x27, 0x35);
        public static readonly Color AccentHover = Color.FromArgb(0xF0, 0x44, 0x52);
        public static readonly Color AccentDown  = Color.FromArgb(0xB0, 0x1E, 0x2A);
        public static readonly Color Text        = Color.FromArgb(0xF2, 0xF2, 0xF3);
        public static readonly Color Muted       = Color.FromArgb(0xA0, 0xA0, 0xA8);
        public static readonly Color Green       = Color.FromArgb(0x3F, 0xD1, 0x7A);
        public static readonly Color Yellow      = Color.FromArgb(0xF5, 0xC5, 0x42);
        public static readonly Color Orange      = Color.FromArgb(0xF5, 0x8A, 0x2E);
        public static readonly Color Red         = Color.FromArgb(0xE5, 0x48, 0x4D);
        public static readonly Color ChartGw     = Color.FromArgb(0xF0, 0x44, 0x52);
        public static readonly Color ChartInet   = Color.FromArgb(0x5A, 0xA9, 0xFF);

        public static Font Regular(float size) { return new Font("Segoe UI", size, FontStyle.Regular, GraphicsUnit.Point); }
        public static Font Bold(float size) { return new Font("Segoe UI", size, FontStyle.Bold, GraphicsUnit.Point); }
        public static Font Mono(float size) { return new Font("Consolas", size, FontStyle.Regular, GraphicsUnit.Point); }

        public static Color ForState(int state)
        {
            switch (state)
            {
                case 0: return Green;   // Online
                case 1: return Yellow;  // Limited
                case 2: return Red;     // Offline
                default: return Orange; // Reconnecting
            }
        }
    }
}
