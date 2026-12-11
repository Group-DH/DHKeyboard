/**
    * @author Group DH Team
    * @see https://group-dh.com
    * @since 11/12/2026
**/

using System;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Drawing.Imaging;
using System.Drawing.Text;
using System.Windows.Forms;

namespace DHKeyboard
{
    sealed partial class KeyboardForm
    {
        Bitmap cache;
        float unit, kbLeft, kbTop;
        RectangleF pad, gear;
        PointF brandAt;
        Font fLetter, fSymbol, fSmall, fText, fTiny, fPanel, fPanelBold;

        void Arrange()
        {
            int w = ClientSize.Width, h = ClientSize.Height;
            if (w < 10 || h < 10) return;
            const float head = 1.1f, foot = 0.15f;
            float below = Settings.Touchpad ? 2.2f : 0f;
            unit = Math.Min(w / (KeyLayout.Width + 1f), h / (head + KeyLayout.Height + 0.4f + below + foot));
            if (Settings.Touchpad) below = Math.Max(2.2f, Math.Min(3.8f, h / unit - head - KeyLayout.Height - 0.4f - foot));
            kbLeft = (w - KeyLayout.Width * unit) / 2f;
            float belowTop = h - (below + foot) * unit;
            if (!Settings.Touchpad) belowTop = h - foot * unit + 0.2f * unit;
            kbTop = belowTop - (KeyLayout.Height + 0.4f) * unit;
            float padW = Math.Min(7.4f, below * 2.05f) * unit;
            pad = Settings.Touchpad ? new RectangleF((w - padW) / 2f, belowTop, padW, below * unit) : RectangleF.Empty;
            float margin = Math.Min(0.25f * unit, kbLeft);
            gear = new RectangleF(w - margin - 0.7f * unit, 0.15f * unit, 0.7f * unit, 0.7f * unit);
            brandAt = new PointF(margin + 0.05f * unit, gear.Y + gear.Height / 2f - 0.1f * unit);
            ShareFloor(kbTop - 0.2f * unit);
            MakeFonts();
            if (hkl == IntPtr.Zero)
            {
                hkl = Native.GetKeyboardLayout(0);
                KeyLabels.Fill(keys, hkl);
            }
        }

        void MakeFonts()
        {
            foreach (var f in new[] { fLetter, fSymbol, fSmall, fText, fTiny, fPanel, fPanelBold })
                if (f != null) f.Dispose();
            fLetter = Theme.Font(unit * 0.34f, false);
            fSymbol = Theme.Font(unit * 0.25f, false);
            fSmall = Theme.Font(unit * 0.2f, false);
            fText = Theme.Font(unit * 0.185f, false);
            fTiny = Theme.Font(unit * 0.135f, false);
            fPanel = Theme.Font(unit * 0.2f, false);
            fPanelBold = Theme.Font(unit * 0.24f, true);
        }

        void Rebuild()
        {
            int w = ClientSize.Width, h = ClientSize.Height;
            if (unit <= 0 || w < 10 || h < 10) return;
            if (cache == null || cache.Width != w || cache.Height != h)
            {
                if (cache != null) cache.Dispose();
                cache = new Bitmap(w, h, PixelFormat.Format32bppPArgb);
            }
            using (var g = Graphics.FromImage(cache)) DrawStatic(g);
            BackColor = Theme.Page;
            Invalidate();
        }

        RectangleF Cell(Key k)
        {
            return new RectangleF(kbLeft + k.X * unit, kbTop + k.Y * unit, k.W * unit, k.H * unit);
        }

        RectangleF Face(Key k)
        {
            var c = Cell(k);
            float gx = 0.065f * unit, gy = k.H < 0.6f && k.Y > 0.1f ? 0.035f * unit : gx;
            return new RectangleF(c.X + gx, c.Y + gy, c.Width - 2 * gx, c.Height - 2 * gy);
        }

