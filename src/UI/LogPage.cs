using System;
using System.Collections.Generic;
using System.Drawing;
using System.IO;
using System.Windows.Forms;
using NetWatchApp.Core;

namespace NetWatchApp.UI
{
    /// <summary>Журнал событий с фильтрами, поиском и экспортом.</summary>
    public class LogPage : Panel
    {
        private readonly AppServices app;
        private ListView list;
        private ComboBox filter;
        private TextBox search;
        private Label lblCount;
        private readonly List<LogEntry> entries = new List<LogEntry>();

        public LogPage(AppServices app)
        {
            this.app = app;
            BackColor = Theme.Background;
            BuildUi();
            LoadRecent();
        }

        private void BuildUi()
        {
            Panel top = new Panel();
            top.Dock = DockStyle.Top;
            top.Height = 48;
            top.BackColor = Theme.Background;

            filter = new ComboBox();
            filter.DropDownStyle = ComboBoxStyle.DropDownList;
            filter.FlatStyle = FlatStyle.Flat;
            filter.BackColor = Theme.Panel;
            filter.ForeColor = Theme.Text;
            filter.Items.AddRange(new object[] { "Все категории", "INFO", "WARNING", "ERROR", "RECONNECT", "NETWORK" });
            filter.SelectedIndex = 0;
            filter.SetBounds(16, 10, 150, 24);
            filter.SelectedIndexChanged += delegate { Rebuild(); };

            search = new TextBox();
            search.SetBounds(176, 10, 240, 24);
            search.BackColor = Theme.Panel;
            search.ForeColor = Theme.Text;
            search.BorderStyle = BorderStyle.FixedSingle;
            search.TextChanged += delegate { Rebuild(); };

            RedButton btnOpen = new RedButton();
            btnOpen.Text = "Открыть файл";
            btnOpen.Flat = true;
            btnOpen.SetBounds(430, 8, 120, 28);
            btnOpen.Click += delegate { app.Log.OpenLogFile(); };

            RedButton btnExport = new RedButton();
            btnExport.Text = "Экспорт";
            btnExport.Flat = true;
            btnExport.SetBounds(560, 8, 100, 28);
            btnExport.Click += delegate { ExportLog(); };

            RedButton btnClear = new RedButton();
            btnClear.Text = "Очистить";
            btnClear.Flat = true;
            btnClear.SetBounds(670, 8, 100, 28);
            btnClear.Click += delegate { entries.Clear(); list.Items.Clear(); app.Log.ClearDisplay(); UpdateCount(); };

            lblCount = new Label();
            lblCount.AutoSize = true;
            lblCount.ForeColor = Theme.Muted;
            lblCount.Font = Theme.Regular(8.5f);
            lblCount.SetBounds(790, 14, 300, 20);

            top.Controls.Add(filter);
            top.Controls.Add(search);
            top.Controls.Add(btnOpen);
            top.Controls.Add(btnExport);
            top.Controls.Add(btnClear);
            top.Controls.Add(lblCount);

            list = new ListView();
            list.Dock = DockStyle.Fill;
            list.View = View.Details;
            list.FullRowSelect = true;
            list.HeaderStyle = ColumnHeaderStyle.None;
            list.BackColor = Theme.Card;
            list.ForeColor = Theme.Text;
            list.BorderStyle = BorderStyle.None;
            list.Font = Theme.Mono(9f);
            list.Columns.Add("Время", 150);
            list.Columns.Add("Тип", 100);
            list.Columns.Add("Описание", 800);
            list.Resize += delegate { if (list.Columns.Count == 3) list.Columns[2].Width = Math.Max(200, list.ClientSize.Width - 260); };

            Panel head = new Panel();
            head.Dock = DockStyle.Top;
            head.Height = 26;
            head.BackColor = Theme.Panel;
            Label h1 = MakeHeadLabel("Время", 10, 90);
            Label h2 = MakeHeadLabel("Тип", 160, 90);
            Label h3 = MakeHeadLabel("Описание", 260, 400);
            head.Controls.Add(h1);
            head.Controls.Add(h2);
            head.Controls.Add(h3);

            Panel body = new Panel();
            body.Dock = DockStyle.Fill;
            body.BackColor = Theme.Background;
            body.Padding = new Padding(16, 0, 16, 16);
            body.Controls.Add(list);
            body.Controls.Add(head);

            Controls.Add(body);
            Controls.Add(top);

            app.Log.EntryAdded += OnEntryAdded;
        }

