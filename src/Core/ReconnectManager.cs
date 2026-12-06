using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Threading;

namespace NetWatchApp.Core
{
    /// <summary>Мягкое переподключение Wi-Fi (без выключения адаптера).</summary>
    public class ReconnectManager
    {
        private readonly Func<AppSettings> settingsProvider;
        private readonly LogManager log;
        private readonly StatisticsManager stats;

        private int busy;                 // 0/1 - атомарная блокировка
        private int attemptsSinceSuccess;
        private DateTime lastAttempt = DateTime.MinValue;
        private DateTime lastSuccess = DateTime.MinValue;
        private DateTime lastFailure = DateTime.MinValue;
        private string lastResult = "";
        private long lastDurationMs;

        public event Action<string> StageChanged;
        public event Action<string, string, int> Completed; // result, detail, durationMs

        public ReconnectManager(Func<AppSettings> settingsProvider, LogManager log, StatisticsManager stats)
        {
            this.settingsProvider = settingsProvider;
            this.log = log;
            this.stats = stats;
        }

        public bool IsBusy { get { return Thread.VolatileRead(ref busy) != 0; } }
        public DateTime LastAttempt { get { return lastAttempt; } }
        public DateTime LastSuccess { get { return lastSuccess; } }
        public DateTime LastFailure { get { return lastFailure; } }
        public string LastResult { get { return lastResult; } }
        public long LastDurationMs { get { return Interlocked.Read(ref lastDurationMs); } }
        public int AttemptsSinceSuccess { get { return Thread.VolatileRead(ref attemptsSinceSuccess); } }

        private void Stage(string text)
        {
            Action<string> h = StageChanged;
            if (h != null) { try { h(text); } catch { } }
            log.Reconnect("этап: " + text);
        }

        /// <summary>Пытается запустить восстановление. Возвращает false и причину, если нельзя.</summary>
        public bool TryStart(bool manual, string reason, out string error)
        {
            error = null;
            if (Interlocked.CompareExchange(ref busy, 1, 0) != 0)
            {
                error = "переподключение уже выполняется";
                return false;
            }

            AppSettings s = settingsProvider();

            if (!manual && (DateTime.Now - lastAttempt).TotalSeconds < s.ReconnectCooldownSec)
            {
                Interlocked.Exchange(ref busy, 0);
                error = "пауза между автоматическими попытками (" + s.ReconnectCooldownSec + " с)";
                return false;
            }
            if (s.MaxReconnectAttempts > 0 && AttemptsSinceSuccess >= s.MaxReconnectAttempts)
            {
                Interlocked.Exchange(ref busy, 0);
                error = "достигнут лимит попыток (" + s.MaxReconnectAttempts + ")";
                return false;
            }
            if (string.IsNullOrEmpty(s.ProfileName))
            {
                Interlocked.Exchange(ref busy, 0);
                error = "не выбран Wi-Fi профиль в настройках";
                return false;
            }

            lastAttempt = DateTime.Now;
            stats.AddReconnectAttempt();
            log.Reconnect(">>> запуск мягкого восстановления Wi-Fi (" + (manual ? "вручную" : "автоматически") + "), причина: " + reason);

            ThreadPool.QueueUserWorkItem(delegate { Run(manual, reason); });
            return true;
        }

