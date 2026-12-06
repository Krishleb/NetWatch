using System;
using System.Collections.Generic;
using System.IO;
using System.Text;
using System.Threading;

namespace NetWatchApp.Core
{
    public class LatencySample
    {
        public DateTime Time;
        public int GatewayMs;   // -1 = нет ответа
        public int InetMs;      // -1 = нет ответа
        public bool GatewayOk;
        public bool InetOk;
    }

    public class ReconnectRecord
    {
        public DateTime Time;
        public string Result;     // Успешно | Частично | Неудачно
        public int DurationMs;
        public string Reason;
    }

    /// <summary>Потокобезопасная статистика и история для графиков.</summary>
    public class StatisticsManager
    {
        private int totalChecks;
        private int okChecks;
        private int failChecks;
        private int reconnectAttempts;
        private int reconnectSuccess;
        private int reconnectPartial;
        private int reconnectFailed;

        private readonly object historyLock = new object();
        private readonly List<LatencySample> history = new List<LatencySample>();
        private const int MaxHistory = 60000;

        private readonly object recentLock = new object();
        private readonly List<ReconnectRecord> recentReconnects = new List<ReconnectRecord>(64);

        public DateTime StartedAt { get; private set; }

        public StatisticsManager()
        {
            StartedAt = DateTime.Now;
        }

        public int TotalChecks { get { return Thread.VolatileRead(ref totalChecks); } }
        public int OkChecks { get { return Thread.VolatileRead(ref okChecks); } }
        public int FailChecks { get { return Thread.VolatileRead(ref failChecks); } }
        public int ReconnectAttempts { get { return Thread.VolatileRead(ref reconnectAttempts); } }
        public int ReconnectSuccess { get { return Thread.VolatileRead(ref reconnectSuccess); } }
        public int ReconnectPartial { get { return Thread.VolatileRead(ref reconnectPartial); } }
        public int ReconnectFailed { get { return Thread.VolatileRead(ref reconnectFailed); } }
        public TimeSpan Uptime { get { return DateTime.Now - StartedAt; } }

        public void AddCheck(bool gatewayOk, int gatewayMs, bool inetOk, int inetMs)
        {
            Interlocked.Increment(ref totalChecks);
            if (gatewayOk) Interlocked.Increment(ref okChecks);
            else Interlocked.Increment(ref failChecks);

            LatencySample s = new LatencySample();
            s.Time = DateTime.Now;
            s.GatewayOk = gatewayOk; s.GatewayMs = gatewayOk ? gatewayMs : -1;
            s.InetOk = inetOk; s.InetMs = inetOk ? inetMs : -1;

            lock (historyLock)
            {
                history.Add(s);
                if (history.Count > MaxHistory) history.RemoveRange(0, history.Count - MaxHistory);
            }
        }

        public void AddReconnectAttempt() { Interlocked.Increment(ref reconnectAttempts); }

        public void AddReconnectResult(string result, int durationMs, string reason)
        {
            if (result == "Успешно") Interlocked.Increment(ref reconnectSuccess);
            else if (result == "Частично") Interlocked.Increment(ref reconnectPartial);
            else Interlocked.Increment(ref reconnectFailed);

            ReconnectRecord r = new ReconnectRecord();
            r.Time = DateTime.Now; r.Result = result; r.DurationMs = durationMs; r.Reason = reason;
            lock (recentLock)
            {
                recentReconnects.Insert(0, r);
                if (recentReconnects.Count > 50) recentReconnects.RemoveAt(recentReconnects.Count - 1);
            }
        }

        public List<ReconnectRecord> GetRecentReconnects(int count)
        {
            lock (recentLock)
            {
                int n = Math.Min(count, recentReconnects.Count);
                return recentReconnects.GetRange(0, n);
            }
        }

        public List<LatencySample> GetHistory(TimeSpan period)
        {
            DateTime from = DateTime.Now - period;
            List<LatencySample> result = new List<LatencySample>();
            lock (historyLock)
            {
                for (int i = history.Count - 1; i >= 0; i--)
                {
                    if (history[i].Time < from) break;
                    result.Add(history[i]);
                }
            }
            result.Reverse();
            return result;
        }

        public class PeriodStats
        {
            public int Count;
            public int Failures;
            public int AvgGateway, MinGateway, MaxGateway;
            public int AvgInet, MinInet, MaxInet;
            public double AvailabilityPercent;
        }

        public PeriodStats Compute(TimeSpan period)
        {
            List<LatencySample> data = GetHistory(period);
            PeriodStats st = new PeriodStats();
            st.Count = data.Count;
            if (data.Count == 0) return st;

            int gwSum = 0, gwN = 0, gwMin = int.MaxValue, gwMax = 0;
            int inSum = 0, inN = 0, inMin = int.MaxValue, inMax = 0;
            int bad = 0;

            foreach (LatencySample s in data)
            {
                if (!s.GatewayOk) bad++;
                if (s.GatewayOk && s.GatewayMs >= 0)
                {
                    gwSum += s.GatewayMs; gwN++; gwMin = Math.Min(gwMin, s.GatewayMs); gwMax = Math.Max(gwMax, s.GatewayMs);
                }
                if (s.InetOk && s.InetMs >= 0)
                {
                    inSum += s.InetMs; inN++; inMin = Math.Min(inMin, s.InetMs); inMax = Math.Max(inMax, s.InetMs);
                }
            }

            st.Failures = bad;
            st.AvailabilityPercent = data.Count == 0 ? 0 : 100.0 * (data.Count - bad) / data.Count;
            st.AvgGateway = gwN > 0 ? gwSum / gwN : -1; st.MinGateway = gwN > 0 ? gwMin : -1; st.MaxGateway = gwN > 0 ? gwMax : -1;
            st.AvgInet = inN > 0 ? inSum / inN : -1; st.MinInet = inN > 0 ? inMin : -1; st.MaxInet = inN > 0 ? inMax : -1;
            return st;
        }

        public string ExportCsv(string path)
        {
            try
            {
                StringBuilder sb = new StringBuilder();
                sb.AppendLine("time;gateway_ok;gateway_ms;inet_ok;inet_ms");
                lock (historyLock)
                {
                    foreach (LatencySample s in history)
                        sb.AppendLine(s.Time.ToString("yyyy-MM-dd HH:mm:ss") + ";" + (s.GatewayOk ? 1 : 0) + ";" + s.GatewayMs + ";" + (s.InetOk ? 1 : 0) + ";" + s.InetMs);
                }
                File.WriteAllText(path, sb.ToString(), Encoding.UTF8);
                return null;
            }
            catch (Exception ex) { return ex.Message; }
        }
    }
}
