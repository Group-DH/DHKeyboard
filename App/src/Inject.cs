/**
    * @author Group DH Team
    * @see https://group-dh.com
    * @since 11/12/2026
**/

using System;
using System.Runtime.InteropServices;

namespace DHKeyboard
{
    static class Inject
    {
        public const uint LeftDown = 0x2, LeftUp = 0x4, RightDown = 0x8, RightUp = 0x10, MiddleDown = 0x20, MiddleUp = 0x40, Wheel = 0x800, HWheel = 0x1000, Move = 0x1;

        static readonly IntPtr Mark = new IntPtr(0x44484B42);
        static readonly int Size = Marshal.SizeOf(typeof(Native.INPUT));

        public static void Scan(ushort scan, bool extended, bool up)
        {
            var input = new Native.INPUT { type = 1 };
            input.u.ki = new Native.KEYBDINPUT
            {
                wScan = scan,
                dwFlags = 0x8u | (extended ? 0x1u : 0u) | (up ? 0x2u : 0u),
                dwExtraInfo = Mark
            };
            Native.SendInput(1, new[] { input }, Size);
        }

        public static void Vk(ushort vk, bool up)
        {
            var input = new Native.INPUT { type = 1 };
            input.u.ki = new Native.KEYBDINPUT
            {
                wVk = vk,
                dwFlags = up ? 0x2u : 0u,
                dwExtraInfo = Mark
            };
            Native.SendInput(1, new[] { input }, Size);
        }

        public static void Mouse(uint flags, int data)
        {
            var input = new Native.INPUT { type = 0 };
            input.u.mi = new Native.MOUSEINPUT { dwFlags = flags, mouseData = unchecked((uint)data), dwExtraInfo = Mark };
            Native.SendInput(1, new[] { input }, Size);
        }

        public static void MoveTo(int x, int y)
        {
            int left = Native.GetSystemMetrics(76), top = Native.GetSystemMetrics(77);
            int width = Math.Max(1, Native.GetSystemMetrics(78)), height = Math.Max(1, Native.GetSystemMetrics(79));
            x = Math.Max(left, Math.Min(left + width - 1, x));
            y = Math.Max(top, Math.Min(top + height - 1, y));
            var input = new Native.INPUT { type = 0 };
            input.u.mi = new Native.MOUSEINPUT
            {
                dx = Math.Min(65535, (int)((x - left + 0.5) * 65536.0 / width)),
                dy = Math.Min(65535, (int)((y - top + 0.5) * 65536.0 / height)),
                dwFlags = 0x1u | 0x8000u | 0x4000u,
                dwExtraInfo = Mark
            };
            Native.SendInput(1, new[] { input }, Size);
        }
    }
}