using System;
using System.Drawing;
using System.Windows.Forms;
using NetWatchApp.Core;

namespace NetWatchApp.UI
{
    /// <summary>О программе и поддержка.</summary>
    public class AboutPage : Panel
    {
        private Label title;
        private Label subtitle;
        private FlowLayoutPanel flow;
        private CardPanel supportCard;
        private readonly System.Collections.Generic.List<CardPanel> cards = new System.Collections.Generic.List<CardPanel>();

        private const string SupportEmail = "netwatch.support.dev@gmail.com";

        public AboutPage(AppServices app)
        {
            BackColor = Theme.Background;
            AutoScroll = true;
            BuildUi(app);
            Resize += delegate { LayoutCards(); };
        }

        private void BuildUi(AppServices app)
        {
            title = new Label();
            title.Text = "NetWatch";
            title.Font = Theme.Bold(24f);
            title.ForeColor = Theme.Text;
            title.AutoSize = true;
            title.BackColor = Theme.Background;
            title.Location = new Point(24, 18);
            Controls.Add(title);

            subtitle = new Label();
            subtitle.Text = "Версия " + NetInfo.Version + " · Windows 10/11 · .NET Framework 4.x";
            subtitle.Font = Theme.Regular(9.5f);
            subtitle.ForeColor = Theme.Muted;
            subtitle.AutoSize = true;
            subtitle.BackColor = Theme.Background;
            subtitle.Location = new Point(26, 58);
            Controls.Add(subtitle);

            flow = new FlowLayoutPanel();
            flow.FlowDirection = FlowDirection.TopDown;
            flow.WrapContents = false;
            flow.AutoSize = true;
            flow.AutoSizeMode = AutoSizeMode.GrowAndShrink;
            flow.BackColor = Theme.Background;
            flow.Location = new Point(18, 92);
            flow.Anchor = AnchorStyles.Top | AnchorStyles.Left | AnchorStyles.Right;
            Controls.Add(flow);

            AddCard("Назначение",
                "Постоянный контроль доступности роутера и интернета. При подтверждённом зависании Wi-Fi NetWatch " +
                "мягко переподключается к сохранённому профилю - без выключения адаптера, драйвера и службы WLAN.");

            AddCard("Возможности",
                "• Проверки TCP каждые N секунд: роутер и несколько внешних адресов\n" +
                "• Мягкое восстановление Wi-Fi: netsh disconnect/connect, без отключения адаптера\n" +
                "• Этапы восстановления и три результата: успешно / частично / неудачно\n" +
                "• График задержек и доступности за 15 минут, 1, 6 и 24 часа\n" +
                "• Журнал событий с категориями, поиском и экспортом\n" +
                "• Настройки в netwatch.ini, автозапуск, уведомления Windows\n" +
                "• Работа в системном трее и защита от второго экземпляра");

            AddCard("Технологии",
                "C# · Windows Forms · .NET Framework 4.x · GDI+ (собственные элементы управления) · netsh wlan · NotifyIcon");

            AddCard("Автор",
                "Разработчик: Christopher (Krishleb)\n© 2026 Christopher. Все права защищены.");

            AddSupportCard();

            LayoutCards();
        }

        private void AddCard(string cardTitle, string text)
        {
            CardPanel card = new CardPanel();
            card.Title = cardTitle;
            card.BackColor = Theme.Card;
            card.Margin = new Padding(0, 0, 0, 12);

            Label label = new Label();
            label.Text = text;
            label.ForeColor = Theme.Text;
            label.Font = Theme.Regular(9.5f);
            label.AutoSize = true;
            label.BackColor = Theme.Card;
            label.Location = new Point(16, 40);
            card.Controls.Add(label);
            card.Tag = label;

            flow.Controls.Add(card);
            cards.Add(card);
        }