        Rectangle GlowArea(Key k)
        {
            var r = Face(k);
            r.Inflate(0.2f * unit + 2, 0.2f * unit + 2);
            return Rectangle.Ceiling(r);
        }

        void RedrawKey(Key k)
        {
            if (unit > 0) Invalidate(GlowArea(k));
        }

        void Prepare(Graphics g)
        {
            g.SmoothingMode = SmoothingMode.AntiAlias;
            g.TextRenderingHint = TextRenderingHint.AntiAliasGridFit;
            g.PixelOffsetMode = PixelOffsetMode.HighQuality;
        }

        void DrawStatic(Graphics g)
        {
            Prepare(g);
            g.Clear(Theme.Page);
            var area = new RectangleF(kbLeft - 2.5f * unit, kbTop - 2f * unit, (KeyLayout.Width + 5) * unit, (KeyLayout.Height + 4) * unit);
            using (var path = new GraphicsPath())
            {
                path.AddEllipse(area);
                using (var b = new PathGradientBrush(path) { CenterColor = Theme.Fade(Theme.Brand, Theme.Dark ? 38 : 26), SurroundColors = new[] { Theme.Fade(Theme.Brand, 0) } })
                    g.FillPath(b, path);
            }
            var well = new RectangleF(kbLeft - 0.2f * unit, kbTop - 0.2f * unit, (KeyLayout.Width + 0.4f) * unit, (KeyLayout.Height + 0.4f) * unit);
            Theme.FillRounded(g, Theme.Chrome, well, 0.28f * unit);
            Theme.StrokeRounded(g, Theme.LineSoft, well, 0.28f * unit, Math.Max(1f, unit * 0.012f));
            foreach (var k in keys) DrawKey(g, k, 0, false);
            if (!pad.IsEmpty)
            {
                Theme.FillRounded(g, Theme.Dark ? Theme.Surface : Color.White, pad, 0.22f * unit);
                Theme.StrokeRounded(g, Theme.Line, pad, 0.22f * unit, Math.Max(1f, unit * 0.012f));
            }
            DrawGear(g, false);
            DrawBrand(g);
        }

        protected override void OnPaint(PaintEventArgs e)
        {
            var g = e.Graphics;
            if (cache == null)
            {
                g.Clear(Theme.Page);
                return;
            }
            var clip = e.ClipRectangle;
            g.CompositingMode = CompositingMode.SourceCopy;
            g.DrawImage(cache, clip, clip, GraphicsUnit.Pixel);
            g.CompositingMode = CompositingMode.SourceOver;
            Prepare(g);
            foreach (var k in keys)
            {
                int state = StateOf(k);
                bool led = LedOn(k);
                if (state == 0 && !led) continue;
                if (!GlowArea(k).IntersectsWith(clip)) continue;
                DrawKey(g, k, state, led);
            }
            if (fingers.Count > 0) DrawFingers(g);
            if (panelOpen)
            {
                DrawGear(g, true);
                DrawPanel(g);
            }
        }

