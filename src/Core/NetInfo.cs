using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Net;
using System.Net.NetworkInformation;
using System.Net.Sockets;
using System.Text;

namespace NetWatchApp.Core
{
    public class WifiState
    {
        public string AdapterName = "";
        public string Description = "";
        public string Ssid = "";
        public string Profile = "";
        public string StateText = "";
        public bool Connected;

        public bool HasSsid { get { return !string.IsNullOrEmpty(Ssid); } }
    }

    public class NetshResult
    {
        public int ExitCode;
        public string Output = "";
        public string Error = "";
        public bool TimedOut;
        public bool Ok { get { return !TimedOut && ExitCode == 0; } }
    }

    /// <summary>Сведения о сети: адаптер, IP, шлюз, DNS, Wi-Fi профиль; запуск netsh.</summary>
    public static class NetInfo
    {
        // ---------- система ----------
        public static NetworkInterface GetActiveWifi()
        {
            try
            {
                foreach (NetworkInterface ni in NetworkInterface.GetAllNetworkInterfaces())
                {
                    if (ni.NetworkInterfaceType == NetworkInterfaceType.Wireless80211 &&
                        ni.OperationalStatus == OperationalStatus.Up)
                        return ni;
                }
            }
            catch { }
            return null;
        }

        public static string DetectGateway()
        {
            try
            {
                NetworkInterface ni = GetActiveWifi();
                if (ni == null) return null;
                foreach (GatewayIPAddressInformation gw in ni.GetIPProperties().GatewayAddresses)
                {
                    if (gw.Address != null && gw.Address.AddressFamily == AddressFamily.InterNetwork)
                        return gw.Address.ToString();
                }
            }
            catch { }
            return null;
        }

        public static string GetLocalIp(string adapterName)
        {
            try
            {
                foreach (NetworkInterface ni in NetworkInterface.GetAllNetworkInterfaces())
                {
                    if (!string.IsNullOrEmpty(adapterName) && ni.Name != adapterName) continue;
                    if (ni.OperationalStatus != OperationalStatus.Up) continue;
                    foreach (UnicastIPAddressInformation ip in ni.GetIPProperties().UnicastAddresses)
                    {
                        if (ip.Address.AddressFamily == AddressFamily.InterNetwork)
                            return ip.Address.ToString();
                    }
                }
            }
            catch { }
            return "";
        }

        public static string GetDns(string adapterName)
        {
            try
            {
                foreach (NetworkInterface ni in NetworkInterface.GetAllNetworkInterfaces())
                {
                    if (!string.IsNullOrEmpty(adapterName) && ni.Name != adapterName) continue;
                    if (ni.OperationalStatus != OperationalStatus.Up) continue;
                    List<string> list = new List<string>();
                    foreach (IPAddress dns in ni.GetIPProperties().DnsAddresses)
                        if (dns.AddressFamily == AddressFamily.InterNetwork) list.Add(dns.ToString());
                    if (list.Count > 0) return string.Join(", ", list.ToArray());
                }
            }
            catch { }
            return "";
        }

        // ---------- TCP ----------
        public static bool TryTcp(string host, int port, int timeoutMs, out int elapsedMs)
        {
            elapsedMs = -1;
            try
            {
                Stopwatch sw = Stopwatch.StartNew();
                using (TcpClient c = new TcpClient())
                {
                    IAsyncResult ar = c.BeginConnect(host, port, null, null);
                    if (!ar.AsyncWaitHandle.WaitOne(timeoutMs)) return false;
                    c.EndConnect(ar);
                    sw.Stop();
                    elapsedMs = (int)sw.ElapsedMilliseconds;
                    return c.Connected;
                }
            }
            catch { return false; }
        }

        // ---------- netsh ----------
        public static NetshResult RunNetsh(string arguments, int timeoutMs)
        {
            NetshResult res = new NetshResult();
            try
            {
                ProcessStartInfo psi = new ProcessStartInfo("netsh", arguments);
                psi.CreateNoWindow = true;
                psi.UseShellExecute = false;
                psi.RedirectStandardOutput = true;
                psi.RedirectStandardError = true;
                try { psi.StandardOutputEncoding = Encoding.GetEncoding(866); psi.StandardErrorEncoding = Encoding.GetEncoding(866); } catch { }

                using (Process p = Process.Start(psi))
                {
                    if (p == null) { res.Error = "не удалось запустить netsh"; return res; }
                    StringBuilder stdout = new StringBuilder();
                    StringBuilder stderr = new StringBuilder();
                    // читаем потоки в фоне
                    System.Threading.ThreadPool.QueueUserWorkItem(delegate
                    {
                        try { string line; while ((line = p.StandardOutput.ReadLine()) != null) { lock (stdout) stdout.AppendLine(line); } } catch { }
                    });
                    System.Threading.ThreadPool.QueueUserWorkItem(delegate
                    {
                        try { string line; while ((line = p.StandardError.ReadLine()) != null) { lock (stderr) stderr.AppendLine(line); } } catch { }
                    });

                    if (!p.WaitForExit(timeoutMs))
                    {
                        res.TimedOut = true;
                        try { p.Kill(); } catch { }
                    }
                    try { p.WaitForExit(2000); } catch { }

                    lock (stdout) res.Output = stdout.ToString().Trim();
                    lock (stderr) res.Error = stderr.ToString().Trim();
                    try { res.ExitCode = p.ExitCode; } catch { res.ExitCode = -1; }
                }
            }
            catch (Exception ex) { res.Error = ex.Message; res.ExitCode = -1; }
            return res;
        }

