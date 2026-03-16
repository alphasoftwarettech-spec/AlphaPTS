using System;
using System.IO;
using AlphaPTS.Core.Interfaces;

namespace AlphaPTS.Core.Infrastructure
{
    /// <summary>
    /// File-based logger implementation
    /// Thread-safe logging to file with rotation support
    /// </summary>
    public class FileLogger : ILogger
    {
        private readonly string _logDirectory;
        private readonly string _logFilePrefix;
        private readonly LogLevel _minLevel;
        private readonly object _lock = new object();
        private readonly bool _writeToConsole;
        private readonly long _maxFileSizeBytes;
        private readonly int _maxLogFiles;

        [ThreadStatic]
        private static string _correlationId;

        public static string CorrelationId
        {
            get => _correlationId ?? (_correlationId = Guid.NewGuid().ToString("N").Substring(0, 8));
            set => _correlationId = value;
        }

        public FileLogger(
            string logDirectory = null,
            string logFilePrefix = "AlphaPTS",
            LogLevel minLevel = LogLevel.Debug,
            bool writeToConsole = true,
            long maxFileSizeMB = 10,
            int maxLogFiles = 30)
        {
            _logDirectory = logDirectory ?? Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "Logs");
            _logFilePrefix = logFilePrefix;
            _minLevel = minLevel;
            _writeToConsole = writeToConsole;
            _maxFileSizeBytes = maxFileSizeMB * 1024 * 1024;
            _maxLogFiles = maxLogFiles;

            if (!Directory.Exists(_logDirectory))
            {
                Directory.CreateDirectory(_logDirectory);
            }

            CleanupOldLogs();
        }

        private string GetLogFilePath()
        {
            return Path.Combine(_logDirectory, $"{_logFilePrefix}_{DateTime.Now:yyyy-MM-dd}.log");
        }

        private void CleanupOldLogs()
        {
            try
            {
                var logFiles = Directory.GetFiles(_logDirectory, $"{_logFilePrefix}_*.log");
                if (logFiles.Length > _maxLogFiles)
                {
                    Array.Sort(logFiles);
                    for (int i = 0; i < logFiles.Length - _maxLogFiles; i++)
                    {
                        File.Delete(logFiles[i]);
                    }
                }
            }
            catch
            {
            }
        }

        private void RotateLogIfNeeded(string logFilePath)
        {
            try
            {
                if (File.Exists(logFilePath))
                {
                    var fileInfo = new FileInfo(logFilePath);
                    if (fileInfo.Length > _maxFileSizeBytes)
                    {
                        var timestamp = DateTime.Now.ToString("HHmmss");
                        var rotatedPath = logFilePath.Replace(".log", $"_{timestamp}.log");
                        File.Move(logFilePath, rotatedPath);
                    }
                }
            }
            catch
            {
            }
        }

        private void WriteLog(LogLevel level, string message, Exception ex = null)
        {
            if (level < _minLevel) return;

            var timestamp = DateTime.Now.ToString("yyyy-MM-dd HH:mm:ss.fff");
            var levelStr = level.ToString().ToUpper().PadRight(7);
            var correlationId = CorrelationId;
            var logLine = $"[{timestamp}] [{levelStr}] [CID:{correlationId}] {message}";

            if (ex != null)
            {
                logLine += $"\n  Exception: {ex.GetType().Name}: {ex.Message}";
                if (ex.StackTrace != null)
                {
                    logLine += $"\n  StackTrace: {ex.StackTrace}";
                }
                if (ex.InnerException != null)
                {
                    logLine += $"\n  InnerException: {ex.InnerException.GetType().Name}: {ex.InnerException.Message}";
                }
            }

            lock (_lock)
            {
                try
                {
                    var logFilePath = GetLogFilePath();
                    RotateLogIfNeeded(logFilePath);
                    File.AppendAllText(logFilePath, logLine + Environment.NewLine);
                }
                catch
                {
                }
            }

            if (_writeToConsole)
            {
                System.Diagnostics.Debug.WriteLine(logLine);
            }
        }

        public void Debug(string message) => WriteLog(LogLevel.Debug, message);
        public void Debug(string message, params object[] args) => WriteLog(LogLevel.Debug, string.Format(message, args));

        public void Info(string message) => WriteLog(LogLevel.Info, message);
        public void Info(string message, params object[] args) => WriteLog(LogLevel.Info, string.Format(message, args));

        public void Warning(string message) => WriteLog(LogLevel.Warning, message);
        public void Warning(string message, params object[] args) => WriteLog(LogLevel.Warning, string.Format(message, args));

        public void Error(string message) => WriteLog(LogLevel.Error, message);
        public void Error(string message, Exception ex) => WriteLog(LogLevel.Error, message, ex);
        public void Error(string message, params object[] args) => WriteLog(LogLevel.Error, string.Format(message, args));

        public void Fatal(string message) => WriteLog(LogLevel.Fatal, message);
        public void Fatal(string message, Exception ex) => WriteLog(LogLevel.Fatal, message, ex);
    }
    
    /// <summary>
    /// Console/Debug logger for development
    /// </summary>
    public class DebugLogger : ILogger
    {
        private readonly LogLevel _minLevel;
        
        public DebugLogger(LogLevel minLevel = LogLevel.Debug)
        {
            _minLevel = minLevel;
        }
        
        private void WriteLog(LogLevel level, string message, Exception ex = null)
        {
            if (level < _minLevel) return;
            
            var prefix = $"[{level.ToString().ToUpper()}]";
            var fullMessage = ex != null 
                ? $"{prefix} {message} | {ex.GetType().Name}: {ex.Message}" 
                : $"{prefix} {message}";
            
            System.Diagnostics.Debug.WriteLine(fullMessage);
        }
        
        public void Debug(string message) => WriteLog(LogLevel.Debug, message);
        public void Debug(string message, params object[] args) => WriteLog(LogLevel.Debug, string.Format(message, args));
        
        public void Info(string message) => WriteLog(LogLevel.Info, message);
        public void Info(string message, params object[] args) => WriteLog(LogLevel.Info, string.Format(message, args));
        
        public void Warning(string message) => WriteLog(LogLevel.Warning, message);
        public void Warning(string message, params object[] args) => WriteLog(LogLevel.Warning, string.Format(message, args));
        
        public void Error(string message) => WriteLog(LogLevel.Error, message);
        public void Error(string message, Exception ex) => WriteLog(LogLevel.Error, message, ex);
        public void Error(string message, params object[] args) => WriteLog(LogLevel.Error, string.Format(message, args));
        
        public void Fatal(string message) => WriteLog(LogLevel.Fatal, message);
        public void Fatal(string message, Exception ex) => WriteLog(LogLevel.Fatal, message, ex);
    }
}