        void DrawKey(Graphics g, Key k, int state, bool led)
        {
            var r = Face(k);
            float radius = 0.1f * unit, line = Math.Max(1f, unit * 0.012f);
            Color baseFill = Theme.Dark ? Theme.Surface : Color.White;
            Color glow = Theme.Glow;
            Color fill = baseFill, border = Theme.Line;
            if (state == 1) { fill = Theme.Mix(baseFill, glow, Theme.Dark ? 0.38 : 0.2); border = glow; }
            else if (state == 2) { fill = Theme.Mix(baseFill, glow, Theme.Dark ? 0.14 : 0.08); border = glow; }
            else if (state == 3) { fill = Theme.Mix(baseFill, glow, Theme.Dark ? 0.28 : 0.16); border = glow; }

            if (state == 1)
            {
                for (int i = 4; i >= 1; i--)
                {
                    var halo = r;
                    halo.Inflate(i * 0.04f * unit, i * 0.04f * unit);
                    Theme.FillRounded(g, Theme.Fade(glow, Theme.Dark ? 30 : 20), halo, radius + i * 0.04f * unit);
                }
            }
            else if (Settings.Backlight == 2)
            {
                var rim = r;
                rim.Inflate(0.035f * unit, 0.035f * unit);
                Theme.FillRounded(g, Theme.Fade(glow, Theme.Dark ? 70 : 45), rim, radius + 0.035f * unit);
            }
            else if (!Theme.Dark && state == 0)
            {
                var shadow = r;
                shadow.Offset(0, 0.03f * unit);
                Theme.FillRounded(g, Theme.Mix(Theme.Chrome, Color.FromArgb(128, 128, 128), 0.3), shadow, radius);
            }

            Theme.FillRounded(g, fill, r, radius);
            if (Theme.Dark)
            {
                using (var path = Theme.Rounded(r, radius))
                using (var b = new LinearGradientBrush(new RectangleF(r.X, r.Y - 1, r.Width, r.Height + 2), Color.FromArgb(state == 1 ? 46 : 18, 255, 255, 255), Color.FromArgb(0, 255, 255, 255), 90f))
                    g.FillPath(b, path);
            }
            Theme.StrokeRounded(g, border, r, radius, state == 0 ? line : line * 1.8f);
            DrawLabels(g, k, r, state);
            if (k.Led || (k.Kind == KeyKind.Fn && led)) DrawLed(g, k, r, led);
        }

        void DrawLed(Graphics g, Key k, RectangleF r, bool on)
        {
            float size = 0.09f * unit;
            var center = k.Kind == KeyKind.Action
                ? new PointF(r.Right - 0.1f * unit, r.Y + r.Height / 2)
                : new PointF(r.Right - 0.14f * unit, r.Y + 0.14f * unit);
            if (on)
            {
                using (var b = new SolidBrush(Theme.Fade(Theme.Brand, 60)))
                    g.FillEllipse(b, center.X - size, center.Y - size, size * 2, size * 2);
            }
            using (var b = new SolidBrush(on ? Theme.Brand : Theme.Line))
                g.FillEllipse(b, center.X - size / 2, center.Y - size / 2, size, size);
        }

