using System;
using System.Drawing;
using System.Windows.Forms;
using NetWatchApp.Core;
using NetWatchApp.UI;

namespace NetWatchApp
{
    /// <summary>Главное окно: навигация, страницы, трей, связь сервисов.</summary>
    public class MainForm : Form
    {
        private readonly SettingsManager settings;
        private readonly LogManager log;

        private readonly StatisticsManager stats;
        private readonly NetworkMonitor monitor;
        private readonly ReconnectManager reconnect;
        private TrayManager tray;
        private readonly AppServices app;

        private Panel navPanel;
        private Panel headerPanel;
        private Panel contentPanel;
        private Label lblPageTitle;
        private StatusPill pill;
        private NavButton[] navButtons;
        private Panel[] pages;
        private OverviewPage overview;
        private MonitorPage monitorPage;
        private LogPage logPage;
        private SettingsPage settingsPage;
        private AboutPage aboutPage;

        private Timer uiTimer;
        private int tick;
        private ConnectivityState lastState = ConnectivityState.Online;
        private bool firstState = true;
        private bool exiting;

        private static readonly string[] PageTitles =
        {
            "Обзор", "Мониторинг", "Журнал событий", "Настройки", "О программе"
        };

        public MainForm(SettingsManager settings, LogManager log)
        {
            this.settings = settings;
            this.log = log;
            stats = new StatisticsManager();

            app = new AppServices();
            app.Settings = settings;
            app.Log = log;
            app.Stats = stats;
            app.MainForm = this;

            monitor = new NetworkMonitor(delegate { return settings.Current; }, log, stats);
            reconnect = new ReconnectManager(delegate { return settings.Current; }, log, stats);
            app.Monitor = monitor;
            app.Reconnect = reconnect;

            tray = new TrayManager();
            app.Tray = tray;
            tray.SetAutoReconnect(settings.Current.AutoReconnect);

            BuildUi();
            WireEvents();

            log.Info("NetWatch " + NetInfo.Version + " запущен");
            monitor.Start();

            uiTimer = new Timer();
            uiTimer.Interval = 1000;
            uiTimer.Tick += delegate { OnUiTick(); };
            uiTimer.Start();

            UpdatePage(0);
        }

