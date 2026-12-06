using System;
using System.Collections.Generic;
using System.IO;
using System.Text;

namespace NetWatchApp.Core
{
    public enum LogCategory { Info, Warning, Error, Reconnect, Network }

    public enum LogVerbosity { Minimal = 0, Normal = 1, Verbose = 2 }

    public class LogEntry
    {
        public DateTime Time;
        public LogCategory Category;
        public string Message;

        public LogEntry(DateTime time, LogCategory category, string message)
        {
            Time = time; Category = category; Message = message;
        }

        public string CategoryName
        {
            get
            {
                switch (Category)
                {
                    case LogCategory.Warning: return "WARNING";
                    case LogCategory.Error: return "ERROR";
                    case LogCategory.Reconnect: return "RECONNECT";
                    case LogCategory.Network: return "NETWORK";
                    default: return "INFO";
                }
            }
        }

        public override string ToString()
        {
            return Time.ToString("yyyy-MM-dd HH:mm:ss") + "  [" + CategoryName + "] " + Message;
        }
    }

    /// <summary>Журналирование в файл с ротацией и кольцевым списком для UI.</summary>
    public class LogManager
    {
        private readonly string logPath;
        private readonly string errorPath;
        private readonly long maxBytes = 5 * 1024 * 1024;
        private readonly object fileLock = new object();
        private readonly object listLock = new object();
        private readonly List<LogEntry> recent = new List<LogEntry>();
        private const int MaxRecent = 3000;

        public LogVerbosity Verbosity { get; set; }

        public event Action<LogEntry> EntryAdded;

        public LogManager(string directory)
        {
            logPath = Path.Combine(directory, "netwatch.log");
            errorPath = Path.Combine(directory, "netwatch-errors.log");
            Verbosity = LogVerbosity.Normal;
        }

        public string LogPath { get { return logPath; } }
        public string ErrorPath { get { return errorPath; } }

        public void SetVerbosity(string value)
        {
            LogVerbosity v;
            if (Enum.TryParse(value, true, out v)) Verbosity = v;
            else Verbosity = LogVerbosity.Normal;
        }

        public List<LogEntry> GetRecent(int count)
        {
            lock (listLock)
            {
                int start = Math.Max(0, recent.Count - count);
                return recent.GetRange(start, recent.Count - start);
            }
        }

        public void ClearDisplay()
        {
            lock (listLock) recent.Clear();
        }

        public void Info(string message) { Log(LogCategory.Info, message); }
        public void Warn(string message) { Log(LogCategory.Warning, message); }
        public void Error(string message) { Log(LogCategory.Error, message); }
        public void Reconnect(string message) { Log(LogCategory.Reconnect, message); }
        public void Network(string message) { Log(LogCategory.Network, message); }

        public void Log(LogCategory category, string message)
        {
            if (category == LogCategory.Network && Verbosity < LogVerbosity.Verbose) return;
            if (category == LogCategory.Info && Verbosity < LogVerbosity.Normal) return;

            LogEntry entry = new LogEntry(DateTime.Now, category, message);
            lock (listLock)
            {
                recent.Add(entry);
                if (recent.Count > MaxRecent) recent.RemoveRange(0, recent.Count - MaxRecent);
            }
            WriteFile(entry);
            Action<LogEntry> handler = EntryAdded;
            if (handler != null) { try { handler(entry); } catch { } }
        }

        private void WriteFile(LogEntry entry)
        {
            try
            {
                lock (fileLock)
                {
                    RotateIfNeeded();
                    File.AppendAllText(logPath, entry + Environment.NewLine, Encoding.UTF8);
                }
            }
            catch { }
        }

        private void RotateIfNeeded()
        {
            try
            {
                FileInfo fi = new FileInfo(logPath);
                if (fi.Exists && fi.Length > maxBytes)
                {
                    string old = Path.Combine(Path.GetDirectoryName(logPath), "netwatch.old.log");
                    if (File.Exists(old)) File.Delete(old);
                    File.Move(logPath, old);
                }
            }
            catch { }
        }

        /// <summary>Необработанные исключения - отдельный файл, чтобы не терять стек.</summary>
        public void LogFatal(string where, Exception ex)
        {
            try
            {
                lock (fileLock)
                {
                    string text = "==== " + DateTime.Now.ToString("yyyy-MM-dd HH:mm:ss") + " [" + where + "] ====" + Environment.NewLine
                        + (ex == null ? "unknown" : ex.ToString()) + Environment.NewLine + Environment.NewLine;
                    File.AppendAllText(errorPath, text, Encoding.UTF8);
                }
            }
            catch { }
            try { Log(LogCategory.Error, "Необработанное исключение: " + (ex == null ? "unknown" : ex.Message)); } catch { }
        }

        public void OpenLogFile()
        {
            try { System.Diagnostics.Process.Start("notepad.exe", logPath); } catch { }
        }

        public string Export(List<LogEntry> entries, string path)
        {
            try
            {
                StringBuilder sb = new StringBuilder();
                sb.AppendLine("time;category;message");
                foreach (LogEntry e in entries)
                    sb.AppendLine(e.Time.ToString("yyyy-MM-dd HH:mm:ss") + ";" + e.CategoryName + ";" + e.Message.Replace(";", ","));
                File.WriteAllText(path, sb.ToString(), Encoding.UTF8);
                return null;
            }
            catch (Exception ex) { return ex.Message; }
        }
    }
}
