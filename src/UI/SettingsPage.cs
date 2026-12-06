using System;
using System.Collections.Generic;
using System.Drawing;
using System.Windows.Forms;
using NetWatchApp.Core;

namespace NetWatchApp.UI
{
    /// <summary>Настройки приложения.</summary>
    public class SettingsPage : Panel
    {
        private readonly AppServices app;

        private TextBox txtInterval, txtGateway, txtGatewayPort, txtInetHosts, txtInetPort;
        private TextBox txtFailThreshold, txtCooldown, txtMaxAttempts;
        private ComboBox cbAdapter, cbProfile, cbLogLevel;
        private ToggleSwitch tgAuto, tgStartup, tgNotifications;
        private Label lblErrors;
        private RedButton btnSave, btnReset, btnTest, btnDetect;

        public event Action SettingsSaved;

        public SettingsPage(AppServices app)
        {
            this.app = app;
            BackColor = Theme.Background;
            AutoScroll = true;
            BuildUi();
            LoadFromSettings();
        }

        private void BuildUi()
        {
            TableLayoutPanel t = new TableLayoutPanel();
            t.BackColor = Theme.Background;
            t.Dock = DockStyle.Top;
            t.AutoSize = true;
            t.AutoSizeMode = AutoSizeMode.GrowAndShrink;
            t.ColumnCount = 2;
            t.Padding = new Padding(24, 18, 24, 24);
            t.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, 300));
            t.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, 360));

            AddHeader(t, "Соединение");
            txtInterval = AddRow(t, "Интервал проверок, мс", "2000");
            txtGateway = AddRow(t, "Адрес роутера", "192.168.0.1");
            txtGatewayPort = AddRow(t, "Порт роутера", "80");
            txtInetHosts = AddRow(t, "Внешние адреса (через запятую)", "1.1.1.1,8.8.8.8,9.9.9.9");
            txtInetPort = AddRow(t, "Порт внешней проверки", "443");
            txtFailThreshold = AddRow(t, "Ошибок подряд до тревоги", "4");

            AddHeader(t, "Мягкое восстановление");
            txtCooldown = AddRow(t, "Пауза между автопопытками, с", "180");
            txtMaxAttempts = AddRow(t, "Лимит автопопыток (0 = без лимита)", "3");

            AddHeader(t, "Wi-Fi");
            Panel adapterRow = new Panel();
            adapterRow.Height = 30;
            cbAdapter = new ComboBox();
            cbAdapter.DropDownStyle = ComboBoxStyle.DropDown;
            cbAdapter.FlatStyle = FlatStyle.Flat;
            cbAdapter.BackColor = Theme.Panel;
            cbAdapter.ForeColor = Theme.Text;
            cbAdapter.SetBounds(0, 2, 260, 25);
            adapterRow.Controls.Add(cbAdapter);
            AddControlRow(t, "Wi-Fi адаптер", adapterRow);

            Panel profileRow = new Panel();
            profileRow.Height = 30;
            cbProfile = new ComboBox();
            cbProfile.DropDownStyle = ComboBoxStyle.DropDown;
            cbProfile.FlatStyle = FlatStyle.Flat;
            cbProfile.BackColor = Theme.Panel;
            cbProfile.ForeColor = Theme.Text;
            cbProfile.SetBounds(0, 2, 260, 25);
            profileRow.Controls.Add(cbProfile);
            AddControlRow(t, "Wi-Fi профиль", profileRow);

            FlowLayoutPanel detectRow = new FlowLayoutPanel();
            detectRow.AutoSize = true;
            btnDetect = new RedButton();
            btnDetect.Text = "Определить автоматически";
            btnDetect.Flat = true;
            btnDetect.Width = 210;
            btnDetect.Height = 30;
            btnDetect.Click += delegate { Detect(); };
            detectRow.Controls.Add(btnDetect);
            AddControlRow(t, "", detectRow);

            AddHeader(t, "Поведение");
            tgAuto = AddToggle(t, "Автоматическое восстановление", false);
            tgStartup = AddToggle(t, "Запуск вместе с Windows", false);
            tgNotifications = AddToggle(t, "Уведомления Windows", true);

            AddHeader(t, "Журнал");
            Panel logRow = new Panel();
            logRow.Height = 30;
            cbLogLevel = new ComboBox();
            cbLogLevel.DropDownStyle = ComboBoxStyle.DropDownList;
            cbLogLevel.FlatStyle = FlatStyle.Flat;
            cbLogLevel.BackColor = Theme.Panel;
            cbLogLevel.ForeColor = Theme.Text;
            cbLogLevel.Items.AddRange(new object[] { "Minimal", "Normal", "Verbose" });
            cbLogLevel.SetBounds(0, 2, 160, 25);
            logRow.Controls.Add(cbLogLevel);
            AddControlRow(t, "Подробность журналирования", logRow);

            lblErrors = new Label();
            lblErrors.AutoSize = true;
            lblErrors.ForeColor = Theme.Red;
            lblErrors.Font = Theme.Regular(9f);
            lblErrors.Margin = new Padding(0, 12, 0, 6);
            t.Controls.Add(lblErrors);
            t.SetColumnSpan(lblErrors, 2);

            FlowLayoutPanel buttons = new FlowLayoutPanel();
            buttons.AutoSize = true;
            buttons.FlowDirection = FlowDirection.LeftToRight;
            buttons.WrapContents = false;

            btnSave = new RedButton();
            btnSave.Text = "Сохранить";
            btnSave.Width = 140;
            btnSave.Height = 34;
            btnSave.Margin = new Padding(0, 0, 10, 0);
            btnSave.Click += delegate { Save(); };

            btnReset = new RedButton();
            btnReset.Text = "Сбросить настройки";
            btnReset.Flat = true;
            btnReset.Width = 180;
            btnReset.Height = 34;
            btnReset.Margin = new Padding(0, 0, 10, 0);
            btnReset.Click += delegate { ResetDefaults(); };

            btnTest = new RedButton();
            btnTest.Text = "Проверить соединение";
            btnTest.Flat = true;
            btnTest.Width = 190;
            btnTest.Height = 34;
            btnTest.Click += delegate { TestConnection(); };

            buttons.Controls.Add(btnSave);
            buttons.Controls.Add(btnReset);
            buttons.Controls.Add(btnTest);
            t.Controls.Add(buttons);
            t.SetColumnSpan(buttons, 2);

            Controls.Add(t);
        }

        private void AddHeader(TableLayoutPanel t, string text)
        {
            Label l = new Label();
            l.Text = text.ToUpperInvariant();
            l.Font = Theme.Bold(9f);
            l.ForeColor = Theme.Accent;
            l.AutoSize = true;
            l.Margin = new Padding(0, 18, 0, 8);
            t.Controls.Add(l);
            t.SetColumnSpan(l, 2);
        }

        private TextBox AddRow(TableLayoutPanel t, string caption, string value)
        {
            TextBox box = new TextBox();
            box.Text = value;
            box.BackColor = Theme.Panel;
            box.ForeColor = Theme.Text;
            box.BorderStyle = BorderStyle.FixedSingle;
            box.Width = 300;
            box.Height = 26;
            box.Margin = new Padding(0, 4, 0, 4);
            AddControlRow(t, caption, box);
            return box;
        }

        private void AddControlRow(TableLayoutPanel t, string caption, Control control)
        {
            Label l = new Label();
            l.Text = caption;
            l.AutoSize = true;
            l.ForeColor = Theme.Muted;
            l.Font = Theme.Regular(9f);
            l.Margin = new Padding(0, 8, 12, 0);
            control.Margin = new Padding(0, 4, 0, 4);
            t.Controls.Add(l);
            t.Controls.Add(control);
        }

        private ToggleSwitch AddToggle(TableLayoutPanel t, string caption, bool value)
        {
            ToggleSwitch tg = new ToggleSwitch();
            tg.Text = caption;
            tg.Width = 360;
            tg.Checked = value;
            tg.Margin = new Padding(0, 2, 0, 2);
            t.Controls.Add(tg);
            t.SetColumnSpan(tg, 2);
            return tg;
        }

        // ---------- данные ----------
        private void LoadFromSettings()
        {
            AppSettings s = app.Settings.Current;
            txtInterval.Text = s.CheckIntervalMs.ToString();
            txtGateway.Text = s.GatewayHost;
            txtGatewayPort.Text = s.GatewayPort.ToString();
            txtInetHosts.Text = s.InetHosts;
            txtInetPort.Text = s.InetPort.ToString();
            txtFailThreshold.Text = s.FailThreshold.ToString();
            txtCooldown.Text = s.ReconnectCooldownSec.ToString();
            txtMaxAttempts.Text = s.MaxReconnectAttempts.ToString();
            tgAuto.Checked = s.AutoReconnect;
            tgNotifications.Checked = s.Notifications;
            tgStartup.Checked = StartupManager.IsEnabled() || s.RunAtStartup;

            cbLogLevel.SelectedItem = s.LogLevel;
            if (cbLogLevel.SelectedIndex < 0) cbLogLevel.SelectedIndex = 1;

            RefreshLists();
            if (cbAdapter.Items.Count > 0)
                cbAdapter.Text = !string.IsNullOrEmpty(s.AdapterName) ? s.AdapterName : cbAdapter.Items[0].ToString();
            if (cbProfile.Items.Count > 0)
                cbProfile.Text = !string.IsNullOrEmpty(s.ProfileName) ? s.ProfileName : cbProfile.Items[0].ToString();
        }

        public void RefreshLists()
        {
            string adapter = cbAdapter.Text;
            string profile = cbProfile.Text;
            cbAdapter.Items.Clear();
            foreach (string a in NetInfo.GetWlanAdapters()) cbAdapter.Items.Add(a);
            cbProfile.Items.Clear();
            foreach (string p in NetInfo.GetWlanProfiles()) cbProfile.Items.Add(p);
            if (!string.IsNullOrEmpty(adapter)) cbAdapter.Text = adapter;
            if (!string.IsNullOrEmpty(profile)) cbProfile.Text = profile;
        }

        private void Detect()
        {
            string gw = NetInfo.DetectGateway();
            if (!string.IsNullOrEmpty(gw)) txtGateway.Text = gw;
            WifiState wifi = NetInfo.GetWifiState();
            if (!string.IsNullOrEmpty(wifi.AdapterName)) cbAdapter.Text = wifi.AdapterName;
            if (!string.IsNullOrEmpty(wifi.Profile)) cbProfile.Text = wifi.Profile;
            RefreshLists();
            if (!string.IsNullOrEmpty(wifi.Profile)) cbProfile.Text = wifi.Profile;
        }

        private void ResetDefaults()
        {
            AppSettings d = new AppSettings();
            d.GatewayHost = NetInfo.DetectGateway() ?? d.GatewayHost;
            app.Settings.SetCurrent(d);
            app.Settings.Save();
            LoadFromSettings();
            lblErrors.Text = "";
            ApplyToRuntime();
        }

        private void Save()
        {
            AppSettings s = app.Settings.Current;
            List<string> errors = new List<string>();

            int interval, gport, iport, threshold, cooldown, attempts;
            if (!int.TryParse(txtInterval.Text.Trim(), out interval)) errors.Add("Интервал: число");
            if (!int.TryParse(txtGatewayPort.Text.Trim(), out gport)) errors.Add("Порт роутера: число");
            if (!int.TryParse(txtInetPort.Text.Trim(), out iport)) errors.Add("Порт внешней проверки: число");
            if (!int.TryParse(txtFailThreshold.Text.Trim(), out threshold)) errors.Add("Порог ошибок: число");
            if (!int.TryParse(txtCooldown.Text.Trim(), out cooldown)) errors.Add("Пауза: число");
            if (!int.TryParse(txtMaxAttempts.Text.Trim(), out attempts)) errors.Add("Лимит попыток: число");

            if (errors.Count == 0)
            {
                AppSettings candidate = new AppSettings();
                candidate.CheckIntervalMs = interval;
                candidate.GatewayHost = txtGateway.Text.Trim();
                candidate.GatewayPort = gport;
                candidate.InetHosts = txtInetHosts.Text.Trim();
                candidate.InetPort = iport;
                candidate.FailThreshold = threshold;
                candidate.ReconnectCooldownSec = cooldown;
                candidate.MaxReconnectAttempts = attempts;
                candidate.AutoReconnect = tgAuto.Checked;
                candidate.RunAtStartup = tgStartup.Checked;
                candidate.Notifications = tgNotifications.Checked;
                candidate.AdapterName = cbAdapter.Text.Trim();
                candidate.ProfileName = cbProfile.Text.Trim();
                candidate.LogLevel = cbLogLevel.SelectedItem != null ? cbLogLevel.SelectedItem.ToString() : "Normal";

                errors.AddRange(SettingsManager.Validate(candidate));
                if (errors.Count == 0)
                {
                    app.Settings.SetCurrent(candidate);
                    app.Settings.Save();
                    lblErrors.Text = "";
                    ApplyToRuntime();
                    if (SettingsSaved != null) SettingsSaved();
                    MessageBox.Show(this, "Настройки сохранены.", "NetWatch", MessageBoxButtons.OK, MessageBoxIcon.Information);
                    return;
                }
            }

            lblErrors.Text = "Проверьте: " + string.Join("; ", errors.ToArray());
        }

        private void ApplyToRuntime()
        {
            AppSettings s = app.Settings.Current;
            app.Log.SetVerbosity(s.LogLevel);
            StartupManager.Set(s.RunAtStartup);
            if (app.Tray != null) app.Tray.SetAutoReconnect(s.AutoReconnect);
        }

        private void TestConnection()
        {
            btnTest.Enabled = false;
            lblErrors.Text = "Проверка…";
            try
            {
                AppSettings s = app.Settings.Current;
                int gwMs, inMs;
                bool gw = NetInfo.TryTcp(txtGateway.Text.Trim(), ParseInt(txtGatewayPort.Text, s.GatewayPort), 1500, out gwMs);
                string host = txtInetHosts.Text.Split(new char[] { ',', ';', ' ' }, StringSplitOptions.RemoveEmptyEntries)[0];
                bool inet = NetInfo.TryTcp(host, ParseInt(txtInetPort.Text, s.InetPort), 2500, out inMs);
                lblErrors.ForeColor = gw && inet ? Theme.Green : Theme.Yellow;
                lblErrors.Text = "Роутер: " + (gw ? "OK, " + gwMs + " мс" : "нет ответа") +
                                 " · Интернет: " + (inet ? "OK, " + inMs + " мс" : "нет ответа");
            }
            catch (Exception ex) { lblErrors.Text = "Ошибка проверки: " + ex.Message; }
            finally { btnTest.Enabled = true; }
        }

        private static int ParseInt(string text, int def)
        {
            int v;
            return int.TryParse(text.Trim(), out v) ? v : def;
        }
    }
}

