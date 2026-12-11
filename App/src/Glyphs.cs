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
    static class Glyphs
    {
        public static void Draw(Graphics g, string name, RectangleF box, Color color, float stroke)
        {
            var state = g.Save();
            g.SmoothingMode = SmoothingMode.AntiAlias;
            g.TranslateTransform(box.X, box.Y);
            g.ScaleTransform(box.Width / 24f, box.Height / 24f);
            using (var p = new Pen(color, stroke) { StartCap = LineCap.Round, EndCap = LineCap.Round, LineJoin = LineJoin.Round })
            using (var b = new SolidBrush(color))
            {
                switch (name)
                {
                    case "tab":
                        g.DrawLine(p, 3, 4.5f, 3, 10.5f);
                        g.DrawLine(p, 3.5f, 7.5f, 19, 7.5f);
                        g.DrawLines(p, new[] { new PointF(7, 4.5f), new PointF(3.5f, 7.5f), new PointF(7, 10.5f) });
                        g.DrawLine(p, 21, 13.5f, 21, 19.5f);
                        g.DrawLine(p, 5, 16.5f, 20.5f, 16.5f);
                        g.DrawLines(p, new[] { new PointF(17, 13.5f), new PointF(20.5f, 16.5f), new PointF(17, 19.5f) });
                        break;
                    case "back":
                        g.DrawLine(p, 3, 12, 21, 12);
                        g.DrawLines(p, new[] { new PointF(7.5f, 7.5f), new PointF(3, 12), new PointF(7.5f, 16.5f) });
                        break;
                    case "enter":
                        g.DrawLines(p, new[] { new PointF(20, 6), new PointF(20, 14.5f), new PointF(3.5f, 14.5f) });
                        g.DrawLines(p, new[] { new PointF(7.5f, 10.5f), new PointF(3.5f, 14.5f), new PointF(7.5f, 18.5f) });
                        break;
                    case "shift":
                        g.DrawLine(p, 12, 4, 12, 20);
                        g.DrawLines(p, new[] { new PointF(6.5f, 9.5f), new PointF(12, 4), new PointF(17.5f, 9.5f) });
                        break;
                    case "win":
                        g.FillRectangle(b, 4, 4, 7.4f, 7.4f);
                        g.FillRectangle(b, 12.6f, 4, 7.4f, 7.4f);
                        g.FillRectangle(b, 4, 12.6f, 7.4f, 7.4f);
                        g.FillRectangle(b, 12.6f, 12.6f, 7.4f, 7.4f);
                        break;
                    case "left":
                        g.DrawLines(p, new[] { new PointF(14.5f, 5.5f), new PointF(8, 12), new PointF(14.5f, 18.5f) });
                        break;
                    case "right":
                        g.DrawLines(p, new[] { new PointF(9.5f, 5.5f), new PointF(16, 12), new PointF(9.5f, 18.5f) });
                        break;
                    case "up":
                        g.DrawLines(p, new[] { new PointF(5.5f, 15), new PointF(12, 8.5f), new PointF(18.5f, 15) });
                        break;
                    case "down":
                        g.DrawLines(p, new[] { new PointF(5.5f, 9), new PointF(12, 15.5f), new PointF(18.5f, 9) });
                        break;
                    case "help":
                        g.DrawArc(p, 8, 4, 8, 8, 180, 225);
                        g.DrawLines(p, new[] { new PointF(14.83f, 10.83f), new PointF(12, 13.2f), new PointF(12, 15) });
                        g.FillEllipse(b, 10.6f, 18, 2.8f, 2.8f);
                        break;
                    case "bright-down":
                        Sun(g, p, 2.6f, 5.2f, 7);
                        break;
                    case "bright-up":
                        Sun(g, p, 3.6f, 6.6f, 9.6f);
                        break;
                    case "display":
                        Theme.StrokeRounded(g, color, new RectangleF(2.5f, 7, 11, 10), 1.2f, stroke);
                        Theme.StrokeRounded(g, color, new RectangleF(16, 5.5f, 5.5f, 13), 1.2f, stroke);
                        break;
                    case "backlight":
                        Theme.StrokeRounded(g, color, new RectangleF(3.5f, 11.5f, 17, 9), 1.6f, stroke);
                        g.DrawLine(p, 7.5f, 17, 16.5f, 17);
                        g.DrawLine(p, 12, 3.5f, 12, 7);
                        g.DrawLine(p, 5.5f, 5.5f, 7.5f, 8.5f);
                        g.DrawLine(p, 18.5f, 5.5f, 16.5f, 8.5f);
                        break;
                    case "mute":
                        Speaker(g, p);
                        g.DrawLine(p, 15.5f, 9.5f, 20.5f, 14.5f);
                        g.DrawLine(p, 20.5f, 9.5f, 15.5f, 14.5f);
                        break;
                    case "vol-down":
                        Speaker(g, p);
                        g.DrawLine(p, 15.5f, 12, 21, 12);
                        break;
                    case "vol-up":
                        Speaker(g, p);
                        g.DrawLine(p, 15.5f, 12, 21, 12);
                        g.DrawLine(p, 18.25f, 9.25f, 18.25f, 14.75f);
                        break;
                    case "sound":
                        Speaker(g, p);
                        g.DrawArc(p, 11, 8, 6, 8, -55, 110);
                        g.DrawArc(p, 10, 4.5f, 11, 15, -55, 110);
                        break;
                    case "prev":
                        g.DrawLine(p, 4.5f, 6.5f, 4.5f, 17.5f);
                        g.FillPolygon(b, new[] { new PointF(12.5f, 6.5f), new PointF(6.5f, 12), new PointF(12.5f, 17.5f) });
                        g.FillPolygon(b, new[] { new PointF(19.5f, 6.5f), new PointF(13.5f, 12), new PointF(19.5f, 17.5f) });
                        break;
                    case "next":
                        g.DrawLine(p, 19.5f, 6.5f, 19.5f, 17.5f);
                        g.FillPolygon(b, new[] { new PointF(11.5f, 6.5f), new PointF(17.5f, 12), new PointF(11.5f, 17.5f) });
                        g.FillPolygon(b, new[] { new PointF(4.5f, 6.5f), new PointF(10.5f, 12), new PointF(4.5f, 17.5f) });
                        break;
                    case "play":
                        g.FillPolygon(b, new[] { new PointF(3.5f, 6.5f), new PointF(11, 12), new PointF(3.5f, 17.5f) });
                        g.DrawLine(p, 15, 6.5f, 15, 17.5f);
                        g.DrawLine(p, 19.5f, 6.5f, 19.5f, 17.5f);
                        break;
                    case "mic":
                        Theme.StrokeRounded(g, color, new RectangleF(9, 3, 6, 11), 3, stroke);
                        g.DrawArc(p, 5.5f, 6, 13, 11, 0, 180);
                        g.DrawLine(p, 12, 17, 12, 20.5f);
                        g.DrawLine(p, 4, 4, 20, 20);
                        break;
                    case "gear":
                        var gear = new PointF[32];
                        for (int i = 0; i < 8; i++)
                        {
                            double a = Math.PI / 4 * i;
                            double[] at = { -0.36, -0.2, 0.2, 0.36 };
                            double[] radius = { 7, 9.6, 9.6, 7 };
                            for (int j = 0; j < 4; j++)
                                gear[i * 4 + j] = new PointF((float)(12 + Math.Cos(a + at[j]) * radius[j]), (float)(12 + Math.Sin(a + at[j]) * radius[j]));
                        }
                        g.DrawPolygon(p, gear);
                        g.DrawEllipse(p, 9, 9, 6, 6);
                        break;
                    case "keyboard":
                        Theme.StrokeRounded(g, color, new RectangleF(2.5f, 6, 19, 12.5f), 2.2f, stroke);
                        for (int row = 0; row < 2; row++)
                            for (int col = 0; col < 5; col++)
                                g.FillEllipse(b, 5.6f + col * 3.2f - 0.9f, 9.3f + row * 2.9f - 0.9f, 1.8f, 1.8f);
                        g.DrawLine(p, 8.5f, 15.6f, 15.5f, 15.6f);
                        break;
                    case "moon":
                        using (var path = new GraphicsPath())
                        {
                            path.AddArc(4, 4, 16, 16, 11.98f, 246f);
                            path.AddArc(9.5f, 0.5f, 14, 14, 208.4f, -146.8f);
                            path.CloseFigure();
                            g.DrawPath(p, path);
                        }
                        break;
                    case "globe":
                        g.DrawEllipse(p, 3.5f, 3.5f, 17, 17);
                        g.DrawEllipse(p, 8, 3.5f, 8, 17);
                        g.DrawLine(p, 3.5f, 12, 20.5f, 12);
                        break;
                    case "pad":
                        Theme.StrokeRounded(g, color, new RectangleF(3, 5, 18, 14), 2.5f, stroke);
                        g.DrawLine(p, 3.5f, 14.5f, 20.5f, 14.5f);
                        g.DrawLine(p, 12, 14.5f, 12, 18.5f);
                        break;
                    case "screen":
                        Theme.StrokeRounded(g, color, new RectangleF(3, 4, 18, 12.5f), 2, stroke);
                        g.DrawLine(p, 12, 16.5f, 12, 20);
                        g.DrawLine(p, 8.5f, 20, 15.5f, 20);
                        break;
                    case "power":
                        g.DrawArc(p, 5, 5.5f, 14, 14, -60, 300);
                        g.DrawLine(p, 12, 3.5f, 12, 11);
                        break;
                }
            }
            g.Restore(state);
        }

        static void Sun(Graphics g, Pen p, float core, float from, float to)
        {
            g.DrawEllipse(p, 12 - core, 12 - core, core * 2, core * 2);
            for (int i = 0; i < 8; i++)
            {
                double a = i * Math.PI / 4;
                g.DrawLine(p, (float)(12 + Math.Cos(a) * from), (float)(12 + Math.Sin(a) * from), (float)(12 + Math.Cos(a) * to), (float)(12 + Math.Sin(a) * to));
            }
        }

        static void Speaker(Graphics g, Pen p)
        {
            g.DrawPolygon(p, new[] { new PointF(3, 9.5f), new PointF(6.5f, 9.5f), new PointF(11.5f, 5.5f), new PointF(11.5f, 18.5f), new PointF(6.5f, 14.5f), new PointF(3, 14.5f) });
        }
    }
}