        // ---------------- интерфейс ----------------
        private void BuildUi()
        {
            Text = "NetWatch - сторож Wi-Fi";
            try { Icon = Icon.ExtractAssociatedIcon(Application.ExecutablePath); } catch { }
            BackColor = Theme.Background;
            ForeColor = Theme.Text;
            Font = Theme.Regular(9f);
            ClientSize = new Size(1120, 720);
            MinimumSize = new Size(920, 620);
            StartPosition = FormStartPosition.CenterScreen;
            DoubleBuffered = true;

            // ---- навигация ----
            navPanel = new Panel();
            navPanel.Dock = DockStyle.Left;
            navPanel.Width = 220;
            navPanel.BackColor = Theme.Background;
            navPanel.Paint += delegate(object s, PaintEventArgs e)
            {
                using (Pen p = new Pen(Theme.Border)) e.Graphics.DrawLine(p, navPanel.Width - 1, 0, navPanel.Width - 1, navPanel.Height);
            };

            Label logo = new Label();
            logo.Text = "NetWatch";
            logo.Font = Theme.Bold(18f);
            logo.ForeColor = Theme.Accent;
            logo.AutoSize = true;
            logo.Location = new Point(22, 22);
            navPanel.Controls.Add(logo);

            Label sub = new Label();
            sub.Text = "сторож Wi-Fi";
            sub.Font = Theme.Regular(8.5f);
            sub.ForeColor = Theme.Muted;
            sub.AutoSize = true;
            sub.Location = new Point(24, 54);
            navPanel.Controls.Add(sub);

            navButtons = new NavButton[PageTitles.Length];
            for (int i = 0; i < PageTitles.Length; i++)
            {
                NavButton b = new NavButton();
                b.Text = PageTitles[i];
                b.SetBounds(0, 96 + i * 46, 220, 44);
                int index = i;
                b.Click += delegate { UpdatePage(index); };
                navPanel.Controls.Add(b);
                navButtons[i] = b;
            }

            Label ver = new Label();
            ver.Text = "версия " + NetInfo.Version + " · Christopher";
            ver.Font = Theme.Regular(8f);
            ver.ForeColor = Theme.Muted;
            ver.AutoSize = true;
            ver.Location = new Point(24, navPanel.Height - 40);
            ver.Anchor = AnchorStyles.Left | AnchorStyles.Bottom;
            navPanel.Controls.Add(ver);

            // ---- шапка ----
            headerPanel = new Panel();
            headerPanel.Dock = DockStyle.Top;
            headerPanel.Height = 68;
            headerPanel.BackColor = Theme.Background;

            lblPageTitle = new Label();
            lblPageTitle.Text = "Обзор";
            lblPageTitle.Font = Theme.Bold(16f);
            lblPageTitle.ForeColor = Theme.Text;
            lblPageTitle.AutoSize = true;
            lblPageTitle.Location = new Point(24, 20);
            headerPanel.Controls.Add(lblPageTitle);

            pill = new StatusPill();
            pill.Set(ConnectivityState.Offline, "OFFLINE");
            pill.Width = 150;
            pill.Height = 32;
            pill.Anchor = AnchorStyles.Top | AnchorStyles.Right;
            headerPanel.Controls.Add(pill);
            headerPanel.Resize += delegate
            {
                pill.Location = new Point(headerPanel.Width - pill.Width - 24, 18);
            };

            // ---- контент ----
            contentPanel = new Panel();
            contentPanel.Dock = DockStyle.Fill;
            contentPanel.BackColor = Theme.Background;

            overview = new OverviewPage(app);
            monitorPage = new MonitorPage(app);
            logPage = new LogPage(app);
            settingsPage = new SettingsPage(app);
            aboutPage = new AboutPage(app);

            pages = new Panel[] { overview, monitorPage, logPage, settingsPage, aboutPage };
            foreach (Panel p in pages)
            {
                p.Dock = DockStyle.Fill;
                p.Visible = false;
                contentPanel.Controls.Add(p);
            }

            Controls.Add(contentPanel);
            Controls.Add(headerPanel);
            Controls.Add(navPanel);
        }

        private void UpdatePage(int index)
        {
            if (index < 0 || index >= pages.Length) return;
            for (int i = 0; i < pages.Length; i++)
            {
                pages[i].Visible = i == index;
                navButtons[i].Selected = i == index;
            }
            lblPageTitle.Text = PageTitles[index];
            if (index == 1) monitorPage.RefreshData();
            if (index == 2) logPage.RefreshView();
            if (index == 3) settingsPage.RefreshLists();

            ScrollableControl sc = pages[index] as ScrollableControl;
            if (sc != null) sc.AutoScrollPosition = new Point(0, 0);
        }

        // ---------------- события ----------------
        private void WireEvents()
        {
            monitor.CheckCompleted += delegate(CheckResult r) { SafeInvoke(delegate { OnCheckCompleted(r); }); };
            monitor.StateChanged += delegate(ConnectivityState s) { SafeInvoke(delegate { OnStateChanged(s); }); };
            reconnect.StageChanged += delegate(string stage) { SafeInvoke(delegate { overview.SetStage(stage); }); };
            reconnect.Completed += delegate(string result, string detail, int ms) { SafeInvoke(delegate { OnReconnectCompleted(result, detail, ms); }); };

            tray.OpenRequested += delegate { SafeInvoke(RestoreWindow); };
            tray.ReconnectRequested += delegate
            {
                string err;
                if (!reconnect.TryStart(true, "запрос из трея", out err)) { }
            };
            tray.AutoReconnectChanged += delegate(bool value)
            {
                settings.Current.AutoReconnect = value;
                settings.Save();
                SafeInvoke(delegate { overview.Apply(monitor.LastResult, monitor.State, reconnect); });
            };
            tray.ExitRequested += delegate { exiting = true; SafeInvoke(delegate { Close(); }); };

            settingsPage.SettingsSaved += delegate
            {
                tray.SetAutoReconnect(settings.Current.AutoReconnect);
                log.SetVerbosity(settings.Current.LogLevel);
                log.Info("настройки изменены пользователем");
            };

            FormClosing += OnFormClosing;
        }