        private void AddSupportCard()
        {
            supportCard = new CardPanel();
            supportCard.Title = "Поддержка и сообщения об ошибках";
            supportCard.BackColor = Theme.Card;
            supportCard.Margin = new Padding(0, 0, 0, 12);

            FlowLayoutPanel inner = new FlowLayoutPanel();
            inner.FlowDirection = FlowDirection.TopDown;
            inner.WrapContents = false;
            inner.Dock = DockStyle.Fill;
            inner.BackColor = Theme.Card;
            inner.Padding = new Padding(0, 0, 0, 0);

            Label question = SupportLabel("Нашли ошибку или столкнулись с проблемой при использовании NetWatch?", Theme.Text, 9.5f, true);
            Label writeTo = SupportLabel("Напишите на электронную почту:", Theme.Muted, 9f, false);

            LinkLabel mail = new LinkLabel();
            mail.Text = SupportEmail;
            mail.Font = Theme.Bold(10f);
            mail.LinkColor = Theme.Accent;
            mail.ActiveLinkColor = Theme.AccentHover;
            mail.VisitedLinkColor = Theme.Accent;
            mail.LinkBehavior = LinkBehavior.AlwaysUnderline;
            mail.AutoSize = true;
            mail.BackColor = Theme.Card;
            mail.Margin = new Padding(0, 2, 0, 10);
            mail.LinkClicked += delegate { WriteSupportMail(); };

            Label what = SupportLabel("В сообщении желательно указать:", Theme.Text, 9f, true);
            Label list = SupportLabel(
                "• версию NetWatch;\n" +
                "• версию Windows;\n" +
                "• описание проблемы;\n" +
                "• действия, после которых появилась ошибка;\n" +
                "• фрагмент журнала ошибок, если он имеется.",
                Theme.Muted, 9f, false);

            Label note = SupportLabel("Все сообщения используются для улучшения и исправления NetWatch.",
                Theme.Muted, 8.5f, false);

            RedButton write = new RedButton();
            write.Text = "Написать письмо";
            write.Flat = true;
            write.Width = 180;
            write.Height = 32;
            write.Margin = new Padding(0, 10, 0, 0);
            write.Click += delegate { WriteSupportMail(); };

            inner.Controls.Add(question);
            inner.Controls.Add(writeTo);
            inner.Controls.Add(mail);
            inner.Controls.Add(what);
            inner.Controls.Add(list);
            inner.Controls.Add(note);
            inner.Controls.Add(write);

            supportCard.Controls.Add(inner);
            flow.Controls.Add(supportCard);
        }

        private Label SupportLabel(string text, Color color, float size, bool bold)
        {
            Label l = new Label();
            l.Text = text;
            l.ForeColor = color;
            l.Font = bold ? Theme.Bold(size) : Theme.Regular(size);
            l.AutoSize = true;
            l.BackColor = Theme.Card;
            l.Margin = new Padding(0, 0, 0, 4);
            return l;
        }

        private void WriteSupportMail()
        {
            try
            {
                string subject = "NetWatch " + NetInfo.Version + " - сообщение об ошибке";
                string body = "Версия NetWatch: " + NetInfo.Version + Environment.NewLine +
                              "Версия Windows: " + NetInfo.WindowsVersion + Environment.NewLine +
                              Environment.NewLine +
                              "Описание проблемы:" + Environment.NewLine + Environment.NewLine +
                              "Действия, после которых появилась ошибка:" + Environment.NewLine + Environment.NewLine +
                              "Фрагмент журнала ошибок:" + Environment.NewLine;
                string url = "mailto:" + SupportEmail +
                             "?subject=" + Uri.EscapeDataString(subject) +
                             "&body=" + Uri.EscapeDataString(body);
                System.Diagnostics.Process.Start(url);
            }
            catch { }
        }

        private void LayoutCards()
        {
            if (flow == null) return;
            int width = Math.Max(400, ClientSize.Width - 56);
            flow.Width = width;

            foreach (CardPanel card in cards)
            {
                Label label = card.Tag as Label;
                if (label == null) continue;
                card.Width = width - 8;
                label.MaximumSize = new Size(card.Width - 32, 0);
                label.Location = new Point(16, 40);
                card.Height = label.Bottom + 16;
            }

            if (supportCard != null)
            {
                supportCard.Width = width - 8;
                supportCard.Height = 320;
            }
        }
    }
}
