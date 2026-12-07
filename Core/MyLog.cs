using System;
using System.Globalization;
using System.IO;
using System.Text;

namespace RunPass
{
    public static class MyLog
    {
        private static readonly object _lock = new object();
        private static readonly string _logFolderPath;
        public static int _verbosity = 0;

        static MyLog()
        {
            try
            {
                _logFolderPath = @"C:\Micros\Simphony\WebServer\wwwroot\EGateway\Handlers\ExtensionsLog\RunPass";

                if (!Directory.Exists(_logFolderPath))
                {
                    Directory.CreateDirectory(_logFolderPath);
                }
            }
            catch
            {
                _logFolderPath = Path.Combine(Path.GetTempPath(), "SimphonyLogs");
                Directory.CreateDirectory(_logFolderPath);
            }
        }

        public enum LogLevel
        {
            DEBUG,
            INFO,
            WARN,
            ERROR
        }

        public static void UpdateVerbosity(int ver)
        {
            _verbosity = ver;
        }

        public static void PurgeOldLogs(int daysToKeep)
        {
            if (daysToKeep <= 0 || !Directory.Exists(_logFolderPath)) return;

            try
            {
                DateTime cutoff = DateTime.Today.AddDays(-daysToKeep);
                string[] files = Directory.GetFiles(_logFolderPath, "RunPassExt_*.log");

                lock (_lock)
                {
                    foreach (string file in files)
                    {
                        string name = Path.GetFileNameWithoutExtension(file);
                        string datePart = name.Length >= 19 ? name.Substring("RunPassExt_".Length, 8) : string.Empty;

                        DateTime fileDate = DateTime.TryParseExact(
                            datePart,
                            "yyyyMMdd",
                            CultureInfo.InvariantCulture,
                            DateTimeStyles.None,
                            out DateTime parsedDate)
                            ? parsedDate
                            : File.GetLastWriteTime(file).Date;

                        if (fileDate < cutoff)
                        {
                            File.Delete(file);
                        }
                    }
                }
            }
            catch
            {
                // Protezione contro l'interruzione del processo POS in caso di errore I/O
            }
        }

        public static void Info(string message)
        {
            WriteLog(LogLevel.INFO, message);
        }

        public static void Debug(string message)
        {
            if (_verbosity < 3) return;
            WriteLog(LogLevel.DEBUG, message);
        }

        public static void Warn(string message)
        {
            if (_verbosity < 2) return;
            WriteLog(LogLevel.WARN, message);
        }

        public static void Error(string message, Exception ex = null)
        {
            if (_verbosity < 1) return;
            string detailMessage = message;
            if (ex != null)
            {
                detailMessage += $" | Exception: {ex.Message} | StackTrace: {ex.StackTrace}";
            }
            WriteLog(LogLevel.ERROR, detailMessage);
        }

        private static void WriteLog(LogLevel level, string message)
        {
            try
            {
                string fileName = $"RunPassExt_{DateTime.Now:yyyyMMdd}.log";
                string fullPath = Path.Combine(_logFolderPath, fileName);
                string formattedEntry = $"{DateTime.Now:yyyy-MM-dd HH:mm:ss.fff} [{level}] {message}{Environment.NewLine}";

                lock (_lock)
                {
                    using (FileStream fs = new FileStream(fullPath, FileMode.Append, FileAccess.Write, FileShare.ReadWrite))
                    using (StreamWriter writer = new StreamWriter(fs, Encoding.UTF8))
                    {
                        writer.Write(formattedEntry);
                    }
                }
            }
            catch
            {
                // Protezione contro l'interruzione del processo POS in caso di errore I/O
            }
        }
    }
}