        private Label MakeHeadLabel(string text, int x, int width)
        {
            Label l = new Label();
            l.Text = text;
            l.ForeColor = Theme.Muted;
            l.Font = Theme.Regular(8.5f);
            l.AutoSize = false;
            l.SetBounds(x, 4, width, 18);
            l.BackColor = Theme.Panel;
            return l;
        }

        public void RefreshView()
        {
            entries.Clear();
            entries.AddRange(app.Log.GetRecent(1000));
            Rebuild();
        }

        private void OnEntryAdded(LogEntry entry)
        {
            try
            {
                if (IsDisposed) return;
                if (!IsHandleCreated) return;
                BeginInvoke(new Action<LogEntry>(AddEntry), entry);
            }
            catch { }
        }

        private void LoadRecent()
        {
            List<LogEntry> recent = app.Log.GetRecent(500);
            foreach (LogEntry e in recent) entries.Add(e);
            Rebuild();
        }

        private void AddEntry(LogEntry e)
        {
            entries.Add(e);
            if (entries.Count > 3000) entries.RemoveRange(0, entries.Count - 3000);
            if (Matches(e)) AddToList(e);
            UpdateCount();
        }

        private bool Matches(LogEntry e)
        {
            string sel = filter.SelectedItem as string;
            if (sel != null && sel != "Все категории" && e.CategoryName != sel) return false;
            string q = search.Text.Trim();
            if (q.Length > 0 && e.Message.IndexOf(q, StringComparison.OrdinalIgnoreCase) < 0) return false;
            return true;
        }

        private void AddToList(LogEntry e)
        {
            ListViewItem item = new ListViewItem(e.Time.ToString("HH:mm:ss"));
            item.SubItems.Add(e.CategoryName);
            item.SubItems.Add(e.Message);
            if (e.Category == LogCategory.Error) item.ForeColor = Theme.Red;
            else if (e.Category == LogCategory.Warning) item.ForeColor = Theme.Yellow;
            else if (e.Category == LogCategory.Reconnect) item.ForeColor = Theme.Orange;
            else if (e.Category == LogCategory.Network) item.ForeColor = Theme.Muted;
            list.Items.Add(item);
            if (list.Items.Count > 3000) list.Items.RemoveAt(0);
            if (list.Items.Count > 0) list.Items[list.Items.Count - 1].EnsureVisible();
            UpdateCount();
        }

        private void Rebuild()
        {
            if (list == null) return;
            list.BeginUpdate();
            list.Items.Clear();
            foreach (LogEntry e in entries)
                if (Matches(e)) AddToList(e);
            list.EndUpdate();
            UpdateCount();
        }

        private void UpdateCount()
        {
            if (lblCount != null) lblCount.Text = "показано: " + list.Items.Count + " из " + entries.Count;
        }

        private void ExportLog()
        {
            SaveFileDialog dlg = new SaveFileDialog();
            dlg.Filter = "CSV (*.csv)|*.csv";
            dlg.FileName = "netwatch-log-" + DateTime.Now.ToString("yyyyMMdd-HHmm") + ".csv";
            if (dlg.ShowDialog(this) != DialogResult.OK) return;
            List<LogEntry> filtered = new List<LogEntry>();
            foreach (LogEntry e in entries) if (Matches(e)) filtered.Add(e);
            string err = app.Log.Export(filtered, dlg.FileName);
            if (err != null) MessageBox.Show(this, "Не удалось сохранить: " + err, "NetWatch", MessageBoxButtons.OK, MessageBoxIcon.Warning);
        }
    }
}
