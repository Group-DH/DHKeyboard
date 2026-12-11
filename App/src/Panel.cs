/**
    * @author Group DH Team
    * @see https://group-dh.com
    * @since 11/12/2026
**/

using System;
using System.Drawing;

namespace DHKeyboard
{
    sealed partial class KeyboardForm
    {
        static readonly string[] ThemeValues = { "light", "dark", "system" };
        static readonly string[] PanelIcons = { "moon", "globe", "sound", "pad", "screen", "power" };

        bool panelOpen;
        RectangleF panelRect;

        void OpenPanel()
        {
            panelOpen = true;
            KeySound.Play();
            Invalidate();
        }

        void ClosePanel()
        {
            panelOpen = false;
            Invalidate();
        }

        void LayoutPanel()
        {
            float pad = 0.18f * unit;
            float h = pad * 2 + 0.9f * unit + 0.12f * unit + 0.8f * unit * 6;
            float w = 6.6f * unit;
            float right = gear.Left - 0.2f * unit;
            float top = Math.Max(0.1f * unit, Math.Min(gear.Top, ClientSize.Height - h - 0.1f * unit));
            panelRect = new RectangleF(right - w, top, w, h);
        }

        RectangleF PanelRow(int i)
        {
            float pad = 0.18f * unit;
            float y = panelRect.Y + pad + 0.9f * unit + 0.12f * unit + i * 0.8f * unit;
            return new RectangleF(panelRect.X + pad, y, panelRect.Width - 2 * pad, 0.8f * unit);
        }

        RectangleF PanelControl(int i)
        {
            var r = PanelRow(i);
            if (i <= 1) return new RectangleF(r.Right - 3.6f * unit, r.Y + 0.14f * unit, 3.6f * unit, r.Height - 0.28f * unit);
            return new RectangleF(r.Right - 0.8f * unit, r.Y + (r.Height - 0.44f * unit) / 2, 0.8f * unit, 0.44f * unit);
        }

        string[] PanelLabels()
        {
            return new[]
            {
                Settings.T("Theme", "Thema", "Thème", "Design"),
                Settings.T("Language", "Taal", "Langue", "Sprache"),
                Settings.T("Key sound", "Toetsgeluid", "Son des touches", "Tastenton"),
                Settings.T("Touchpad", "Touchpad", "Pavé tactile", "Touchpad"),
                Settings.T("Choose another touchscreen", "Ander touchscreen kiezen", "Choisir un autre écran tactile", "Anderen Touchscreen wählen"),
                Settings.T("Close keyboard", "Toetsenbord sluiten", "Fermer le clavier", "Tastatur schließen")
            };
        }

        string[] ThemeLabels()
        {
            return new[]
            {
                Settings.T("Light", "Licht", "Clair", "Hell"),
                Settings.T("Dark", "Donker", "Sombre", "Dunkel"),
                Settings.T("System", "Systeem", "Système", "System")
            };
        }

        void PanelTap(Point pt)
        {
            LayoutPanel();
            if (!panelRect.Contains(pt))
            {
                ClosePanel();
                return;
            }
            for (int i = 0; i < 6; i++)
            {
                if (!PanelRow(i).Contains(pt)) continue;
                KeySound.Play();
                switch (i)
                {
                    case 0:
                        int theme = Segment(PanelControl(0), 3, pt);
                        if (theme < 0) return;
                        Settings.Theme = ThemeValues[theme];
                        Settings.Save();
                        Settings.WriteSharedTheme();
                        Theme.Apply();
                        Rebuild();
                        break;
                    case 1:
                        int language = Segment(PanelControl(1), 4, pt);
                        if (language < 0) return;
                        Settings.Language = Settings.Languages[language];
                        Settings.Save();
                        Settings.WriteSharedLanguage();
                        Invalidate();
                        break;
                    case 2:
                        Settings.Sound = !Settings.Sound;
                        Settings.Save();
                        Invalidate();
                        break;
                    case 3:
                        Settings.Touchpad = !Settings.Touchpad;
                        Settings.Save();
                        ResetPad();
                        Arrange();
                        Rebuild();
                        break;
                    case 4:
                        ClosePanel();
                        context.Pick();
                        break;
                    case 5:
                        context.Quit();
                        break;
                }
                return;
            }
        }

        static int Segment(RectangleF r, int count, Point pt)
        {
            if (!r.Contains(pt)) return -1;
            return Math.Max(0, Math.Min(count - 1, (int)((pt.X - r.X) / (r.Width / count))));
        }