        private void Run(bool manual, string reason)
        {
            Stopwatch total = Stopwatch.StartNew();
            string result = "Неудачно";
            string detail = "";
            try
            {
                AppSettings s = settingsProvider();
                Stage("Проверка соединения");

                // защита от ложного срабатывания: если роутер уже отвечает - не рвём связь
                int ms;
                if (NetInfo.TryTcp(s.GatewayHost, s.GatewayPort, 1500, out ms))
                {
                    detail = "роутер уже отвечает (" + ms + " мс), переподключение не требуется";
                    result = "Отменено";
                    log.Reconnect("отмена: " + detail);
                    return;
                }

                WifiState wifi = NetInfo.GetWifiState();
                if (string.IsNullOrEmpty(wifi.AdapterName))
                {
                    detail = "Wi-Fi адаптер отключён или не найден";
                    log.Error(detail);
                    return;
                }

                List<string> profiles = NetInfo.GetWlanProfiles();
                bool profileExists = false;
                foreach (string p in profiles)
                    if (string.Equals(p, s.ProfileName, StringComparison.OrdinalIgnoreCase)) { profileExists = true; break; }
                if (!profileExists)
                {
                    detail = "Wi-Fi профиль \"" + s.ProfileName + "\" не найден в системе";
                    log.Error(detail);
                    return;
                }

                Stage("Отключение от текущей Wi-Fi сети");
                NetshResult disconnect = NetInfo.RunNetsh("wlan disconnect", 15000);
                log.Reconnect("netsh wlan disconnect: exit=" + disconnect.ExitCode +
                              (string.IsNullOrEmpty(disconnect.Error) ? "" : " | " + disconnect.Error));
                if (disconnect.TimedOut || (disconnect.ExitCode != 0 && !string.IsNullOrEmpty(disconnect.Error)))
                {
                    detail = "не удалось отключиться от сети" + (string.IsNullOrEmpty(disconnect.Error) ? "" : ": " + disconnect.Error);
                    log.Error(detail);
                    return;
                }
                Thread.Sleep(2500);

                Stage("Повторное подключение к профилю");
                NetshResult connect = NetInfo.RunNetsh("wlan connect name=\"" + s.ProfileName + "\"", 20000);
                log.Reconnect("netsh wlan connect \"" + s.ProfileName + "\": exit=" + connect.ExitCode +
                              (string.IsNullOrEmpty(connect.Error) ? "" : " | " + connect.Error));
                if (connect.TimedOut || connect.ExitCode != 0)
                {
                    detail = "netsh wlan connect завершился ошибкой" + (connect.ExitCode >= 0 ? " (код " + connect.ExitCode + ")" : "") +
                             (string.IsNullOrEmpty(connect.Error) ? "" : ": " + connect.Error);
                    log.Error(detail);
                    return;
                }

                Stage("Проверка роутера");
                bool gatewayOk = false;
                int gatewayMs = -1;
                for (int i = 0; i < 12; i++)
                {
                    Thread.Sleep(2500);
                    if (NetInfo.TryTcp(s.GatewayHost, s.GatewayPort, 1500, out gatewayMs)) { gatewayOk = true; break; }
                }

                Stage("Проверка интернета");
                bool inetOk = false;
                int inetMs = -1;
                if (gatewayOk)
                {
                    string[] hosts = s.InetHostList();
                    foreach (string host in hosts)
                    {
                        if (NetInfo.TryTcp(host, s.InetPort, 2500, out inetMs)) { inetOk = true; break; }
                    }
                }

                Stage("Завершение восстановления");
                if (gatewayOk && inetOk)
                {
                    result = "Успешно";
                    detail = "роутер " + gatewayMs + " мс, интернет есть";
                    attemptsSinceSuccess = 0;
                    lastSuccess = DateTime.Now;
                    log.Reconnect("восстановление успешно: " + detail);
                }
                else if (gatewayOk)
                {
                    result = "Частично";
                    detail = "Wi-Fi и роутер доступны (" + gatewayMs + " мс), интернета пока нет";
                    lastSuccess = DateTime.Now;
                    log.Warn("восстановление частичное: " + detail);
                }
                else
                {
                    result = "Неудачно";
                    detail = "подключение к роутеру не восстановлено";
                    lastFailure = DateTime.Now;
                    log.Error("восстановление не удалось: " + detail);
                }
            }
            catch (Exception ex)
            {
                detail = "исключение: " + ex.Message;
                log.LogFatal("reconnect", ex);
            }
            finally
            {
                total.Stop();
                Interlocked.Exchange(ref lastDurationMs, total.ElapsedMilliseconds);
                lastResult = result;
                if (result == "Неудачно") attemptsSinceSuccess++;
                if (result != "Отменено")
                    stats.AddReconnectResult(result, (int)total.ElapsedMilliseconds, reason + " - " + detail);
                log.Reconnect("итог: " + result + " (" + total.ElapsedMilliseconds + " мс) - " + detail);
                Interlocked.Exchange(ref busy, 0);

                Action<string, string, int> h = Completed;
                if (h != null) { try { h(result, detail, (int)total.ElapsedMilliseconds); } catch { } }
            }
        }
    }
}
