/**
    * @author Group DH Team
    * @see https://group-dh.com
    * @since 11/12/2026
**/

using System;
using System.Drawing;
using System.Drawing.Drawing2D;

namespace DHKeyboard
{
    static class Theme
    {
        public static readonly Color Brand = Color.FromArgb(79, 148, 240);
        public static Color Text, Muted, Title, Accent, AccentInk, Danger;
        public static Color Page, Surface, Surface2, Line, LineSoft, Chrome, Glow, Ink, InkSoft;
        public static bool Dark;

        public static void Apply()
        {
            Dark = Settings.Theme == "dark" || (Settings.Theme == "system" && SystemDark());
            var gray = Color.FromArgb(128, 128, 128);
            if (Dark)
            {
                Text = Color.FromArgb(237, 239, 242);
                Muted = Color.FromArgb(163, 173, 184);
                Title = Color.FromArgb(134, 182, 255);
                Accent = Color.FromArgb(15, 84, 174);
                AccentInk = Color.FromArgb(134, 182, 255);
                Danger = Color.FromArgb(248, 113, 113);
                Page = Color.FromArgb(13, 16, 22);
                Chrome = Color.FromArgb(6, 7, 9);
                Surface = Color.FromArgb(20, 25, 36);
                Surface2 = Color.FromArgb(26, 32, 48);
                Line = Mix(Page, gray, 0.22);
                LineSoft = Mix(Page, gray, 0.13);
                Glow = Brand;
                Ink = Text;
                InkSoft = Muted;
            }
            else
            {
                Text = Color.FromArgb(12, 14, 17);
                Muted = Color.FromArgb(79, 90, 102);
                Title = Color.FromArgb(79, 148, 240);
                Accent = Color.FromArgb(79, 148, 240);
                AccentInk = Color.FromArgb(15, 84, 174);
                Danger = Color.FromArgb(231, 76, 60);
                Page = Color.FromArgb(246, 247, 249);
                Chrome = Color.FromArgb(234, 237, 242);
                Surface = Color.White;
                Surface2 = Color.FromArgb(238, 241, 245);
                Line = Mix(Page, gray, 0.2);
                LineSoft = Mix(Page, gray, 0.13);
                Glow = Accent;
                Ink = Mix(Brand, AccentInk, 0.3);
                InkSoft = Mix(Ink, Surface, 0.3);
            }
        }

        static bool SystemDark()
        {
            try
            {
                using (var key = Microsoft.Win32.Registry.CurrentUser.OpenSubKey(@"Software\Microsoft\Windows\CurrentVersion\Themes\Personalize"))
                {
                    object value = key == null ? null : key.GetValue("AppsUseLightTheme");
                    return value is int && (int)value == 0;
                }
            }
            catch { return false; }
        }

        public static Color Mix(Color a, Color b, double amount)
        {
            return Color.FromArgb(
                (int)(a.R + (b.R - a.R) * amount),
                (int)(a.G + (b.G - a.G) * amount),
                (int)(a.B + (b.B - a.B) * amount));
        }

        public static Color Fade(Color color, int alpha)
        {
            return Color.FromArgb(Math.Max(0, Math.Min(255, alpha)), color);
        }

        public static Font Font(float px, bool semibold)
        {
            px = Math.Max(1f, px);
            if (semibold)
            {
                try { return new Font("Segoe UI Semibold", px, FontStyle.Regular, GraphicsUnit.Pixel); }
                catch { return new Font("Segoe UI", px, FontStyle.Bold, GraphicsUnit.Pixel); }
            }
            return new Font("Segoe UI", px, FontStyle.Regular, GraphicsUnit.Pixel);
        }

        public static GraphicsPath Rounded(RectangleF r, float radius)
        {
            var path = new GraphicsPath();
            float d = Math.Min(radius * 2, Math.Min(r.Width, r.Height));
            if (d <= 0.5f)
            {
                path.AddRectangle(r);
                return path;
            }
            path.AddArc(r.X, r.Y, d, d, 180, 90);
            path.AddArc(r.Right - d, r.Y, d, d, 270, 90);
            path.AddArc(r.Right - d, r.Bottom - d, d, d, 0, 90);
            path.AddArc(r.X, r.Bottom - d, d, d, 90, 90);
            path.CloseFigure();
            return path;
        }

        public static void FillRounded(Graphics g, Color color, RectangleF r, float radius)
        {
            using (var path = Rounded(r, radius))
            using (var b = new SolidBrush(color))
                g.FillPath(b, path);
        }

        public static void StrokeRounded(Graphics g, Color color, RectangleF r, float radius, float width)
        {
            using (var path = Rounded(r, radius))
            using (var p = new Pen(color, width))
                g.DrawPath(p, path);
        }
    }
}