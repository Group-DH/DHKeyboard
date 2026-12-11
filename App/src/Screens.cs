/**
    * @author Group DH Team
    * @see https://group-dh.com
    * @since 11/12/2026
**/

using System;
using System.Drawing;
using System.Drawing.Text;
using System.Runtime.InteropServices;
using System.Windows.Forms;

namespace DHKeyboard
{
    static class TouchScreens
    {
        public static bool HasTouch
        {
            get
            {
                int digitizer = Native.GetSystemMetrics(94);
                return (digitizer & 0x3) != 0 && (digitizer & 0x80) != 0;
            }
        }

        public static Screen Find()
        {
            var all = Screen.AllScreens;
            if (!string.IsNullOrEmpty(Settings.Screen))
                foreach (var s in all)
                    if (string.Equals(s.DeviceName, Settings.Screen, StringComparison.OrdinalIgnoreCase)) return s;
            string inside = InternalDevice();
            if (inside != null)
                foreach (var s in all)
                    if (string.Equals(s.DeviceName, inside, StringComparison.OrdinalIgnoreCase)) return s;
            return all.Length == 1 ? all[0] : null;
        }

        public static string InternalDevice()
        {
            try
            {
                uint paths, modes;
                if (Native.GetDisplayConfigBufferSizes(2, out paths, out modes) != 0) return null;
                var pathInfo = new Native.DISPLAYCONFIG_PATH_INFO[paths];
                var modeInfo = new Native.DISPLAYCONFIG_MODE_INFO[modes];
                if (Native.QueryDisplayConfig(2, ref paths, pathInfo, ref modes, modeInfo, IntPtr.Zero) != 0) return null;
                for (int i = 0; i < paths; i++)
                {
                    uint tech = pathInfo[i].outputTechnology;
                    if (tech != 0x80000000 && tech != 11 && tech != 13) continue;
                    var name = new Native.DISPLAYCONFIG_SOURCE_DEVICE_NAME
                    {
                        type = 1,
                        size = (uint)Marshal.SizeOf(typeof(Native.DISPLAYCONFIG_SOURCE_DEVICE_NAME)),
                        adapterLow = pathInfo[i].sourceAdapterLow,
                        adapterHigh = pathInfo[i].sourceAdapterHigh,
                        id = pathInfo[i].sourceId
                    };
                    if (Native.DisplayConfigGetDeviceInfo(ref name) == 0 && !string.IsNullOrEmpty(name.viewGdiDeviceName)) return name.viewGdiDeviceName;
                }
            }
            catch { }
            return null;
        }
    }

    sealed class PickerForm : Form
    {
        readonly KeyboardContext context;
        readonly Screen screen;
        bool mouseHint;

        public PickerForm(KeyboardContext context, Screen screen)
        {
            this.context = context;
            this.screen = screen;
            Text = "DHKeyboard";
            FormBorderStyle = FormBorderStyle.None;
            ShowInTaskbar = false;
            StartPosition = FormStartPosition.Manual;
            AutoScaleMode = AutoScaleMode.None;
            KeyPreview = true;
            BackColor = Theme.Page;
            DoubleBuffered = true;
            Bounds = screen.Bounds;
        }

        protected override CreateParams CreateParams
        {
            get
            {
                var cp = base.CreateParams;
                cp.ExStyle |= 0x8 | 0x80;
                return cp;
            }
        }

        protected override void WndProc(ref Message m)
        {
            if (m.Msg == 0x0246)
            {
                Native.POINTER_INFO info;
                uint id = (uint)((long)m.WParam & 0xFFFF);
                if (Native.GetPointerInfo(id, out info) && (info.pointerType == 2 || info.pointerType == 3))
                {
                    context.Picked(screen);
                    m.Result = IntPtr.Zero;
                    return;
                }
            }
            base.WndProc(ref m);
        }

        protected override void OnMouseDown(MouseEventArgs e)
        {
            base.OnMouseDown(e);
            if (((long)Native.GetMessageExtraInfo() & 0xFFFFFF00) == 0xFF515700) return;
            mouseHint = true;
            Invalidate();
        }

        protected override void OnKeyDown(KeyEventArgs e)
        {
            base.OnKeyDown(e);
            if (e.KeyCode == Keys.Escape) context.Cancel();
        }

        protected override void OnPaint(PaintEventArgs e)
        {
            var g = e.Graphics;
            g.Clear(Theme.Page);
            g.SmoothingMode = System.Drawing.Drawing2D.SmoothingMode.AntiAlias;
            g.TextRenderingHint = TextRenderingHint.AntiAliasGridFit;
            float u = Math.Min(ClientSize.Width, ClientSize.Height) / 22f;
            float cx = ClientSize.Width / 2f, cy = ClientSize.Height / 2f;
            Glyphs.Draw(g, "keyboard", new RectangleF(cx - u * 1.3f, cy - u * 5.2f, u * 2.6f, u * 2.6f), Theme.Title, 1.7f);
            using (var title = Theme.Font(u * 0.95f, true))
            using (var body = Theme.Font(u * 0.5f, false))
            using (var small = Theme.Font(u * 0.38f, false))
            using (var center = new StringFormat { Alignment = StringAlignment.Center, LineAlignment = StringAlignment.Center })
            using (var text = new SolidBrush(Theme.Text))
            using (var muted = new SolidBrush(Theme.Muted))
            using (var hint = new SolidBrush(Theme.Danger))
            {
                float width = Math.Min(ClientSize.Width - u * 2, u * 22);
                g.DrawString(Settings.T("Is this your touchscreen?", "Is dit je touchscreen?", "Est-ce votre écran tactile ?", "Ist das Ihr Touchscreen?"),
                    title, text, new RectangleF(cx - width / 2, cy - u * 2.2f, width, u * 1.6f), center);
                g.DrawString(Settings.T(
                    "Tap anywhere on this screen with your finger to lock the keyboard here.",
                    "Tik met je vinger ergens op dit scherm om het toetsenbord hier vast te zetten.",
                    "Touchez cet écran du doigt pour y fixer le clavier.",
                    "Tippen Sie mit dem Finger auf diesen Bildschirm, um die Tastatur hier festzusetzen."),
                    body, muted, new RectangleF(cx - width / 2, cy - u * 0.5f, width, u * 1.8f), center);
                if (mouseHint)
                    g.DrawString(Settings.T("Use your finger, not the mouse.", "Gebruik je vinger, niet de muis.", "Utilisez votre doigt, pas la souris.", "Benutzen Sie den Finger, nicht die Maus."),
                        body, hint, new RectangleF(cx - width / 2, cy + u * 1.4f, width, u), center);
                g.DrawString(Settings.T("Esc to cancel", "Esc om te annuleren", "Échap pour annuler", "Esc zum Abbrechen"),
                    small, muted, new RectangleF(cx - width / 2, ClientSize.Height - u * 2, width, u), center);
            }
        }
    }
}