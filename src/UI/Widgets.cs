using System;
using System.Collections.Generic;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Runtime.InteropServices;
using System.Windows.Forms;
using NetWatchApp.Core;

namespace NetWatchApp.UI
{
    public static class Gfx
    {
        public static GraphicsPath RoundRect(Rectangle r, int radius)
        {
            GraphicsPath p = new GraphicsPath();
            int d = radius * 2;
            if (d > r.Width - 1) d = Math.Max(2, r.Width - 1);
            if (d > r.Height - 1) d = Math.Max(2, r.Height - 1);
            p.AddArc(r.X, r.Y, d, d, 180, 90);
            p.AddArc(r.Right - d - 1, r.Y, d, d, 270, 90);
            p.AddArc(r.Right - d - 1, r.Bottom - d - 1, d, d, 0, 90);
            p.AddArc(r.X, r.Bottom - d - 1, d, d, 90, 90);
            p.CloseFigure();
            return p;
        }

        public static void FillRound(Graphics g, Rectangle r, int radius, Color color)
        {
            using (GraphicsPath p = RoundRect(r, radius))
            using (SolidBrush b = new SolidBrush(color))
                g.FillPath(b, p);
        }

        public static void DrawRound(Graphics g, Rectangle r, int radius, Color color, float width)
        {
            using (GraphicsPath p = RoundRect(r, radius))
            using (Pen pen = new Pen(color, width))
                g.DrawPath(pen, p);
        }
    }

    /// <summary>Карточка с фоном, рамкой и скруглением.</summary>
    public class CardPanel : Panel
    {
        public int CornerRadius = 14;
        public Color FillColor = Theme.Card;
        public Color BorderColor = Theme.Border;
        public string Title = "";
        public Color TitleColor = Theme.Muted;

        public CardPanel()
        {
            DoubleBuffered = true;
            BackColor = Theme.Background;
            SetStyle(ControlStyles.AllPaintingInWmPaint | ControlStyles.OptimizedDoubleBuffer | ControlStyles.UserPaint, true);
            Font = Theme.Regular(9f);
            ForeColor = Theme.Text;
            Padding = new Padding(16, 38, 16, 16);
        }

        protected override void OnPaint(PaintEventArgs e)
        {
            Graphics g = e.Graphics;
            g.SmoothingMode = SmoothingMode.AntiAlias;
            g.Clear(Theme.Background);
            Rectangle r = new Rectangle(0, 0, Width - 1, Height - 1);
            Gfx.FillRound(g, r, CornerRadius, FillColor);
            Gfx.DrawRound(g, r, CornerRadius, BorderColor, 1f);
            if (!string.IsNullOrEmpty(Title))
            {
                using (Font f = Theme.Bold(8.5f))
                using (SolidBrush b = new SolidBrush(TitleColor))
                {
                    g.TextRenderingHint = System.Drawing.Text.TextRenderingHint.ClearTypeGridFit;
                    g.DrawString(Title.ToUpperInvariant(), f, b, new PointF(16, 12));
                }
            }
        }

        protected override void OnResize(EventArgs eventargs)
        {
            base.OnResize(eventargs);
            Invalidate();
        }
    }

    /// <summary>Кнопка в стиле приложения.</summary>
    public class RedButton : Control
    {
        private bool hover;
        private bool down;
        public int CornerRadius = 10;
        public bool Flat { get; set; }   // серо-красная (вторичная) кнопка

        public RedButton()
        {
            SetStyle(ControlStyles.AllPaintingInWmPaint | ControlStyles.OptimizedDoubleBuffer |
                     ControlStyles.UserPaint | ControlStyles.ResizeRedraw, true);
            Cursor = Cursors.Hand;
            Font = Theme.Bold(9f);
            ForeColor = Color.White;
            Height = 34;
        }

        protected override void OnMouseEnter(EventArgs e) { hover = true; Invalidate(); base.OnMouseEnter(e); }
        protected override void OnMouseLeave(EventArgs e) { hover = false; down = false; Invalidate(); base.OnMouseLeave(e); }
        protected override void OnMouseDown(MouseEventArgs e) { down = true; Invalidate(); base.OnMouseDown(e); }
        protected override void OnMouseUp(MouseEventArgs e) { down = false; Invalidate(); base.OnMouseUp(e); }
        protected override void OnEnabledChanged(EventArgs e) { Invalidate(); base.OnEnabledChanged(e); }