        void DrawLabels(Graphics g, Key k, RectangleF r, int state)
        {
            Color main = Settings.Backlight == 0 ? Theme.InkSoft : Theme.Ink;
            Color sub = Settings.Backlight == 0 ? Theme.Mix(Theme.InkSoft, Theme.Page, 0.35) : Theme.InkSoft;
            if (state == 1 && Theme.Dark) main = Color.White;
            float p = 0.12f * unit;
            var inner = new RectangleF(r.X + p, r.Y + p * 0.7f, r.Width - 2 * p, r.Height - 1.5f * p);
            float stroke = 1.9f;

            switch (k.Kind)
            {
                case KeyKind.Char:
                    if (k.Letter)
                    {
                        Label(g, k.Base.ToUpperInvariant(), fLetter, main, r, StringAlignment.Center, StringAlignment.Center);
                        if (k.AltGr != "") Label(g, k.AltGr, fSmall, sub, inner, StringAlignment.Far, StringAlignment.Far);
                    }
                    else if (k.Shift != "" && k.Shift != k.Base)
                    {
                        Label(g, k.Shift, fSymbol, main, inner, StringAlignment.Near, StringAlignment.Near);
                        Label(g, k.Base, fSymbol, main, inner, StringAlignment.Near, StringAlignment.Far);
                        if (k.AltGr != "") Label(g, k.AltGr, fSmall, sub, inner, StringAlignment.Far, StringAlignment.Far);
                    }
                    else if (k.Base != "")
                    {
                        Label(g, k.Base, fSymbol, main, r, StringAlignment.Center, StringAlignment.Center);
                        if (k.AltGr != "") Label(g, k.AltGr, fSmall, sub, inner, StringAlignment.Far, StringAlignment.Far);
                    }
                    if (k.Bump)
                    {
                        using (var pen = new Pen(sub, Math.Max(1f, unit * 0.025f)) { StartCap = LineCap.Round, EndCap = LineCap.Round })
                            g.DrawLine(pen, r.X + r.Width / 2 - 0.09f * unit, r.Bottom - 0.13f * unit, r.X + r.Width / 2 + 0.09f * unit, r.Bottom - 0.13f * unit);
                    }
                    break;
                case KeyKind.Action:
                    float box = Math.Min(r.Height * 0.62f, 0.3f * unit);
                    Glyphs.Draw(g, k.Icon, new RectangleF(r.X + (r.Width - box) / 2 + 0.04f * unit, r.Y + (r.Height - box) / 2, box, box), main, stroke);
                    Label(g, k.Corner, fTiny, sub, new RectangleF(r.X + 0.07f * unit, r.Y + 0.04f * unit, r.Width, r.Height), StringAlignment.Near, StringAlignment.Near);
                    break;
                default:
                    if (k.Icon != "")
                    {
                        float size = Math.Min(r.Height * 0.62f, (k.Id == "tab" ? 0.42f : 0.32f) * unit);
                        float x = k.Align == 1 ? inner.X : k.Align == 2 ? inner.Right - size : r.X + (r.Width - size) / 2;
                        Glyphs.Draw(g, k.Icon, new RectangleF(x, r.Y + (r.Height - size) / 2, size, size), main, stroke);
                    }
                    if (k.Label != "")
                    {
                        var align = k.Align == 1 ? StringAlignment.Near : k.Align == 2 ? StringAlignment.Far : StringAlignment.Center;
                        Label(g, k.Label, fText, main, k.Align == 0 ? r : inner, align, StringAlignment.Center);
                    }
                    if (k.Corner != "") Label(g, k.Corner, fTiny, sub, inner, StringAlignment.Near, StringAlignment.Near);
                    break;
            }
        }

        static void Label(Graphics g, string text, Font font, Color color, RectangleF box, StringAlignment horizontal, StringAlignment vertical)
        {
            if (string.IsNullOrEmpty(text)) return;
            using (var format = (StringFormat)StringFormat.GenericTypographic.Clone())
            using (var b = new SolidBrush(color))
            {
                format.Alignment = horizontal;
                format.LineAlignment = vertical;
                format.FormatFlags |= StringFormatFlags.NoWrap | StringFormatFlags.NoClip;
                g.DrawString(text, font, b, box, format);
            }
        }

        void DrawGear(Graphics g, bool active)
        {
            float radius = 0.16f * unit, line = Math.Max(1f, unit * 0.012f);
            Theme.FillRounded(g, active ? Theme.Mix(Theme.Dark ? Theme.Surface : Color.White, Theme.Glow, Theme.Dark ? 0.3 : 0.16) : (Theme.Dark ? Theme.Surface : Color.White), gear, radius);
            Theme.StrokeRounded(g, active ? Theme.Glow : Theme.Line, gear, radius, active ? line * 1.8f : line);
            float size = gear.Width * 0.62f;
            Glyphs.Draw(g, "gear", new RectangleF(gear.X + (gear.Width - size) / 2, gear.Y + (gear.Height - size) / 2, size, size), Theme.Title, 1.9f);
        }

        void DrawBrand(Graphics g)
        {
            using (var font = Theme.Font(unit * 0.17f, true))
            using (var b = new SolidBrush(Theme.Muted))
            {
                float x = brandAt.X;
                foreach (char ch in "GROUP DH")
                {
                    string s = ch.ToString();
                    float width = ch == ' ' ? font.Size * 0.4f : g.MeasureString(s, font, PointF.Empty, StringFormat.GenericTypographic).Width;
                    if (ch != ' ') g.DrawString(s, font, b, x, brandAt.Y, StringFormat.GenericTypographic);
                    x += width + font.Size * 0.38f;
                }
            }
        }
    }
}