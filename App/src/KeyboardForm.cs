/**
    * @author Group DH Team
    * @see https://group-dh.com
    * @since 11/12/2026
**/

using System;
using System.Collections.Generic;
using System.Drawing;
using System.IO;
using System.Runtime.InteropServices;
using System.Windows.Forms;
using Microsoft.Win32;

namespace DHKeyboard
{
    sealed partial class KeyboardForm : Form
    {
        const uint MouseId = 0xFFFFFFFF;

        readonly KeyboardContext context;
        readonly List<Key> keys = KeyLayout.Build();
        readonly Timer tick = new Timer { Interval = 400 };
        FileSystemWatcher watcher;
        Rectangle locked;
        bool hasLock;
        IntPtr hkl;
        bool capsOn, muteOn, micOn;

        public KeyboardForm(KeyboardContext context)
        {
            this.context = context;
            Text = "DHKeyboard";
            FormBorderStyle = FormBorderStyle.None;
            ShowInTaskbar = false;
            StartPosition = FormStartPosition.Manual;
            AutoScaleMode = AutoScaleMode.None;
            BackColor = Theme.Page;
            SetStyle(ControlStyles.AllPaintingInWmPaint | ControlStyles.UserPaint | ControlStyles.Opaque | ControlStyles.OptimizedDoubleBuffer, true);
            try { Icon = Icon.ExtractAssociatedIcon(Application.ExecutablePath); } catch { }
            tick.Tick += (s, e) => Tick();
            repeat.Tick += (s, e) => Repeat();
            WatchTheme();
        }

        protected override bool ShowWithoutActivation { get { return true; } }

        protected override CreateParams CreateParams
        {
            get
            {
                var cp = base.CreateParams;
                cp.ExStyle |= 0x08000000 | 0x80 | 0x8;
                return cp;
            }
        }

        protected override void OnHandleCreated(EventArgs e)
        {
            base.OnHandleCreated(e);
            int off = 0;
            for (int i = 1; i <= 11; i++)
            {
                try { Native.SetWindowFeedbackSetting(Handle, i, 0, 4, ref off); } catch { }
            }
            tick.Start();
        }

        public void LockTo(Screen screen)
        {
            locked = screen.Bounds;
            hasLock = true;
            if (Bounds != locked) Bounds = locked;
            Arrange();
            Rebuild();
        }

        protected override void OnSizeChanged(EventArgs e)
        {
            base.OnSizeChanged(e);
            if (!hasLock) return;
            Arrange();
            Rebuild();
        }

        protected override void OnVisibleChanged(EventArgs e)
        {
            base.OnVisibleChanged(e);
            if (!Visible) ReleaseAll();
        }

        protected override void OnFormClosed(FormClosedEventArgs e)
        {
            ReleaseAll();
            tick.Stop();
            repeat.Stop();
            SystemEvents.UserPreferenceChanged -= OnPreference;
            if (watcher != null) watcher.Dispose();
            if (cache != null) cache.Dispose();
            base.OnFormClosed(e);
        }

        protected override void WndProc(ref Message m)
        {
            switch (m.Msg)
            {
                case 0x0021:
                case 0x024B:
                    m.Result = new IntPtr(3);
                    return;
                case 0x0112:
                    int command = (int)((long)m.WParam & 0xFFF0);
                    if (command == 0xF000 || command == 0xF010 || command == 0xF020 || command == 0xF030) return;
                    break;
                case 0x0046:
                    if (hasLock) LockPosition(m.LParam);
                    break;
                case 0x0245:
                case 0x0246:
                case 0x0247:
                    if (Pointer(ref m)) return;
                    break;
                case 0x024C:
                    PointerUp((uint)((long)m.WParam & 0xFFFF));
                    break;
            }
            base.WndProc(ref m);
        }

        void LockPosition(IntPtr lParam)
        {
            var pos = (Native.WINDOWPOS)Marshal.PtrToStructure(lParam, typeof(Native.WINDOWPOS));
            pos.x = locked.X;
            pos.y = locked.Y;
            pos.cx = locked.Width;
            pos.cy = locked.Height;
            pos.flags &= ~0x3u;
            Marshal.StructureToPtr(pos, lParam, false);
        }

        bool Pointer(ref Message m)
        {
            uint id = (uint)((long)m.WParam & 0xFFFF);
            Native.POINTER_INFO info;
            if (!Native.GetPointerInfo(id, out info) || info.pointerType == 4) return false;
            var pt = PointToClient(new Point(info.ptPixelLocation.X, info.ptPixelLocation.Y));
            if (m.Msg == 0x0246) PointerDown(id, pt, info.pointerType == 2 && IsPalm(id));
            else if (m.Msg == 0x0245) PointerMove(id, pt);
            else PointerUp(id);
            m.Result = IntPtr.Zero;
            return true;
        }

        bool IsPalm(uint id)
        {
            Native.POINTER_TOUCH_INFO touch;
            if (!Native.GetPointerTouchInfo(id, out touch) || (touch.touchMask & 1) == 0) return false;
            int size = Math.Max(touch.rcContact.Right - touch.rcContact.Left, touch.rcContact.Bottom - touch.rcContact.Top);
            return size > 1.4f * unit;
        }

        static bool FromTouch()
        {
            return ((long)Native.GetMessageExtraInfo() & 0xFFFFFF00) == 0xFF515700;
        }

        protected override void OnMouseDown(MouseEventArgs e)
        {
            base.OnMouseDown(e);
            if (e.Button != MouseButtons.Left || FromTouch()) return;
            PointerDown(MouseId, e.Location, false);
        }

