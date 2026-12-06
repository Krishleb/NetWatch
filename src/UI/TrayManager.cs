using System;
using System.Drawing;
using System.Windows.Forms;
using NetWatchApp.Core;

namespace NetWatchApp.UI
{
    /// <summary>Значок в трее, меню и уведомления.</summary>
    public class TrayManager : IDisposable
    {
        private readonly NotifyIcon icon;
        private readonly ToolStripMenuItem autoItem;
        private readonly ToolStripMenuItem statusItem;
        private bool disposed;

        public event Action OpenRequested;
        public event Action ReconnectRequested;
        public event Action<bool> AutoReconnectChanged;
        public event Action ExitRequested;

        private bool autoChecked;

        public TrayManager()
        {
            icon = new NotifyIcon();
            icon.Icon = IconFactory.Get(Theme.Muted);
            icon.Text = "NetWatch";
            icon.Visible = true;

            ContextMenuStrip menu = new ContextMenuStrip();
            statusItem = new ToolStripMenuItem("Состояние: -");
            statusItem.Enabled = false;
            menu.Items.Add(statusItem);
            menu.Items.Add(new ToolStripSeparator());
            menu.Items.Add("Открыть окно", null, delegate { Raise(OpenRequested); });
            menu.Items.Add("Переподключить Wi-Fi", null, delegate { Raise(ReconnectRequested); });
            autoItem = new ToolStripMenuItem("Автоматическое восстановление");
            autoItem.CheckOnClick = false;
            autoItem.Click += delegate
            {
                autoChecked = !autoChecked;
                autoItem.Checked = autoChecked;
                Action<bool> h = AutoReconnectChanged;
                if (h != null) h(autoChecked);
            };
            menu.Items.Add(autoItem);
            menu.Items.Add(new ToolStripSeparator());
            menu.Items.Add("Выход", null, delegate { Raise(ExitRequested); });
            icon.ContextMenuStrip = menu;

            icon.DoubleClick += delegate { Raise(OpenRequested); };
            icon.MouseClick += delegate(object s, MouseEventArgs e)
            {
                if (e.Button == MouseButtons.Left) Raise(OpenRequested);
            };
        }

        private static void Raise(Action a) { if (a != null) { try { a(); } catch { } } }

        public void SetAutoReconnect(bool value)
        {
            autoChecked = value;
            autoItem.Checked = value;
        }

        public void SetState(ConnectivityState state, string text)
        {
            Color c;
            switch (state)
            {
                case ConnectivityState.Online: c = Theme.Green; break;
                case ConnectivityState.Limited: c = Theme.Yellow; break;
                case ConnectivityState.Reconnecting: c = Theme.Orange; break;
                default: c = Theme.Red; break;
            }
            try
            {
                icon.Icon = IconFactory.Get(c);
                string tip = "NetWatch: " + text;
                if (tip.Length > 63) tip = tip.Substring(0, 63);
                icon.Text = tip;
            }
            catch { }
            statusItem.Text = "Состояние: " + text;
        }

        public void ShowBalloon(string title, string text, ToolTipIcon kind)
        {
            try
            {
                icon.BalloonTipTitle = title;
                icon.BalloonTipText = text;
                icon.BalloonTipIcon = kind;
                icon.ShowBalloonTip(4000);
            }
            catch { }
        }

        public void Dispose()
        {
            if (disposed) return;
            disposed = true;
            try { icon.Visible = false; icon.Dispose(); } catch { }
        }
    }
}