        protected override void OnPaint(PaintEventArgs e)
        {
            Graphics g = e.Graphics;
            g.SmoothingMode = SmoothingMode.AntiAlias;
            g.Clear(Parent != null ? Parent.BackColor : Theme.Background);

            Color fill;
            if (!Enabled) fill = Theme.Panel;
            else if (Flat) fill = down ? Theme.AccentDown : (hover ? Color.FromArgb(0x3A, 0x1F, 0x24) : Theme.Panel);
            else fill = down ? Theme.AccentDown : (hover ? Theme.AccentHover : Theme.Accent);

            Rectangle r = new Rectangle(0, 0, Width - 1, Height - 1);
            Gfx.FillRound(g, r, CornerRadius, fill);
            if (Flat) Gfx.DrawRound(g, r, CornerRadius, hover ? Theme.AccentHover : Theme.Border, 1f);

            Color text = !Enabled ? Theme.Muted : (Flat ? Theme.Text : Color.White);
            TextRenderer.DrawText(g, Text, Font, r, text,
                TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter | TextFormatFlags.EndEllipsis);
        }
    }

    /// <summary>Переключатель с плавным состоянием.</summary>
    public class ToggleSwitch : Control
    {
        private bool isChecked;
        public event EventHandler CheckedChanged;
        public bool ShowText = true;

        public bool Checked
        {
            get { return isChecked; }
            set
            {
                if (isChecked == value) return;
                isChecked = value;
                Invalidate();
                EventHandler h = CheckedChanged;
                if (h != null) h(this, EventArgs.Empty);
            }
        }

        public ToggleSwitch()
        {
            SetStyle(ControlStyles.AllPaintingInWmPaint | ControlStyles.OptimizedDoubleBuffer |
                     ControlStyles.UserPaint | ControlStyles.ResizeRedraw, true);
            Cursor = Cursors.Hand;
            Font = Theme.Regular(9f);
            Height = 26;
            Width = 180;
            ForeColor = Theme.Text;
        }

        protected override void OnClick(EventArgs e)
        {
            Checked = !Checked;
            base.OnClick(e);
        }

        protected override void OnPaint(PaintEventArgs e)
        {
            Graphics g = e.Graphics;
            g.SmoothingMode = SmoothingMode.AntiAlias;
            g.Clear(Parent != null ? Parent.BackColor : Theme.Background);

            int w = 44, h = 22;
            Rectangle track = new Rectangle(0, (Height - h) / 2, w, h);
            Color trackColor = isChecked ? Theme.Accent : Theme.Panel;
            Gfx.FillRound(g, track, h / 2, trackColor);
            Gfx.DrawRound(g, track, h / 2, isChecked ? Theme.Accent : Theme.Border, 1f);

            int knob = h - 6;
            int kx = isChecked ? track.Right - knob - 3 : track.X + 3;
            using (SolidBrush b = new SolidBrush(isChecked ? Color.White : Theme.Muted))
                g.FillEllipse(b, kx, track.Y + 3, knob, knob);

            if (ShowText)
            {
                Rectangle textRect = new Rectangle(w + 10, 0, Math.Max(10, Width - w - 10), Height);
                TextRenderer.DrawText(g, Text, Font, textRect, ForColor(),
                    TextFormatFlags.VerticalCenter | TextFormatFlags.EndEllipsis);
            }
        }

        private Color ForColor() { return Enabled ? Theme.Text : Theme.Muted; }
    }

    /// <summary>Кнопка боковой навигации.</summary>
    public class NavButton : Control
    {
        private bool hover;
        private bool selected;

        public bool Selected
        {
            get { return selected; }
            set { if (selected != value) { selected = value; Invalidate(); } }
        }

        public NavButton()
        {
            SetStyle(ControlStyles.AllPaintingInWmPaint | ControlStyles.OptimizedDoubleBuffer |
                     ControlStyles.UserPaint | ControlStyles.ResizeRedraw, true);
            Cursor = Cursors.Hand;
            Font = Theme.Regular(10f);
            Height = 44;
            ForeColor = Theme.Muted;
        }

        protected override void OnMouseEnter(EventArgs e) { hover = true; Invalidate(); base.OnMouseEnter(e); }
        protected override void OnMouseLeave(EventArgs e) { hover = false; Invalidate(); base.OnMouseLeave(e); }

        protected override void OnPaint(PaintEventArgs e)
        {
            Graphics g = e.Graphics;
            g.SmoothingMode = SmoothingMode.AntiAlias;
            g.Clear(Theme.Background);

            if (selected)
            {
                Rectangle r = new Rectangle(8, 4, Width - 16, Height - 8);
                Gfx.FillRound(g, r, 9, Color.FromArgb(0x2A, 0x14, 0x18));
                using (SolidBrush b = new SolidBrush(Theme.Accent))
                    g.FillRectangle(b, 0, 10, 3, Height - 20);
            }
            else if (hover)
            {
                Rectangle r = new Rectangle(8, 4, Width - 16, Height - 8);
                Gfx.FillRound(g, r, 9, Theme.Card);
            }

            Color color = selected ? Theme.Text : (hover ? Theme.Text : Theme.Muted);
            Rectangle textRect = new Rectangle(22, 0, Width - 30, Height);
            TextRenderer.DrawText(g, Text, Font, textRect, color,
                TextFormatFlags.VerticalCenter | TextFormatFlags.EndEllipsis);
        }
    }