        protected override void OnMouseUp(MouseEventArgs e)
        {
            base.OnMouseUp(e);
            if (e.Button == MouseButtons.Left) PointerUp(MouseId);
        }

        void Tick()
        {
            if (!Visible) return;
            StayOnTop();
            if (hasLock && Bounds != locked) Bounds = locked;
            var foreground = Native.GetForegroundWindow();
            if (foreground != IntPtr.Zero && foreground != Handle)
            {
                IntPtr layout = Native.GetKeyboardLayout(Native.GetWindowThreadProcessId(foreground, IntPtr.Zero));
                if (layout != IntPtr.Zero && layout != hkl)
                {
                    hkl = layout;
                    KeyLabels.Fill(keys, hkl);
                    Rebuild();
                }
            }
            SetLed("caps", ref capsOn, IsKeyLocked(Keys.CapsLock));
            SetLed("f6", ref muteOn, Audio.Muted(false));
            SetLed("f12", ref micOn, Audio.Muted(true));
        }

        void StayOnTop()
        {
            var friends = new List<IntPtr>();
            bool reached = false, wrong = false;
            Native.EnumWindows((h, l) =>
            {
                if (h == Handle)
                {
                    reached = true;
                    return true;
                }
                if (!Native.IsWindowVisible(h)) return true;
                int ex = Native.GetWindowLong(h, -20);
                if ((ex & 0x8) == 0) return !reached;
                int cloaked;
                if (Native.DwmGetWindowAttribute(h, 14, out cloaked, 4) == 0 && cloaked != 0) return true;
                Native.RECT r;
                if (!Native.GetWindowRect(h, out r) || r.Right <= r.Left || r.Bottom <= r.Top) return true;
                if (Friend(h))
                {
                    friends.Add(h);
                    if (reached) wrong = true;
                }
                else if (!reached && (ex & 0x20) == 0 && Rectangle.FromLTRB(r.Left, r.Top, r.Right, r.Bottom).IntersectsWith(Bounds)) wrong = true;
                return true;
            }, IntPtr.Zero);
            if (!wrong) return;
            Native.SetWindowPos(Handle, new IntPtr(-1), 0, 0, 0, 0, 0x1 | 0x2 | 0x10);
            for (int i = friends.Count - 1; i >= 0; i--)
                Native.SetWindowPos(friends[i], new IntPtr(-1), 0, 0, 0, 0, 0x1 | 0x2 | 0x10 | 0x200);
        }

        readonly Dictionary<uint, bool> friendly = new Dictionary<uint, bool>();

        bool Friend(IntPtr h)
        {
            uint pid;
            Native.GetWindowThreadProcessId(h, out pid);
            bool known;
            if (friendly.TryGetValue(pid, out known)) return known;
            try
            {
                using (var p = System.Diagnostics.Process.GetProcessById((int)pid))
                    known = string.Equals(p.ProcessName, "DHIcarus", StringComparison.OrdinalIgnoreCase);
            }
            catch { known = false; }
            if (friendly.Count > 256) friendly.Clear();
            friendly[pid] = known;
            return known;
        }

        void ShareFloor(float top)
        {
            if (!IsHandleCreated || ClientSize.Height <= 0) return;
            int share = 1 + (int)Math.Max(0, Math.Min(10000, top * 10000f / ClientSize.Height));
            Native.SetProp(Handle, "DHKeyboard.Floor", new IntPtr(share));
        }

        protected override void OnHandleDestroyed(EventArgs e)
        {
            Native.RemoveProp(Handle, "DHKeyboard.Floor");
            base.OnHandleDestroyed(e);
        }

        void SetLed(string id, ref bool field, bool value)
        {
            if (field == value) return;
            field = value;
            foreach (var k in keys)
                if (k.Id == id) RedrawKey(k);
        }

        bool LedOn(Key k)
        {
            switch (k.Id)
            {
                case "caps": return capsOn;
                case "f6": return muteOn;
                case "f12": return micOn;
                default: return false;
            }
        }

        void WatchTheme()
        {
            try
            {
                Directory.CreateDirectory(Settings.SharedFolder);
                watcher = new FileSystemWatcher(Settings.SharedFolder, "*.json")
                {
                    NotifyFilter = NotifyFilters.LastWrite | NotifyFilters.FileName | NotifyFilters.CreationTime,
                    SynchronizingObject = this
                };
                watcher.Changed += (s, e) => SharedChanged(e.Name);
                watcher.Created += (s, e) => SharedChanged(e.Name);
                watcher.Renamed += (s, e) => SharedChanged(e.Name);
                watcher.EnableRaisingEvents = true;
            }
            catch { }
            SystemEvents.UserPreferenceChanged += OnPreference;
        }

        void OnPreference(object sender, UserPreferenceChangedEventArgs e)
        {
            try { if (IsHandleCreated) BeginInvoke(new Action(ThemeChanged)); } catch { }
        }

        void SharedChanged(string name)
        {
            if (string.Equals(name, Settings.SharedThemeFile, StringComparison.OrdinalIgnoreCase)) ThemeChanged();
            else if (string.Equals(name, Settings.SharedLanguageFile, StringComparison.OrdinalIgnoreCase)) LanguageChanged();
        }

        void LanguageChanged()
        {
            string shared = Settings.ReadSharedLanguage();
            if (shared == null || shared == Settings.Language) return;
            Settings.Language = shared;
            Settings.Save();
            if (panelOpen) Invalidate();
        }

        void ThemeChanged()
        {
            string shared = Settings.ReadSharedTheme();
            if (shared != null) Settings.Theme = shared;
            bool dark = Theme.Dark;
            Theme.Apply();
            if (dark != Theme.Dark) Rebuild();
            else if (panelOpen) Invalidate();
        }
    }
}