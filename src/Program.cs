using System;
using System.IO;
using System.Threading;
using System.Windows.Forms;
using NetWatchApp.Core;
using NetWatchApp.UI;

namespace NetWatchApp
{
    internal static class Program
    {
        private static Mutex singleInstance;

        [STAThread]
        private static void Main(string[] args)
        {
            string dir = Application.StartupPath;
            SettingsManager settings = new SettingsManager(Path.Combine(dir, "netwatch.ini"));
            LogManager log = new LogManager(dir);
            log.SetVerbosity(settings.Current.LogLevel);

            Application.SetUnhandledExceptionMode(UnhandledExceptionMode.CatchException);
            Application.ThreadException += delegate(object s, ThreadExceptionEventArgs e) { log.LogFatal("UI", e.Exception); };
            AppDomain.CurrentDomain.UnhandledException += delegate(object s, UnhandledExceptionEventArgs e) { log.LogFatal("Domain", e.ExceptionObject as Exception); };

            bool selftest = false;
            foreach (string a in args) if (a == "--selftest") selftest = true;

            if (selftest)
            {
                Environment.ExitCode = RunSelfTest(settings, log);
                return;
            }

            bool createdNew;
            singleInstance = new Mutex(true, "Global\\NetWatch_SingleInstance_v1", out createdNew);
            if (!createdNew)
            {
                MessageBox.Show("NetWatch уже запущен - второе окно не нужно.", "NetWatch",
                    MessageBoxButtons.OK, MessageBoxIcon.Information);
                return;
            }

            Application.EnableVisualStyles();
            Application.SetCompatibleTextRenderingDefault(false);
            try
            {
                Application.Run(new MainForm(settings, log));
            }
            catch (Exception ex)
            {
                log.LogFatal("Main", ex);
            }
            finally
            {
                try { singleInstance.ReleaseMutex(); } catch { }
            }
        }

        /// <summary>Самопроверка без интерфейса: настройки, сеть, журнал.</summary>
        private static int RunSelfTest(SettingsManager settings, LogManager log)
        {
            int failures = 0;
            try
            {
                log.Info("=== self-test начат ===");

                // 1. сохранение/загрузка настроек
                AppSettings s = settings.Current;
                int interval = s.CheckIntervalMs;
                s.CheckIntervalMs = interval;
                settings.Save();
                SettingsManager reloaded = new SettingsManager(settings.FilePath);
                if (reloaded.Current.GatewayPort != s.GatewayPort) { failures++; log.Error("self-test: настройки не сохраняются"); }
                else log.Info("self-test: настройки сохраняются");

                // 2. проверки сети
                for (int i = 1; i <= 3; i++)
                {
                    int gwMs = -1, inMs = -1;
                    bool gw = NetInfo.TryTcp(s.GatewayHost, s.GatewayPort, 1500, out gwMs);
                    bool inet = false;
                    string host = s.InetHostList()[0];
                    foreach (string h in s.InetHostList())
                    {
                        if (NetInfo.TryTcp(h, s.InetPort, 2500, out inMs)) { inet = true; host = h; break; }
                    }
                    log.Info("self-test " + i + "/3: gw=" + (gw ? "OK " + gwMs + " мс" : "FAIL") +
                             ", inet=" + (inet ? "OK " + inMs + " мс" : "FAIL") + " (" + host + ")");
                    Thread.Sleep(300);
                }

                // 3. сведения о Wi-Fi
                WifiState wifi = NetInfo.GetWifiState();
                log.Info("self-test: адаптер=\"" + wifi.AdapterName + "\", профиль=\"" + wifi.Profile + "\", SSID=\"" + wifi.Ssid + "\"");

                log.Info("=== self-test завершён, ошибок: " + failures + " ===");
            }
            catch (Exception ex)
            {
                failures++;
                log.LogFatal("selftest", ex);
            }
            return failures == 0 ? 0 : 1;
        }
    }
}