    /// <summary>Цветной индикатор состояния.</summary>
    public class StatusPill : Control
    {
        private ConnectivityState state = ConnectivityState.Offline;
        private string label = "OFFLINE";

        public StatusPill()
        {
            SetStyle(ControlStyles.AllPaintingInWmPaint | ControlStyles.OptimizedDoubleBuffer |
                     ControlStyles.UserPaint | ControlStyles.ResizeRedraw, true);
            Font = Theme.Bold(9f);
            Height = 30;
            Width = 130;
        }

        public void Set(ConnectivityState s, string text)
        {
            state = s; label = text; Invalidate();
        }

        protected override void OnPaint(PaintEventArgs e)
        {
            Graphics g = e.Graphics;
            g.SmoothingMode = SmoothingMode.AntiAlias;
            g.Clear(Parent != null ? Parent.BackColor : Theme.Background);

            Color c = Theme.ForState((int)state);
            Rectangle r = new Rectangle(0, 0, Width - 1, Height - 1);
            Gfx.FillRound(g, r, 8, Color.FromArgb(30, c));
            Gfx.DrawRound(g, r, 8, Color.FromArgb(120, c), 1f);
            using (SolidBrush b = new SolidBrush(c))
                g.FillEllipse(b, 12, Height / 2 - 5, 10, 10);
            Rectangle textRect = new Rectangle(30, 0, Width - 38, Height);
            TextRenderer.DrawText(g, label, Font, textRect, c,
                TextFormatFlags.VerticalCenter | TextFormatFlags.EndEllipsis);
        }
    }

    /// <summary>Двухцветная мини-полоса-легенда.</summary>
    public class LegendDot : Control
    {
        public Color DotColor = Theme.Accent;
        public LegendDot()
        {
            SetStyle(ControlStyles.AllPaintingInWmPaint | ControlStyles.OptimizedDoubleBuffer | ControlStyles.UserPaint, true);
            Font = Theme.Regular(8.5f);
            Height = 18;
        }
        protected override void OnPaint(PaintEventArgs e)
        {
            Graphics g = e.Graphics;
            g.SmoothingMode = SmoothingMode.AntiAlias;
            g.Clear(Parent != null ? Parent.BackColor : Theme.Background);
            using (SolidBrush b = new SolidBrush(DotColor))
                g.FillEllipse(b, 0, Height / 2 - 4, 8, 8);
            TextRenderer.DrawText(g, Text, Font, new Rectangle(14, 0, Width - 14, Height), Theme.Muted,
                TextFormatFlags.VerticalCenter | TextFormatFlags.EndEllipsis);
        }
    }

    /// <summary>Иконки трея (кэш, без утечек GDI).</summary>
    public static class IconFactory
    {
        private static readonly Dictionary<Color, Icon> cache = new Dictionary<Color, Icon>();
        private static readonly object sync = new object();

        [DllImport("user32.dll", SetLastError = true)]
        private static extern bool DestroyIcon(IntPtr handle);

        public static Icon Get(Color c)
        {
            lock (sync)
            {
                Icon icon;
                if (cache.TryGetValue(c, out icon)) return icon;
                icon = Create(c);
                cache[c] = icon;
                return icon;
            }
        }

        private static Icon Create(Color c)
        {
            using (Bitmap bmp = new Bitmap(16, 16))
            using (Graphics g = Graphics.FromImage(bmp))
            {
                g.SmoothingMode = SmoothingMode.AntiAlias;
                g.Clear(Color.Transparent);
                using (SolidBrush b = new SolidBrush(c)) g.FillEllipse(b, 1, 1, 13, 13);
                using (Pen p = new Pen(Color.FromArgb(230, 255, 255, 255), 1.4f)) g.DrawEllipse(p, 1.6f, 1.6f, 12f, 12f);
                IntPtr h = bmp.GetHicon();
                try
                {
                    using (Icon tmp = Icon.FromHandle(h)) return (Icon)tmp.Clone();
                }
                finally { DestroyIcon(h); }
            }
        }

        public static void DisposeAll()
        {
            lock (sync)
            {
                foreach (Icon i in cache.Values) { try { i.Dispose(); } catch { } }
                cache.Clear();
            }
        }
    }
}
