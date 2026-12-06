using System;
using System.Collections.Generic;
using System.Drawing;
using System.Windows.Forms;
using NetWatchApp.Core;

namespace NetWatchApp.UI
{
    /// <summary>Мониторинг: график задержек, агрегаты и сведения о сети.</summary>
    public class MonitorPage : Panel
    {
        private readonly AppServices app;
        private LatencyChart chart;
        private Label lblAvgGw, lblMinGw, lblMaxGw;
        private Label lblAvgInet, lblMinInet, lblMaxInet;
        private Label lblFailures, lblAvailability;
        private Label lblAdapter, lblSsid, lblProfile, lblLocalIp, lblGateway, lblDns;
        private TimeSpan period = TimeSpan.FromMinutes(15);
        private Label lblPeriodCaption;
        private readonly List<RedButton> periodButtons = new List<RedButton>();
        private int selectedPeriod = 0;

        public MonitorPage(AppServices app)
        {
            this.app = app;
            BackColor = Theme.Background;
            BuildUi();
        }

        private void BuildUi()
        {
            TableLayoutPanel root = new TableLayoutPanel();
            root.Dock = DockStyle.Fill;
            root.BackColor = Theme.Background;
            root.ColumnCount = 1;
            root.RowCount = 4;
            root.Padding = new Padding(18, 14, 18, 18);
            root.RowStyles.Add(new RowStyle(SizeType.Absolute, 44));
            root.RowStyles.Add(new RowStyle(SizeType.Percent, 100f));
            root.RowStyles.Add(new RowStyle(SizeType.Absolute, 150));
            root.RowStyles.Add(new RowStyle(SizeType.Absolute, 150));

            // периоды
            FlowLayoutPanel periods = new FlowLayoutPanel();
            periods.Dock = DockStyle.Fill;
            periods.FlowDirection = FlowDirection.LeftToRight;
            periods.WrapContents = false;
            periods.Margin = new Padding(0, 0, 0, 8);

            AddPeriodButton(periods, "15 минут", TimeSpan.FromMinutes(15));
            AddPeriodButton(periods, "1 час", TimeSpan.FromHours(1));
            AddPeriodButton(periods, "6 часов", TimeSpan.FromHours(6));
            AddPeriodButton(periods, "24 часа", TimeSpan.FromHours(24));

            lblPeriodCaption = new Label();
            lblPeriodCaption.AutoSize = true;
            lblPeriodCaption.ForeColor = Theme.Muted;
            lblPeriodCaption.Font = Theme.Regular(8.5f);
            lblPeriodCaption.Margin = new Padding(14, 10, 0, 0);
            lblPeriodCaption.Text = "Задержка роутера и интернета";
            periods.Controls.Add(lblPeriodCaption);

            LegendDot gwLegend = new LegendDot();
            gwLegend.Text = "роутер";
            gwLegend.DotColor = Theme.ChartGw;
            gwLegend.Width = 84;
            gwLegend.Margin = new Padding(16, 8, 0, 0);
            periods.Controls.Add(gwLegend);

            LegendDot inetLegend = new LegendDot();
            inetLegend.Text = "интернет";
            inetLegend.DotColor = Theme.ChartInet;
            inetLegend.Width = 96;
            inetLegend.Margin = new Padding(6, 8, 0, 0);
            periods.Controls.Add(inetLegend);
            root.Controls.Add(periods, 0, 0);

            // график
            CardPanel chartCard = new CardPanel();
            chartCard.Dock = DockStyle.Fill;
            chartCard.Margin = new Padding(0, 0, 0, 12);
            chartCard.Title = "График";
            chart = new LatencyChart();
            chart.Dock = DockStyle.Fill;
            chartCard.Controls.Add(chart);
            root.Controls.Add(chartCard, 0, 1);

            // статистика периода
            CardPanel statsCard = new CardPanel();
            statsCard.Dock = DockStyle.Fill;
            statsCard.Margin = new Padding(0, 0, 0, 12);
            statsCard.Title = "Статистика периода";

            TableLayoutPanel grid = new TableLayoutPanel();
            grid.Dock = DockStyle.Fill;
            grid.BackColor = Theme.Card;
            grid.ColumnCount = 4;
            grid.RowCount = 2;
            grid.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 25f));
            grid.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 25f));
            grid.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 25f));
            grid.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 25f));
            grid.RowStyles.Add(new RowStyle(SizeType.Percent, 50f));
            grid.RowStyles.Add(new RowStyle(SizeType.Percent, 50f));

            lblAvgGw = AddValue(grid, 0, 0, "Средняя задержка роутера");
            lblMinGw = AddValue(grid, 1, 0, "Минимальная");
            lblMaxGw = AddValue(grid, 2, 0, "Максимальная");
            lblFailures = AddValue(grid, 3, 0, "Сбоев за период");
            lblAvgInet = AddValue(grid, 0, 1, "Средняя задержка интернета");
            lblMinInet = AddValue(grid, 1, 1, "Минимальная");
            lblMaxInet = AddValue(grid, 2, 1, "Максимальная");
            lblAvailability = AddValue(grid, 3, 1, "Доступность");
            statsCard.Controls.Add(grid);
            root.Controls.Add(statsCard, 0, 2);

            // сведения о сети
            CardPanel info = new CardPanel();
            info.Dock = DockStyle.Fill;
            info.Margin = new Padding(0);
            info.Title = "Сведения о сети";

            TableLayoutPanel infoGrid = new TableLayoutPanel();
            infoGrid.Dock = DockStyle.Fill;
            infoGrid.BackColor = Theme.Card;
            infoGrid.ColumnCount = 3;
            infoGrid.RowCount = 2;
            for (int i = 0; i < 3; i++) infoGrid.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 33.3f));
            infoGrid.RowStyles.Add(new RowStyle(SizeType.Percent, 50f));
            infoGrid.RowStyles.Add(new RowStyle(SizeType.Percent, 50f));
            lblAdapter = AddValue(infoGrid, 0, 0, "Wi-Fi адаптер");
            lblSsid = AddValue(infoGrid, 1, 0, "Текущий SSID");
            lblProfile = AddValue(infoGrid, 2, 0, "Профиль");
            lblLocalIp = AddValue(infoGrid, 0, 1, "Локальный IP");
            lblGateway = AddValue(infoGrid, 1, 1, "Шлюз");
            lblDns = AddValue(infoGrid, 2, 1, "DNS");
            info.Controls.Add(infoGrid);
            root.Controls.Add(info, 0, 3);

            Controls.Add(root);
            UpdatePeriodButtons();
            RefreshData();
        }

        private void AddPeriodButton(FlowLayoutPanel parent, string text, TimeSpan span)
        {
            RedButton b = new RedButton();
            b.Text = text;
            b.Flat = true;
            b.Width = 92;
            b.Height = 30;
            b.Margin = new Padding(0, 0, 8, 0);
            TimeSpan captured = span;
            b.Click += delegate { period = captured; selectedPeriod = periodButtons.IndexOf(b); lblPeriodCaption.Text = "Период: " + text; UpdatePeriodButtons(); RefreshData(); };
            parent.Controls.Add(b);
            periodButtons.Add(b);
        }

        private void UpdatePeriodButtons()
        {
            for (int i = 0; i < periodButtons.Count; i++) periodButtons[i].Flat = (i != selectedPeriod);
        }

        private Label AddValue(TableLayoutPanel grid, int col, int row, string caption)
        {
            Panel cell = new Panel();
            cell.BackColor = Theme.Card;
            cell.Dock = DockStyle.Fill;
            cell.Margin = new Padding(0);

            Label value = new Label();
            value.Text = "-";
            value.Font = Theme.Bold(10f);
            value.ForeColor = Theme.Text;
            value.AutoSize = false;
            value.Dock = DockStyle.Top;
            value.Height = 20;
            value.TextAlign = ContentAlignment.MiddleLeft;

            Label cap = new Label();
            cap.Text = caption;
            cap.Font = Theme.Regular(7.5f);
            cap.ForeColor = Theme.Muted;
            cap.AutoSize = false;
            cap.Dock = DockStyle.Top;
            cap.Height = 16;

            cell.Controls.Add(cap);
            cell.Controls.Add(value);
            grid.Controls.Add(cell, col, row);
            return value;
        }

        public void RefreshData()
        {
            if (IsDisposed) return;
            StatisticsManager st = app.Stats;
            List<LatencySample> data = st.GetHistory(period);
            chart.PeriodText = period.TotalHours >= 1 ? (period.TotalHours + " ч") : (period.TotalMinutes + " мин");
            chart.SetData(data);

            StatisticsManager.PeriodStats ps = st.Compute(period);
            lblAvgGw.Text = ps.AvgGateway >= 0 ? ps.AvgGateway + " мс" : "-";
            lblMinGw.Text = ps.MinGateway >= 0 ? ps.MinGateway + " мс" : "-";
            lblMaxGw.Text = ps.MaxGateway >= 0 ? ps.MaxGateway + " мс" : "-";
            lblAvgInet.Text = ps.AvgInet >= 0 ? ps.AvgInet + " мс" : "-";
            lblMinInet.Text = ps.MinInet >= 0 ? ps.MinInet + " мс" : "-";
            lblMaxInet.Text = ps.MaxInet >= 0 ? ps.MaxInet + " мс" : "-";
            lblFailures.Text = ps.Failures.ToString();
            lblAvailability.Text = ps.Count > 0 ? ps.AvailabilityPercent.ToString("0.0") + " %" : "-";

            RefreshNetworkInfo();
        }

        public void RefreshNetworkInfo()
        {
            if (IsDisposed) return;
            try
            {
                WifiState wifi = NetInfo.GetWifiState();
                string adapter = !string.IsNullOrEmpty(app.Settings.Current.AdapterName) ? app.Settings.Current.AdapterName : wifi.AdapterName;
                lblAdapter.Text = string.IsNullOrEmpty(adapter) ? "не найден" : adapter;
                lblSsid.Text = string.IsNullOrEmpty(wifi.Ssid) ? "-" : wifi.Ssid;
                string profile = !string.IsNullOrEmpty(app.Settings.Current.ProfileName) ? app.Settings.Current.ProfileName : wifi.Profile;
                lblProfile.Text = string.IsNullOrEmpty(profile) ? "-" : profile;
                lblLocalIp.Text = NetInfo.GetLocalIp(adapter) ?? "-";
                string gw = NetInfo.DetectGateway();
                lblGateway.Text = string.IsNullOrEmpty(gw) ? app.Settings.Current.GatewayHost : gw;
                lblDns.Text = NetInfo.GetDns(adapter) ?? "-";
            }
            catch { }
        }
    }
}
