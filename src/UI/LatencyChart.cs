using System;
using System.Collections.Generic;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Windows.Forms;
using NetWatchApp.Core;

namespace NetWatchApp.UI
{
    /// <summary>График задержек и доступности на GDI+.</summary>
    public class LatencyChart : Control
    {
        private List<LatencySample> samples = new List<LatencySample>();
        public string PeriodText = "15 минут";

        public LatencyChart()
        {
            SetStyle(ControlStyles.AllPaintingInWmPaint | ControlStyles.OptimizedDoubleBuffer |
                     ControlStyles.UserPaint | ControlStyles.ResizeRedraw, true);
            Font = Theme.Regular(8f);
            BackColor = Theme.Card;
        }

        public void SetData(List<LatencySample> data)
        {
            samples = data ?? new List<LatencySample>();
            Invalidate();
        }

        protected override void OnPaint(PaintEventArgs e)
        {
            Graphics g = e.Graphics;
            g.SmoothingMode = SmoothingMode.AntiAlias;
            g.Clear(BackColor);

            Rectangle full = new Rectangle(0, 0, Width - 1, Height - 1);
            int left = 46, right = 14, top = 14, bottom = 34;
            Rectangle plot = new Rectangle(left, top, Math.Max(10, Width - left - right), Math.Max(10, Height - top - bottom));

            using (SolidBrush gridBrush = new SolidBrush(Theme.Border))
            using (Pen gridPen = new Pen(Color.FromArgb(60, Theme.Border), 1f))
            {
                for (int i = 0; i <= 3; i++)
                {
                    int y = plot.Y + plot.Height * i / 3;
                    g.DrawLine(gridPen, plot.X, y, plot.Right, y);
                }
            }

            if (samples.Count < 2)
            {
                TextRenderer.DrawText(g, "Нет данных за период " + PeriodText, Font,
                    plot, Theme.Muted, TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter);
                return;
            }

            int maxMs = 50;
            foreach (LatencySample s in samples)
            {
                if (s.GatewayMs > maxMs) maxMs = s.GatewayMs;
                if (s.InetMs > maxMs) maxMs = s.InetMs;
            }
            maxMs = (int)(Math.Ceiling(maxMs / 50.0) * 50);

            using (SolidBrush textBrush = new SolidBrush(Theme.Muted))
            {
                g.DrawString("0 мс", Font, textBrush, 4, plot.Bottom - 8);
                g.DrawString(maxMs + " мс", Font, textBrush, 4, plot.Y - 4);
            }

            DrawSeries(g, plot, maxMs, true);
            DrawSeries(g, plot, maxMs, false);
            DrawAvailability(g, plot);

            using (SolidBrush textBrush = new SolidBrush(Theme.Muted))
            {
                string start = samples[0].Time.ToString("HH:mm");
                string end = samples[samples.Count - 1].Time.ToString("HH:mm");
                g.DrawString(start, Font, textBrush, plot.X, plot.Bottom + 8);
                SizeF sz = g.MeasureString(end, Font);
                g.DrawString(end, Font, textBrush, plot.Right - sz.Width, plot.Bottom + 8);
                string mid = "период: " + PeriodText + " · точек: " + samples.Count;
                SizeF mz = g.MeasureString(mid, Font);
                g.DrawString(mid, Font, textBrush, plot.X + (plot.Width - mz.Width) / 2, plot.Bottom + 8);
            }
        }

        private void DrawSeries(Graphics g, Rectangle plot, int maxMs, bool gateway)
        {
            Color color = gateway ? Theme.ChartGw : Theme.ChartInet;
            using (Pen pen = new Pen(color, 1.6f))
            {
                pen.LineJoin = LineJoin.Round;
                PointF prev = PointF.Empty;
                bool hasPrev = false;
                for (int i = 0; i < samples.Count; i++)
                {
                    LatencySample s = samples[i];
                    int ms = gateway ? s.GatewayMs : s.InetMs;
                    bool ok = gateway ? s.GatewayOk : s.InetOk;
                    if (!ok || ms < 0) { hasPrev = false; continue; }
                    float x = plot.X + plot.Width * (float)i / Math.Max(1, samples.Count - 1);
                    float y = plot.Bottom - plot.Height * Math.Min(1f, (float)ms / maxMs);
                    PointF pt = new PointF(x, y);
                    if (hasPrev) g.DrawLine(pen, prev, pt);
                    prev = pt;
                    hasPrev = true;
                }
            }
        }

        private void DrawAvailability(Graphics g, Rectangle plot)
        {
            int y = plot.Bottom + 1;
            int h = 4;
            int n = Math.Min(samples.Count, plot.Width);
            if (n <= 0) return;
            for (int i = 0; i < n; i++)
            {
                int idx = (int)((long)i * samples.Count / n);
                LatencySample s = samples[idx];
                Color c = s.GatewayOk ? (s.InetOk ? Theme.Green : Theme.Yellow) : Theme.Red;
                using (SolidBrush b = new SolidBrush(c))
                {
                    float x = plot.X + plot.Width * (float)i / n;
                    float w = plot.Width * (float)1 / n + 1;
                    g.FillRectangle(b, x, y, w, h);
                }
            }
        }
    }
}
