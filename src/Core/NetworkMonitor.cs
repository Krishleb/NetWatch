using System;
using System.Diagnostics;
using System.Threading;

namespace NetWatchApp.Core
{
    public enum ConnectivityState
    {
        Online = 0,
        Limited = 1,
        Offline = 2,
        Reconnecting = 3
    }

    public class CheckResult
    {
        public DateTime Time;
        public bool GatewayOk;
        public int GatewayMs = -1;
        public bool InetOk;
        public int InetMs = -1;
        public string InetHost = "";
        public int FailStreak;
    }

    /// <summary>Единственный цикл мониторинга: роутер + интернет.</summary>
    public class NetworkMonitor : IDisposable
    {
        private readonly Func<AppSettings> settingsProvider;
        private readonly LogManager log;
        private readonly StatisticsManager stats;

        private Thread thread;
        private readonly ManualResetEvent stopEvent = new ManualResetEvent(false);
        private volatile bool running;

        private int failStreak;
        private volatile bool holdState;
        private ConnectivityState state = ConnectivityState.Offline;
        private CheckResult lastResult;

        private readonly object stateLock = new object();

        public event Action<CheckResult> CheckCompleted;
        public event Action<ConnectivityState> StateChanged;

        public NetworkMonitor(Func<AppSettings> settingsProvider, LogManager log, StatisticsManager stats)
        {
            this.settingsProvider = settingsProvider;
            this.log = log;
            this.stats = stats;
        }

        public ConnectivityState State
        {
            get { lock (stateLock) return state; }
        }

        public CheckResult LastResult
        {
            get { lock (stateLock) return lastResult; }
        }

        public int FailStreak { get { return Thread.VolatileRead(ref failStreak); } }

        public void Start()
        {
            if (running) return;
            running = true;
            stopEvent.Reset();
            thread = new Thread(Loop);
            thread.IsBackground = true;
            thread.Name = "NetworkMonitor";
            thread.Start();
        }

        public void Stop()
        {
            running = false;
            stopEvent.Set();
            Thread t = thread;
            if (t != null)
            {
                try { if (!t.Join(4000)) { } } catch { }
                thread = null;
            }
        }

        public void Dispose()
        {
            Stop();
            stopEvent.Close();
        }

        /// <summary>Во время переподключения не даём монитору перебить статус RECONNECTING.</summary>
        public void BeginReconnecting() { holdState = true; SetState(ConnectivityState.Reconnecting); }
        public void EndReconnecting() { holdState = false; }

        public void SetState(ConnectivityState newState)
        {
            bool changed;
            lock (stateLock)
            {
                changed = state != newState;
                state = newState;
            }
            if (changed)
            {
                Action<ConnectivityState> handler = StateChanged;
                if (handler != null) { try { handler(newState); } catch { } }
            }
        }

        public CheckResult CheckOnce()
        {
            CheckResult r = PerformCheck(settingsProvider());
            lock (stateLock) lastResult = r;
            return r;
        }

        private CheckResult PerformCheck(AppSettings s)
        {
            CheckResult r = new CheckResult();
            r.Time = DateTime.Now;

            r.GatewayOk = NetInfo.TryTcp(s.GatewayHost, s.GatewayPort, 1500, out r.GatewayMs);
            if (r.GatewayOk) Interlocked.Exchange(ref failStreak, 0);
            else Interlocked.Increment(ref failStreak);
            r.FailStreak = FailStreak;

            string[] hosts = s.InetHostList();
            foreach (string host in hosts)
            {
                int ms;
                if (NetInfo.TryTcp(host, s.InetPort, 2500, out ms))
                {
                    r.InetOk = true; r.InetMs = ms; r.InetHost = host;
                    break;
                }
            }
            if (!r.InetOk) r.InetHost = hosts.Length > 0 ? hosts[0] : "";

            stats.AddCheck(r.GatewayOk, r.GatewayMs, r.InetOk, r.InetMs);
            return r;
        }

        private void Loop()
        {
            while (running)
            {
                Stopwatch sw = Stopwatch.StartNew();
                try
                {
                    AppSettings s = settingsProvider();
                    CheckResult r = PerformCheck(s);
                    lock (stateLock) lastResult = r;

                    if (!holdState)
                    {
                        if (r.GatewayOk && r.InetOk) SetState(ConnectivityState.Online);
                        else if (r.GatewayOk) SetState(ConnectivityState.Limited);
                        else SetState(ConnectivityState.Offline);
                    }

                    Action<CheckResult> handler = CheckCompleted;
                    if (handler != null) { try { handler(r); } catch { } }

                    if (!r.GatewayOk && r.FailStreak >= s.FailThreshold)
                        log.Network("роутер не отвечает: провалов подряд " + r.FailStreak);
                }
                catch (Exception ex)
                {
                    log.LogFatal("monitor-loop", ex);
                }

                sw.Stop();
                int interval = settingsProvider().CheckIntervalMs;
                long wait = interval - sw.ElapsedMilliseconds;
                if (wait < 150) wait = 150;
                if (stopEvent.WaitOne((int)wait)) break;
            }
        }
    }
}
