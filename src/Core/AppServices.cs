using System;

namespace NetWatchApp.Core
{
    /// <summary>Контейнер сервисов, передаваемый страницам интерфейса.</summary>
    public class AppServices
    {
        public SettingsManager Settings;
        public LogManager Log;
        public StatisticsManager Stats;
        public NetworkMonitor Monitor;
        public ReconnectManager Reconnect;
        public UI.TrayManager Tray;
        public System.Windows.Forms.Form MainForm;
    }
}
