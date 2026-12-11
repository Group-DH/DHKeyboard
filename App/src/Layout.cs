/**
    * @author Group DH Team
    * @see https://group-dh.com
    * @since 11/12/2026
**/

using System;
using System.Collections.Generic;
using System.Text;

namespace DHKeyboard
{
    enum KeyKind { Char, Text, Modifier, Fn, Action }

    enum Act { None, Help, BrightDown, BrightUp, Display, Backlight, Mute, VolDown, VolUp, Prev, Play, Next, Mic }

    sealed class Key
    {
        public string Id = "";
        public ushort Scan;
        public bool Ext;
        public float X, Y, W, H;
        public KeyKind Kind;
        public string Label = "";
        public string Icon = "";
        public int Align;
        public string Corner = "";
        public ushort FScan;
        public Act Act;
        public bool Led, Bump, NoRepeat;
        public string Base = "", Shift = "", AltGr = "";
        public bool Letter;
    }

    static class KeyLayout
    {
        public const float Width = 15.4f, TopRow = 0.62f, Height = TopRow + 5;

        public static List<Key> Build()
        {
            var keys = new List<Key>();
            string[] icons = { "help", "bright-down", "bright-up", "display", "backlight", "mute", "vol-down", "vol-up", "prev", "play", "next", "mic" };
            Act[] acts = { Act.Help, Act.BrightDown, Act.BrightUp, Act.Display, Act.Backlight, Act.Mute, Act.VolDown, Act.VolUp, Act.Prev, Act.Play, Act.Next, Act.Mic };
            ushort[] fscans = { 0x3B, 0x3C, 0x3D, 0x3E, 0x3F, 0x40, 0x41, 0x42, 0x43, 0x44, 0x57, 0x58 };

            float top = Width / 16f, x = 0, y = 0;
            Add(keys, new Key { Id = "esc", Scan = 0x01, Kind = KeyKind.Text, Label = "esc" }, ref x, y, top, TopRow);
            for (int i = 0; i < 12; i++)
            {
                Add(keys, new Key
                {
                    Id = "f" + (i + 1),
                    Kind = KeyKind.Action,
                    Icon = icons[i],
                    Act = acts[i],
                    FScan = fscans[i],
                    Corner = "f" + (i + 1),
                    Led = acts[i] == Act.Mute || acts[i] == Act.Mic
                }, ref x, y, top, TopRow);
            }
            Add(keys, new Key { Id = "insert", Scan = 0x52, Ext = true, Kind = KeyKind.Text, Label = "insert" }, ref x, y, top, TopRow);
            Add(keys, new Key { Id = "prtsc", Scan = 0x37, Ext = true, Kind = KeyKind.Text, Label = "prt sc", NoRepeat = true }, ref x, y, top, TopRow);
            Add(keys, new Key { Id = "delete", Scan = 0x53, Ext = true, Kind = KeyKind.Text, Label = "delete" }, ref x, y, top, TopRow);

            y = TopRow;
            x = 0;
            Char(keys, 0x29, ref x, y, 0.85f);
            for (ushort s = 0x02; s <= 0x0D; s++) Char(keys, s, ref x, y, 1);
            Add(keys, new Key { Id = "back", Scan = 0x0E, Kind = KeyKind.Text, Icon = "back", Align = 2 }, ref x, y, 1.55f, 1);
            Add(keys, new Key { Id = "home", Scan = 0x47, Ext = true, Kind = KeyKind.Text, Label = "home" }, ref x, y, 1, 1);

            y += 1;
            x = 0;
            Add(keys, new Key { Id = "tab", Scan = 0x0F, Kind = KeyKind.Text, Icon = "tab", Align = 1 }, ref x, y, 1.4f, 1);
            for (ushort s = 0x10; s <= 0x1B; s++) Char(keys, s, ref x, y, 1);
            Char(keys, 0x2B, ref x, y, 1);
            Add(keys, new Key { Id = "pgup", Scan = 0x49, Ext = true, Kind = KeyKind.Text, Label = "pg up" }, ref x, y, 1, 1);

            y += 1;
            x = 0;
            Add(keys, new Key { Id = "caps", Scan = 0x3A, Kind = KeyKind.Text, Label = "shift lock", Align = 1, Led = true, NoRepeat = true }, ref x, y, 1.6f, 1);
            for (ushort s = 0x1E; s <= 0x28; s++) Char(keys, s, ref x, y, 1);
            Add(keys, new Key { Id = "enter", Scan = 0x1C, Kind = KeyKind.Text, Icon = "enter", Align = 2 }, ref x, y, 1.8f, 1);
            Add(keys, new Key { Id = "pgdn", Scan = 0x51, Ext = true, Kind = KeyKind.Text, Label = "pg dn" }, ref x, y, 1, 1);

            y += 1;
            x = 0;
            Add(keys, new Key { Id = "lshift", Scan = 0x2A, Kind = KeyKind.Modifier, Icon = "shift", Align = 1 }, ref x, y, 2.1f, 1);
            for (ushort s = 0x2C; s <= 0x35; s++) Char(keys, s, ref x, y, 1);
            Add(keys, new Key { Id = "rshift", Scan = 0x36, Kind = KeyKind.Modifier, Icon = "shift", Align = 2, Corner = "pause" }, ref x, y, 2.3f, 1);
            Add(keys, new Key { Id = "end", Scan = 0x4F, Ext = true, Kind = KeyKind.Text, Label = "end" }, ref x, y, 1, 1);

            y += 1;
            x = 0;
            Add(keys, new Key { Id = "lctrl", Scan = 0x1D, Kind = KeyKind.Modifier, Label = "ctrl" }, ref x, y, 1.1f, 1);
            Add(keys, new Key { Id = "fn", Kind = KeyKind.Fn, Label = "fn" }, ref x, y, 1, 1);
            Add(keys, new Key { Id = "win", Scan = 0x5B, Ext = true, Kind = KeyKind.Text, Icon = "win", NoRepeat = true }, ref x, y, 1, 1);
            Add(keys, new Key { Id = "lalt", Scan = 0x38, Kind = KeyKind.Modifier, Label = "alt" }, ref x, y, 1.5f, 1);
            Add(keys, new Key { Id = "space", Scan = 0x39, Kind = KeyKind.Text }, ref x, y, 5.3f, 1);
            Add(keys, new Key { Id = "altgr", Scan = 0x38, Ext = true, Kind = KeyKind.Modifier, Label = "alt gr" }, ref x, y, 1.5f, 1);
            Char(keys, 0x56, ref x, y, 1);
            Add(keys, new Key { Id = "left", Scan = 0x4B, Ext = true, Kind = KeyKind.Text, Icon = "left" }, ref x, y, 1, 1);
            keys.Add(new Key { Id = "up", Scan = 0x48, Ext = true, Kind = KeyKind.Text, Icon = "up", X = x, Y = y, W = 1, H = 0.5f });
            Add(keys, new Key { Id = "down", Scan = 0x50, Ext = true, Kind = KeyKind.Text, Icon = "down" }, ref x, y + 0.5f, 1, 0.5f);
            Add(keys, new Key { Id = "right", Scan = 0x4D, Ext = true, Kind = KeyKind.Text, Icon = "right" }, ref x, y, 1, 1);

            foreach (var k in keys) if (k.Scan == 0x21 || k.Scan == 0x24) k.Bump = true;
            return keys;
        }