        // ---------- Wi-Fi ----------
        public static WifiState GetWifiState()
        {
            WifiState st = new WifiState();
            try
            {
                NetshResult r = RunNetsh("wlan show interfaces", 8000);
                if (!r.Ok) return st;
                foreach (string raw in r.Output.Split('\n'))
                {
                    string line = raw.Trim();
                    int colon = line.IndexOf(':');
                    if (colon <= 0) continue;
                    string key = line.Substring(0, colon).Trim().ToLowerInvariant();
                    string val = line.Substring(colon + 1).Trim();

                    if (key == "name" || key == "имя") st.AdapterName = val;
                    else if (key == "description" || key == "описание") st.Description = val;
                    else if (key == "ssid") st.Ssid = val;
                    else if (key == "profile" || key == "профиль" || key.StartsWith("профиль")) st.Profile = val;
                    else if (key == "state" || key == "состояние") { st.StateText = val; st.Connected = val.IndexOf("подключ", StringComparison.OrdinalIgnoreCase) >= 0 || val.IndexOf("connected", StringComparison.OrdinalIgnoreCase) >= 0; }
                }
            }
            catch { }
            return st;
        }

        public static List<string> GetWlanProfiles()
        {
            List<string> list = new List<string>();
            try
            {
                NetshResult r = RunNetsh("wlan show profiles", 10000);
                if (!r.Ok) return list;
                foreach (string raw in r.Output.Split('\n'))
                {
                    string line = raw.Trim();
                    int colon = line.IndexOf(':');
                    if (colon <= 0) continue;
                    string key = line.Substring(0, colon).Trim().ToLowerInvariant();
                    if (key.IndexOf("profile", StringComparison.Ordinal) >= 0 || key.IndexOf("профил", StringComparison.Ordinal) >= 0)
                    {
                        string name = line.Substring(colon + 1).Trim();
                        if (name.Length > 0 && !list.Contains(name)) list.Add(name);
                    }
                }
            }
            catch { }
            return list;
        }

        public static List<string> GetWlanAdapters()
        {
            List<string> list = new List<string>();
            try
            {
                NetshResult r = RunNetsh("wlan show interfaces", 8000);
                if (r.Ok)
                {
                    foreach (string raw in r.Output.Split('\n'))
                    {
                        string line = raw.Trim();
                        int colon = line.IndexOf(':');
                        if (colon <= 0) continue;
                        string key = line.Substring(0, colon).Trim().ToLowerInvariant();
                        if (key == "name" || key == "имя") list.Add(line.Substring(colon + 1).Trim());
                    }
                }
                if (list.Count == 0)
                {
                    NetworkInterface wifi = GetActiveWifi();
                    if (wifi != null) list.Add(wifi.Name);
                }
            }
            catch { }
            return list;
        }

        /// <summary>Версия Windows для письма поддержки.</summary>
        public static string WindowsVersion
        {
            get
            {
                try
                {
                    object dv = Microsoft.Win32.Registry.GetValue(@"HKEY_LOCAL_MACHINE\SOFTWARE\Microsoft\Windows NT\CurrentVersion", "DisplayVersion", "");
                    string build = Environment.OSVersion.Version.Build.ToString();
                    int major = Environment.OSVersion.Version.Major;
                    string name = (major >= 10 && Environment.OSVersion.Version.Build >= 22000) ? "Windows 11" : "Windows 10";
                    string display = dv == null ? "" : dv.ToString();
                    return name + (display.Length > 0 ? " " + display : "") + " (build " + build + ")";
                }
                catch { return Environment.OSVersion.VersionString; }
            }
        }

        public static string Version
        {
            get
            {
                try
                {
                    Version v = System.Reflection.Assembly.GetExecutingAssembly().GetName().Version;
                    return v.Major + "." + v.Minor + "." + v.Build;
                }
                catch { return "1.1.0"; }
            }
        }
    }
}
