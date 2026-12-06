using System;
using System.Drawing;
using System.Windows.Forms;
using NetWatchApp.Core;

namespace NetWatchApp.UI
{
    /// <summary>Обзор: состояние, роутер, интернет, статистика, мягкое восстановление.</summary>
    public class OverviewPage : Panel
    {
        private readonly AppServices app;

        private Label lblState;
        private Label lblDetail;
        private Label lblRouterStatus, lblRouterIp, lblRouterMs, lblRouterTime;
        private Label lblInetStatus, lblInetHost, lblInetMs, lblInetTime;
        private Label lblUptime, lblChecks, lblOk, lblFail, lblAttempts, lblReconnects;
        private Label lblMode, lblAutoState, lblLastReconnect, lblAttemptsInfo, lblDuration, lblStage;
        private ToggleSwitch toggleAuto;
        private RedButton btnReconnect;
        private TableLayoutPanel root;
        private bool updatingToggle;

        public OverviewPage(AppServices app)
        {
            this.app = app;
            BackColor = Theme.Background;
            AutoScroll = true;
            BuildUi();
        }

        private Label Line(string text, Color color, Font font)
        {
            Label l = new Label();
            l.Text = text;
            l.ForeColor = color;
            l.Font = font;
            l.AutoSize = true;
            l.BackColor = Theme.Card;
            l.Margin = new Padding(0, 2, 0, 2);
            return l;
        }

