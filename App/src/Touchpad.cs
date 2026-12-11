/**
    * @author Group DH Team
    * @see https://group-dh.com
    * @since 11/12/2026
**/

using System;
using System.Collections.Generic;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Linq;

namespace DHKeyboard
{
    sealed partial class KeyboardForm
    {
        sealed class Finger
        {
            public PointF Last;
            public DateTime Time;
            public float Travel;
        }

        readonly Dictionary<uint, Finger> fingers = new Dictionary<uint, Finger>();
        DateTime gestureStart, lastTap = DateTime.MinValue;
        int gestureFingers;
        bool gestureMoved, dragging;
        float moveX, moveY, scrollX, scrollY;
        System.Windows.Forms.Timer settle;

        void PadDown(uint id, Point pt)
        {
            var now = DateTime.Now;
            if (fingers.Count == 0)
            {
                gestureStart = now;
                gestureFingers = 0;
                gestureMoved = false;
                moveX = moveY = scrollX = scrollY = 0;
                if (!dragging && (now - lastTap).TotalMilliseconds < 260)
                {
                    Inject.Mouse(Inject.LeftDown, 0);
                    dragging = true;
                }
            }
            fingers[id] = new Finger { Last = pt, Time = now };
            gestureFingers = Math.Max(gestureFingers, fingers.Count);
            InvalidatePad();
        }

        void PadMove(uint id, Point pt)
        {
            Finger finger;
            if (!fingers.TryGetValue(id, out finger)) return;
            var now = DateTime.Now;
            float dx = pt.X - finger.Last.X, dy = pt.Y - finger.Last.Y;
            double seconds = Math.Max(0.004, (now - finger.Time).TotalSeconds);
            finger.Last = pt;
            finger.Time = now;
            finger.Travel += (float)Math.Sqrt(dx * dx + dy * dy);
            if (finger.Travel > 0.12f * unit) gestureMoved = true;

            if (fingers.Count == 1)
            {
                double speed = Math.Sqrt(dx * dx + dy * dy) / unit / seconds;
                double gain = 170 + 300 * Math.Max(0, Math.Min(1, (speed - 1.5) / 10));
                moveX += (float)(dx / unit * gain);
                moveY += (float)(dy / unit * gain);
                int mx = (int)moveX, my = (int)moveY;
                if (mx != 0 || my != 0)
                {
                    moveX -= mx;
                    moveY -= my;
                    Native.POINT cursor;
                    if (Native.GetCursorPos(out cursor)) Inject.MoveTo(cursor.X + mx, cursor.Y + my);
                }
            }
            else if (fingers.Count == 2 && gestureMoved)
            {
                scrollY += dy / unit * 160 / 2;
                scrollX -= dx / unit * 160 / 2;
                int wheel = (int)scrollY, hwheel = (int)scrollX;
                if (Math.Abs(wheel) >= 10)
                {
                    scrollY -= wheel;
                    Inject.Mouse(Inject.Wheel, wheel);
                }
                if (Math.Abs(hwheel) >= 10)
                {
                    scrollX -= hwheel;
                    Inject.Mouse(Inject.HWheel, hwheel);
                }
            }
            InvalidatePad();
        }

        void PadUp(uint id)
        {
            if (!fingers.Remove(id)) return;
            InvalidatePad();
            if (fingers.Count > 0) return;
            Settle();
            var now = DateTime.Now;
            if (dragging)
            {
                Inject.Mouse(Inject.LeftUp, 0);
                dragging = false;
                lastTap = DateTime.MinValue;
                return;
            }
            if (gestureMoved || (now - gestureStart).TotalMilliseconds > 280) return;
            if (gestureFingers == 1)
            {
                Inject.Mouse(Inject.LeftDown, 0);
                Inject.Mouse(Inject.LeftUp, 0);
                lastTap = now;
            }
            else if (gestureFingers == 2)
            {
                Inject.Mouse(Inject.RightDown, 0);
                Inject.Mouse(Inject.RightUp, 0);
            }
            else
            {
                Inject.Mouse(Inject.MiddleDown, 0);
                Inject.Mouse(Inject.MiddleUp, 0);
            }
        }

        void Settle()
        {
            if (settle == null)
            {
                settle = new System.Windows.Forms.Timer { Interval = 90 };
                settle.Tick += (s, e) =>
                {
                    settle.Stop();
                    if (fingers.Count == 0) Inject.Mouse(Inject.Move, 0);
                };
            }
            settle.Stop();
            settle.Start();
        }

        void ResetPad()
        {
            if (dragging) Inject.Mouse(Inject.LeftUp, 0);
            dragging = false;
            fingers.Clear();
        }

        void InvalidatePad()
        {
            if (pad.IsEmpty) return;
            var r = pad;
            r.Inflate(4, 4);
            Invalidate(Rectangle.Ceiling(r));
        }

        void DrawFingers(Graphics g)
        {
            if (pad.IsEmpty) return;
            var state = g.Save();
            using (var clip = Theme.Rounded(pad, 0.22f * unit)) g.SetClip(clip);
            foreach (var finger in fingers.Values.ToArray())
            {
                for (int i = 4; i >= 1; i--)
                {
                    float radius = unit * (0.12f + i * 0.09f);
                    using (var b = new SolidBrush(Theme.Fade(Theme.Glow, Theme.Dark ? 34 : 26)))
                        g.FillEllipse(b, finger.Last.X - radius, finger.Last.Y - radius, radius * 2, radius * 2);
                }
                float core = unit * 0.1f;
                using (var b = new SolidBrush(Theme.Fade(Theme.Glow, 200)))
                    g.FillEllipse(b, finger.Last.X - core, finger.Last.Y - core, core * 2, core * 2);
            }
            g.Restore(state);
            using (var path = Theme.Rounded(pad, 0.22f * unit))
            using (var pen = new Pen(Theme.Glow, Math.Max(1f, unit * 0.02f)))
                g.DrawPath(pen, path);
        }
    }
}