        static void Char(List<Key> keys, ushort scan, ref float x, float y, float w)
        {
            Add(keys, new Key { Id = "sc" + scan.ToString("X2"), Scan = scan, Kind = KeyKind.Char }, ref x, y, w, 1);
        }

        static void Add(List<Key> keys, Key key, ref float x, float y, float w, float h)
        {
            key.X = x;
            key.Y = y;
            key.W = w;
            key.H = h;
            keys.Add(key);
            x += w;
        }
    }

    static class KeyLabels
    {
        public static void Fill(List<Key> keys, IntPtr hkl)
        {
            var state = new byte[256];
            var buffer = new StringBuilder(8);
            foreach (var k in keys)
            {
                if (k.Kind != KeyKind.Char) continue;
                uint scan = k.Scan;
                uint vk = Native.MapVirtualKeyEx(scan, 3, hkl);
                k.Base = Read(vk, scan, state, buffer, hkl, false, false);
                k.Shift = Read(vk, scan, state, buffer, hkl, true, false);
                k.AltGr = Read(vk, scan, state, buffer, hkl, false, true);
                k.Letter = k.Base.Length == 1 && char.IsLetter(k.Base[0]) && k.Shift == k.Base.ToUpperInvariant();
                if (k.AltGr == k.Base || k.AltGr == k.Shift) k.AltGr = "";
            }
        }

        static string Read(uint vk, uint scan, byte[] state, StringBuilder buffer, IntPtr hkl, bool shift, bool altGr)
        {
            if (vk == 0) return "";
            Array.Clear(state, 0, state.Length);
            if (shift) state[0x10] = state[0xA0] = 0x80;
            if (altGr) state[0x11] = state[0xA2] = state[0x12] = state[0xA5] = 0x80;
            buffer.Clear();
            int count = Native.ToUnicodeEx(vk, scan, state, buffer, buffer.Capacity, 4, hkl);
            if (count == 0 || buffer.Length == 0) return "";
            string text = buffer.ToString(0, Math.Min(count < 0 ? 1 : count, buffer.Length));
            if (text.Length == 0 || char.IsControl(text[0]) || char.IsWhiteSpace(text[0])) return "";
            return text;
        }
    }
}