        private void BuildUi()
        {
            root = new TableLayoutPanel();
            root.BackColor = Theme.Background;
            root.Dock = DockStyle.Top;
            root.AutoSize = true;
            root.AutoSizeMode = AutoSizeMode.GrowAndShrink;
            root.ColumnCount = 2;
            root.RowCount = 4;
            root.Padding = new Padding(18, 18, 26, 18);
            root.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 50f));
            root.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 50f));
            root.RowStyles.Add(new RowStyle(SizeType.Absolute, 132));
            root.RowStyles.Add(new RowStyle(SizeType.Absolute, 130));
            root.RowStyles.Add(new RowStyle(SizeType.Absolute, 162));
            root.RowStyles.Add(new RowStyle(SizeType.Absolute, 212));

            // ---------- состояние ----------
            CardPanel status = new CardPanel();
            status.Dock = DockStyle.Fill;
            status.Margin = new Padding(0, 0, 0, 14);
            status.Title = "Общее состояние";

            lblState = Line("-", Theme.Muted, Theme.Bold(26f));
            lblState.Margin = new Padding(0, 4, 0, 0);
            lblDetail = Line("ожидание проверки", Theme.Muted, Theme.Regular(9.5f));

            btnReconnect = new RedButton();
            btnReconnect.Text = "Переподключить Wi-Fi";
            btnReconnect.Width = 210;
            btnReconnect.Height = 38;
            btnReconnect.Anchor = AnchorStyles.Top | AnchorStyles.Right;
            btnReconnect.Click += delegate { ManualReconnect(); };

            Panel right = new Panel();
            right.BackColor = Theme.Card;
            right.Width = 220;
            right.Dock = DockStyle.Right;
            btnReconnect.Location = new Point(0, 30);
            right.Controls.Add(btnReconnect);

            status.Resize += delegate
            {
                int rw = Math.Max(170, Math.Min(250, status.Width / 3));
                right.Width = rw;
                btnReconnect.Width = Math.Max(120, rw - 12);
                btnReconnect.Left = 0;
            };
            right.Resize += delegate
            {
                btnReconnect.Left = 0;
                btnReconnect.Top = Math.Max(0, (right.Height - btnReconnect.Height) / 2);
            };

            status.Controls.Add(lblState);
            status.Controls.Add(lblDetail);
            status.Controls.Add(right);
            lblState.Dock = DockStyle.Top;
            lblDetail.Dock = DockStyle.Top;
            status.Controls.SetChildIndex(lblDetail, 0);
            status.Controls.SetChildIndex(lblState, 0);

            root.Controls.Add(status, 0, 0);
            root.SetColumnSpan(status, 2);

            // ---------- роутер ----------
            CardPanel router = new CardPanel();
            router.Dock = DockStyle.Fill;
            router.Margin = new Padding(0, 0, 7, 14);
            router.Title = "Роутер";
            lblRouterStatus = Line("-", Theme.Muted, Theme.Bold(14f));
            lblRouterIp = Line("IP: -", Theme.Muted, Theme.Regular(9f));
            lblRouterMs = Line("Задержка: -", Theme.Text, Theme.Regular(9f));
            lblRouterTime = Line("Последняя проверка: -", Theme.Muted, Theme.Regular(9f));
            router.Controls.Add(lblRouterTime);
            router.Controls.Add(lblRouterMs);
            router.Controls.Add(lblRouterIp);
            router.Controls.Add(lblRouterStatus);
            foreach (Control c in router.Controls) c.Dock = DockStyle.Top;

            // ---------- интернет ----------
            CardPanel inet = new CardPanel();
            inet.Dock = DockStyle.Fill;
            inet.Margin = new Padding(7, 0, 0, 14);
            inet.Title = "Интернет";
            lblInetStatus = Line("-", Theme.Muted, Theme.Bold(14f));
            lblInetHost = Line("Адрес: -", Theme.Muted, Theme.Regular(9f));
            lblInetMs = Line("Задержка: -", Theme.Text, Theme.Regular(9f));
            lblInetTime = Line("Последняя проверка: -", Theme.Muted, Theme.Regular(9f));
            inet.Controls.Add(lblInetTime);
            inet.Controls.Add(lblInetMs);
            inet.Controls.Add(lblInetHost);
            inet.Controls.Add(lblInetStatus);
            foreach (Control c in inet.Controls) c.Dock = DockStyle.Top;

            root.Controls.Add(router, 0, 1);
            root.Controls.Add(inet, 1, 1);

            // ---------- статистика ----------
            CardPanel stats = new CardPanel();
            stats.Dock = DockStyle.Fill;
            stats.Margin = new Padding(0, 0, 0, 14);
            stats.Title = "Статистика";

            TableLayoutPanel grid = new TableLayoutPanel();
            grid.Dock = DockStyle.Fill;
            grid.ColumnCount = 3;
            grid.RowCount = 2;
            for (int i = 0; i < 3; i++) grid.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 33.3f));
            grid.RowStyles.Add(new RowStyle(SizeType.Percent, 50f));
            grid.RowStyles.Add(new RowStyle(SizeType.Percent, 50f));

            lblUptime = AddStat(grid, 0, 0, "Время работы");
            lblChecks = AddStat(grid, 1, 0, "Проверок всего");
            lblOk = AddStat(grid, 2, 0, "Успешных");
            lblFail = AddStat(grid, 0, 1, "Неудачных");
            lblAttempts = AddStat(grid, 1, 1, "Попыток переподключения");
            lblReconnects = AddStat(grid, 2, 1, "Успешных восстановлений");
            stats.Controls.Add(grid);

            root.Controls.Add(stats, 0, 2);
            root.SetColumnSpan(stats, 2);

            // ---------- мягкое восстановление ----------
            CardPanel soft = new CardPanel();
            soft.Dock = DockStyle.Fill;
            soft.Margin = new Padding(0);
            soft.Title = "Мягкое восстановление Wi-Fi";

            lblMode = Line("Режим: наблюдение", Theme.Text, Theme.Regular(9.5f));
            lblAutoState = Line("Автоматическое восстановление: выключено", Theme.Muted, Theme.Regular(9f));
            lblLastReconnect = Line("Последнее переподключение: -", Theme.Muted, Theme.Regular(9f));
            lblAttemptsInfo = Line("Успешно: 0 · Частично: 0 · Неудачно: 0", Theme.Muted, Theme.Regular(9f));
            lblDuration = Line("Длительность: -", Theme.Muted, Theme.Regular(9f));
            lblStage = Line("Этап: ожидание", Theme.Text, Theme.Regular(9f));

            toggleAuto = new ToggleSwitch();
            toggleAuto.Text = "Автоматически";
            toggleAuto.Width = 190;
            toggleAuto.Checked = app.Settings.Current.AutoReconnect;
            toggleAuto.CheckedChanged += delegate
            {
                if (updatingToggle) return;
                AppSettings s = app.Settings.Current;
                s.AutoReconnect = toggleAuto.Checked;
                app.Settings.Save();
                UpdateMode();
            };

            FlowLayoutPanel info = new FlowLayoutPanel();
            info.BackColor = Theme.Card;
            info.Dock = DockStyle.Fill;
            info.FlowDirection = FlowDirection.TopDown;
            info.WrapContents = false;
            info.AutoScroll = false;
            info.Controls.Add(lblMode);
            info.Controls.Add(lblAutoState);
            info.Controls.Add(lblLastReconnect);
            info.Controls.Add(lblAttemptsInfo);
            info.Controls.Add(lblDuration);
            info.Controls.Add(lblStage);
            info.Controls.Add(toggleAuto);

            soft.Controls.Add(info);
            root.Controls.Add(soft, 0, 3);
            root.SetColumnSpan(soft, 2);

            Controls.Add(root);
        }

        private Label AddStat(TableLayoutPanel grid, int col, int row, string caption)
        {
            Panel cell = new Panel();
            cell.Dock = DockStyle.Fill;
            cell.Margin = new Padding(0);

            Label value = new Label();
            value.Text = "-";
            value.Font = Theme.Bold(18f);
            value.ForeColor = Theme.Text;
            value.AutoSize = false;
            value.Dock = DockStyle.Top;
            value.Height = 34;
            value.TextAlign = ContentAlignment.MiddleLeft;

            Label cap = new Label();
            cap.Text = caption;
            cap.Font = Theme.Regular(8.5f);
            cap.ForeColor = Theme.Muted;
            cap.AutoSize = false;
            cap.Dock = DockStyle.Top;
            cap.Height = 20;
            cap.TextAlign = ContentAlignment.TopLeft;

            cell.Controls.Add(cap);
            cell.Controls.Add(value);
            grid.Controls.Add(cell, col, row);
            return value;
        }

        // ---------------- обновление ----------------
        public void Apply(CheckResult r, ConnectivityState state, ReconnectManager reconnect)
        {
            if (IsDisposed) return;
            string text; Color color; string detail;
            switch (state)
            {
                case ConnectivityState.Online: text = "ONLINE"; color = Theme.Green; detail = "Роутер и интернет доступны"; break;
                case ConnectivityState.Limited: text = "LIMITED"; color = Theme.Yellow; detail = "Роутер доступен, интернет отсутствует"; break;
                case ConnectivityState.Reconnecting: text = "RECONNECTING"; color = Theme.Orange; detail = "Выполняется мягкое восстановление Wi-Fi"; break;
                default: text = "OFFLINE"; color = Theme.Red; detail = "Роутер недоступен"; break;
            }
            lblState.Text = text;
            lblState.ForeColor = color;
            lblDetail.Text = detail;

            if (r != null)
            {
                lblRouterStatus.Text = r.GatewayOk ? "Доступен" : "Нет ответа";
                lblRouterStatus.ForeColor = r.GatewayOk ? Theme.Green : Theme.Red;
                lblRouterIp.Text = "IP: " + app.Settings.Current.GatewayHost;
                lblRouterMs.Text = r.GatewayOk ? "Задержка: " + r.GatewayMs + " мс" : "Задержка: -";
                lblRouterTime.Text = "Последняя проверка: " + r.Time.ToString("HH:mm:ss");

                lblInetStatus.Text = r.InetOk ? "Доступен" : "Нет ответа";
                lblInetStatus.ForeColor = r.InetOk ? Theme.Green : Theme.Red;
                lblInetHost.Text = "Адрес: " + (string.IsNullOrEmpty(r.InetHost) ? "-" : r.InetHost + ":" + app.Settings.Current.InetPort);
                lblInetMs.Text = r.InetOk ? "Задержка: " + r.InetMs + " мс" : "Задержка: -";
                lblInetTime.Text = "Последняя проверка: " + r.Time.ToString("HH:mm:ss");
            }

            StatisticsManager st = app.Stats;
            lblUptime.Text = FormatUptime(st.Uptime);
            lblChecks.Text = st.TotalChecks.ToString();
            lblOk.Text = st.OkChecks.ToString();
            lblFail.Text = st.FailChecks.ToString();
            lblAttempts.Text = st.ReconnectAttempts.ToString();
            lblReconnects.Text = st.ReconnectSuccess.ToString();

            lblAttemptsInfo.Text = "Успешно: " + st.ReconnectSuccess + " · Частично: " + st.ReconnectPartial + " · Неудачно: " + st.ReconnectFailed;
            if (reconnect.LastAttempt != DateTime.MinValue)
                lblLastReconnect.Text = "Последнее переподключение: " + reconnect.LastAttempt.ToString("HH:mm:ss") + " · " + (string.IsNullOrEmpty(reconnect.LastResult) ? "-" : reconnect.LastResult);
            if (reconnect.LastDurationMs > 0)
                lblDuration.Text = "Длительность: " + (reconnect.LastDurationMs / 1000.0).ToString("0.0") + " с";

            UpdateMode();
        }

        public void SetStage(string stage)
        {
            lblStage.Text = "Этап: " + stage;
        }

        private void UpdateMode()
        {
            bool auto = app.Settings.Current.AutoReconnect;
            lblMode.Text = auto ? "Режим: автоматический мягкий" : "Режим: наблюдение (ручное восстановление)";
            lblAutoState.Text = auto ? "Автоматическое восстановление: включено" : "Автоматическое восстановление: выключено";
            updatingToggle = true;
            toggleAuto.Checked = auto;
            updatingToggle = false;
        }

        private static string FormatUptime(TimeSpan t)
        {
            return string.Format("{0:00}:{1:00}:{2:00}", (int)t.TotalHours, t.Minutes, t.Seconds);
        }

        private void ManualReconnect()
        {
            string err;
            if (!app.Reconnect.TryStart(true, "запрос пользователя", out err))
            {
                MessageBox.Show(this, err, "NetWatch", MessageBoxButtons.OK, MessageBoxIcon.Information);
            }
        }
    }
}