        private void SafeInvoke(MethodInvoker action)
        {
            try
            {
                if (IsDisposed) return;
                if (InvokeRequired) BeginInvoke(action);
                else action();
            }
            catch { }
        }

        private void OnCheckCompleted(CheckResult r)
        {
            overview.Apply(r, monitor.State, reconnect);

            if (!r.GatewayOk && r.FailStreak >= settings.Current.FailThreshold &&
                settings.Current.AutoReconnect && !reconnect.IsBusy &&
                monitor.State != ConnectivityState.Reconnecting)
            {
                string err;
                if (!reconnect.TryStart(false, "роутер не отвечает (" + r.FailStreak + " провалов подряд)", out err))
                    log.Network("автоматическое восстановление не запущено: " + err);
            }
        }

        private void OnStateChanged(ConnectivityState state)
        {
            string text = StateText(state);
            pill.Set(state, text);
            tray.SetState(state, text);
            overview.Apply(monitor.LastResult, state, reconnect);

            if (settings.Current.Notifications && !firstState)
            {
                if (state == ConnectivityState.Offline && lastState != ConnectivityState.Offline)
                    tray.ShowBalloon("NetWatch", "Нет связи с роутером", ToolTipIcon.Warning);
                else if (state == ConnectivityState.Limited && lastState == ConnectivityState.Online)
                    tray.ShowBalloon("NetWatch", "Роутер доступен, интернета нет", ToolTipIcon.Warning);
                else if (state == ConnectivityState.Online && lastState != ConnectivityState.Online)
                    tray.ShowBalloon("NetWatch", "Соединение восстановлено", ToolTipIcon.Info);
            }

            lastState = state;
            firstState = false;
        }

        private void OnReconnectCompleted(string result, string detail, int durationMs)
        {
            overview.Apply(monitor.LastResult, monitor.State, reconnect);
            if (settings.Current.Notifications)
            {
                if (result == "Успешно") tray.ShowBalloon("NetWatch", "Wi-Fi восстановлен за " + (durationMs / 1000.0).ToString("0.0") + " с", ToolTipIcon.Info);
                else if (result == "Частично") tray.ShowBalloon("NetWatch", "Wi-Fi восстановлен, интернета пока нет", ToolTipIcon.Warning);
                else if (result == "Неудачно") tray.ShowBalloon("NetWatch", "Не удалось восстановить Wi-Fi", ToolTipIcon.Error);
            }
        }

        private void OnUiTick()
        {
            tick++;
            if (overview.Visible)
                overview.Apply(monitor.LastResult, monitor.State, reconnect);
            if (monitorPage.Visible && tick % 3 == 0)
                monitorPage.RefreshData();
            if (tick % 60 == 0)
                log.Network("uptime " + stats.Uptime.ToString(@"hh\:mm\:ss"));
        }

        private static string StateText(ConnectivityState s)
        {
            switch (s)
            {
                case ConnectivityState.Online: return "ONLINE";
                case ConnectivityState.Limited: return "LIMITED";
                case ConnectivityState.Reconnecting: return "RECONNECTING";
                default: return "OFFLINE";
            }
        }

        // ---------------- окно ----------------
        private void RestoreWindow()
        {
            ShowInTaskbar = true;
            if (WindowState == FormWindowState.Minimized) WindowState = FormWindowState.Normal;
            Show();
            Activate();
            BringToFront();
        }

        private void OnFormClosing(object sender, FormClosingEventArgs e)
        {
            if (!exiting && e.CloseReason == CloseReason.UserClosing)
            {
                e.Cancel = true;
                Hide();
                ShowInTaskbar = false;
                if (settings.Current.Notifications)
                    tray.ShowBalloon("NetWatch", "Свёрнут в трей и продолжает следить", ToolTipIcon.Info);
                return;
            }

            exiting = true;
            try { settings.Save(); } catch { }
            try { uiTimer.Stop(); uiTimer.Dispose(); } catch { }
            try { monitor.Dispose(); } catch { }
            try { tray.Dispose(); } catch { }
            IconFactory.DisposeAll();
            log.Info("NetWatch завершён");
        }
    }
}