        void DrawPanel(Graphics g)
        {
            LayoutPanel();
            float radius = 0.22f * unit, line = Math.Max(1f, unit * 0.012f), pad = 0.18f * unit;
            for (int i = 4; i >= 1; i--)
            {
                var shadow = panelRect;
                shadow.Inflate(i * 0.05f * unit, i * 0.05f * unit);
                shadow.Offset(0, 0.06f * unit);
                Theme.FillRounded(g, Theme.Fade(Color.Black, Theme.Dark ? 34 : 12), shadow, radius + i * 0.05f * unit);
            }
            Theme.FillRounded(g, Theme.Page, panelRect, radius);
            Theme.StrokeRounded(g, Theme.Line, panelRect, radius, line);

            var head = new RectangleF(panelRect.X + pad, panelRect.Y + pad, panelRect.Width - 2 * pad, 0.9f * unit);
            float logo = 0.5f * unit;
            Glyphs.Draw(g, "keyboard", new RectangleF(head.X + 0.05f * unit, head.Y + (head.Height - logo) / 2, logo, logo), Theme.Title, 1.9f);
            Label(g, "DHKeyboard", fPanelBold, Theme.Text, new RectangleF(head.X + 0.75f * unit, head.Y, head.Width, head.Height), StringAlignment.Near, StringAlignment.Center);
            Label(g, "v" + typeof(KeyboardForm).Assembly.GetName().Version.ToString(3), fPanel, Theme.Muted, head, StringAlignment.Far, StringAlignment.Center);
            using (var pen = new Pen(Theme.LineSoft, line))
                g.DrawLine(pen, head.X, head.Bottom + 0.06f * unit, head.Right, head.Bottom + 0.06f * unit);

            var labels = PanelLabels();
            for (int i = 0; i < 6; i++)
            {
                var r = PanelRow(i);
                Color text = i == 5 ? Theme.Danger : Theme.Text;
                Color icon = i == 5 ? Theme.Danger : Theme.Muted;
                float size = 0.36f * unit;
                Glyphs.Draw(g, PanelIcons[i], new RectangleF(r.X + 0.05f * unit, r.Y + (r.Height - size) / 2, size, size), icon, 1.8f);
                Label(g, labels[i], fPanel, text, new RectangleF(r.X + 0.6f * unit, r.Y, r.Width, r.Height), StringAlignment.Near, StringAlignment.Center);
                switch (i)
                {
                    case 0: Segmented(g, PanelControl(0), ThemeLabels(), Array.IndexOf(ThemeValues, Settings.Theme)); break;
                    case 1: Segmented(g, PanelControl(1), new[] { "EN", "NL", "FR", "DE" }, Array.IndexOf(Settings.Languages, Settings.Language)); break;
                    case 2: Switch(g, PanelControl(2), Settings.Sound); break;
                    case 3: Switch(g, PanelControl(3), Settings.Touchpad); break;
                    case 4:
                        float arrow = 0.3f * unit;
                        Glyphs.Draw(g, "right", new RectangleF(r.Right - arrow, r.Y + (r.Height - arrow) / 2, arrow, arrow), Theme.Muted, 1.9f);
                        break;
                }
            }
        }

        void Segmented(Graphics g, RectangleF r, string[] items, int active)
        {
            Theme.FillRounded(g, Theme.Dark ? Theme.Surface2 : Theme.Chrome, r, r.Height / 2);
            float w = r.Width / items.Length;
            for (int i = 0; i < items.Length; i++)
            {
                var segment = new RectangleF(r.X + i * w, r.Y, w, r.Height);
                if (i == active)
                {
                    var fill = segment;
                    fill.Inflate(-0.04f * unit, -0.04f * unit);
                    Theme.FillRounded(g, Theme.Accent, fill, fill.Height / 2);
                }
                Label(g, items[i], fPanel, i == active ? Color.White : Theme.Muted, segment, StringAlignment.Center, StringAlignment.Center);
            }
        }

        void Switch(Graphics g, RectangleF r, bool on)
        {
            Theme.FillRounded(g, on ? Theme.Accent : Theme.Line, r, r.Height / 2);
            float inset = 0.05f * unit, knob = r.Height - inset * 2;
            float x = on ? r.Right - knob - inset : r.X + inset;
            using (var b = new SolidBrush(Color.White))
                g.FillEllipse(b, x, r.Y + inset, knob, knob);
        }
    }
}