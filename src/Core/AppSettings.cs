using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Text;

namespace NetWatchApp.Core
{
    /// <summary>Настройки приложения с сохранением в netwatch.ini рядом с exe.</summary>
    public class AppSettings
    {
        public int CheckIntervalMs = 2000;
        public string GatewayHost = "192.168.0.1";
        public int GatewayPort = 80;
        public string InetHosts = "1.1.1.1,8.8.8.8,9.9.9.9";
        public int InetPort = 443;
        public int FailThreshold = 4;
        public int ReconnectCooldownSec = 180;
        public int MaxReconnectAttempts = 3;
        public bool AutoReconnect = false;
        public bool RunAtStartup = false;
        public bool Notifications = true;
        public string AdapterName = "";
        public string ProfileName = "";
        public string LogLevel = "Normal"; // Verbose | Normal | Minimal

        public string[] InetHostList()
        {
            List<string> list = new List<string>();
            if (!string.IsNullOrEmpty(InetHosts))
            {
                foreach (string part in InetHosts.Split(new char[] { ',', ';', ' ' }, StringSplitOptions.RemoveEmptyEntries))
                    list.Add(part.Trim());
            }
            if (list.Count == 0) list.Add("1.1.1.1");
            return list.ToArray();
        }
    }

    /// <summary>Загрузка/сохранение настроек в INI-файле.</summary>
    public class SettingsManager
    {
        private readonly string path;
        private readonly object sync = new object();

        public AppSettings Current { get; private set; }

        public SettingsManager(string path)
        {
            this.path = path;
            Current = new AppSettings();
            Load();
        }

        public string FilePath { get { return path; } }

        public void SetCurrent(AppSettings value) { lock (sync) { Current = value; } }

        public void Load()
        {
            AppSettings s = new AppSettings();
            try
            {
                if (File.Exists(path))
                {
                    string section = "";
                    foreach (string raw in File.ReadAllLines(path, Encoding.UTF8))
                    {
                        string line = raw.Trim();
                        if (line.Length == 0 || line.StartsWith(";") || line.StartsWith("#")) continue;
                        if (line.StartsWith("[") && line.EndsWith("]")) { section = line.Substring(1, line.Length - 2).Trim().ToLowerInvariant(); continue; }
                        int eq = line.IndexOf('=');
                        if (eq <= 0) continue;
                        string key = line.Substring(0, eq).Trim();
                        string val = line.Substring(eq + 1).Trim();
                        Apply(s, section, key, val);
                    }
                }
            }
            catch { /* повреждённый конфиг - работаем на значениях по умолчанию */ }

            if (string.IsNullOrEmpty(s.GatewayHost)) s.GatewayHost = NetInfo.DetectGateway() ?? "192.168.0.1";
            lock (sync) { Current = s; }
        }

        private static void Apply(AppSettings s, string section, string key, string val)
        {
            switch (key.ToLowerInvariant())
            {
                case "intervalms": s.CheckIntervalMs = ParseInt(val, s.CheckIntervalMs); break;
                case "gateway": s.GatewayHost = val; break;
                case "gatewayport": s.GatewayPort = ParseInt(val, s.GatewayPort); break;
                case "inethosts": s.InetHosts = val; break;
                case "inetport": s.InetPort = ParseInt(val, s.InetPort); break;
                case "failthreshold": s.FailThreshold = ParseInt(val, s.FailThreshold); break;
                case "reconnectcooldownsec": s.ReconnectCooldownSec = ParseInt(val, s.ReconnectCooldownSec); break;
                case "maxreconnectattempts": s.MaxReconnectAttempts = ParseInt(val, s.MaxReconnectAttempts); break;
                case "autoreconnect": s.AutoReconnect = ParseBool(val, s.AutoReconnect); break;
                case "runatstartup": s.RunAtStartup = ParseBool(val, s.RunAtStartup); break;
                case "notifications": s.Notifications = ParseBool(val, s.Notifications); break;
                case "adapter": s.AdapterName = val; break;
                case "profile": s.ProfileName = val; break;
                case "loglevel": s.LogLevel = val; break;
            }
        }

        private static int ParseInt(string val, int def)
        {
            int r;
            return int.TryParse(val, NumberStyles.Integer, CultureInfo.InvariantCulture, out r) ? r : def;
        }

        private static bool ParseBool(string val, bool def)
        {
            bool r;
            if (bool.TryParse(val, out r)) return r;
            if (val == "1") return true;
            if (val == "0") return false;
            return def;
        }

        public void Save()
        {
            AppSettings s = Current;
            StringBuilder sb = new StringBuilder();
            sb.AppendLine("; NetWatch settings");
            sb.AppendLine("[network]");
            sb.AppendLine("IntervalMs=" + s.CheckIntervalMs);
            sb.AppendLine("Gateway=" + s.GatewayHost);
            sb.AppendLine("GatewayPort=" + s.GatewayPort);
            sb.AppendLine("InetHosts=" + s.InetHosts);
            sb.AppendLine("InetPort=" + s.InetPort);
            sb.AppendLine("FailThreshold=" + s.FailThreshold);
            sb.AppendLine("Adapter=" + s.AdapterName);
            sb.AppendLine("Profile=" + s.ProfileName);
            sb.AppendLine();
            sb.AppendLine("[reconnect]");
            sb.AppendLine("AutoReconnect=" + s.AutoReconnect);
            sb.AppendLine("ReconnectCooldownSec=" + s.ReconnectCooldownSec);
            sb.AppendLine("MaxReconnectAttempts=" + s.MaxReconnectAttempts);
            sb.AppendLine();
            sb.AppendLine("[app]");
            sb.AppendLine("RunAtStartup=" + s.RunAtStartup);
            sb.AppendLine("Notifications=" + s.Notifications);
            sb.AppendLine("LogLevel=" + s.LogLevel);

            try
            {
                lock (sync)
                {
                    string dir = Path.GetDirectoryName(path);
                    if (!string.IsNullOrEmpty(dir) && !Directory.Exists(dir)) Directory.CreateDirectory(dir);
                    File.WriteAllText(path, sb.ToString(), Encoding.UTF8);
                }
            }
            catch { }
        }

        public static List<string> Validate(AppSettings s)
        {
            List<string> errors = new List<string>();
            System.Net.IPAddress ip;
            if (!System.Net.IPAddress.TryParse(s.GatewayHost, out ip)) errors.Add("Адрес роутера: неверный IP");
            if (s.GatewayPort < 1 || s.GatewayPort > 65535) errors.Add("Порт роутера: 1-65535");
            if (s.InetPort < 1 || s.InetPort > 65535) errors.Add("Порт интернета: 1-65535");
            if (s.CheckIntervalMs < 200 || s.CheckIntervalMs > 60000) errors.Add("Интервал: 200-60000 мс");
            if (s.FailThreshold < 1 || s.FailThreshold > 100) errors.Add("Порог ошибок: 1-100");
            if (s.ReconnectCooldownSec < 10 || s.ReconnectCooldownSec > 3600) errors.Add("Пауза переподключений: 10-3600 с");
            if (s.MaxReconnectAttempts < 0 || s.MaxReconnectAttempts > 100) errors.Add("Лимит попыток: 0-100");
            foreach (string h in s.InetHostList())
            {
                System.Net.IPAddress a;
                if (!System.Net.IPAddress.TryParse(h, out a)) { errors.Add("Внешний адрес: " + h + " - не IP"); break; }
            }
            return errors;
        }
    }
}

