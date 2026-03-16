using System;
using System.IO;
using System.Text;

namespace AlphaPTS.License
{
    /// <summary>
    /// Lisans sistemi için logging altyapısı
    /// Logs: %AppData%\AlphaPTS\Logs\License.log
    /// </summary>
    public static class LicenseLogger
    {
        private static readonly string LogDirectory = Path.Combine(
            Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData),
            "AlphaPTS",
            "Logs"
        );

        private static readonly string LogFilePath = Path.Combine(LogDirectory, "License.log");
        private static readonly object LockObject = new object();

        static LicenseLogger()
        {
            try
            {
                if (!Directory.Exists(LogDirectory))
                {
                    Directory.CreateDirectory(LogDirectory);
                }
            }
            catch (IOException ex)
            {
                System.Diagnostics.Debug.WriteLine($"[LICENSE_ERROR] Log directory creation failed - I/O error: {ex.Message}");
            }
            catch (UnauthorizedAccessException ex)
            {
                System.Diagnostics.Debug.WriteLine($"[LICENSE_ERROR] Log directory creation failed - Access denied: {ex.Message}");
            }
            catch (Exception ex)
            {
                System.Diagnostics.Debug.WriteLine($"[LICENSE_ERROR] Log directory creation failed - Unexpected error: {ex.Message}");
            }
        }

        /// <summary>
        /// Info seviyesinde log yaz
        /// </summary>
        public static void LogInfo(string message)
        {
            WriteLog("INFO", message);
        }

        /// <summary>
        /// Warning seviyesinde log yaz
        /// </summary>
        public static void LogWarning(string message)
        {
            WriteLog("WARN", message);
        }

        /// <summary>
        /// Error seviyesinde log yaz
        /// </summary>
        public static void LogError(string message, Exception ex = null)
        {
            string fullMessage = ex != null 
                ? $"{message}\n{ex.GetType().Name}: {ex.Message}\n{ex.StackTrace}"
                : message;
            WriteLog("ERROR", fullMessage);
        }

        /// <summary>
        /// Debug seviyesinde log yaz
        /// </summary>
        public static void LogDebug(string message)
        {
            WriteLog("DEBUG", message);
        }

        /// <summary>
        /// Lisans ile ilgili özel event'i log et
        /// </summary>
        public static void LogLicenseEvent(string eventType, string details)
        {
            WriteLog($"LICENSE_{eventType}", details);
        }

        private static void WriteLog(string level, string message)
        {
            lock (LockObject)
            {
                try
                {
                    string timestamp = DateTime.Now.ToString("yyyy-MM-dd HH:mm:ss.fff");
                    string logLine = $"[{timestamp}] [{level}] {message}";

                    // File'a yaz
                    File.AppendAllText(LogFilePath, logLine + Environment.NewLine, Encoding.UTF8);

                    // Debug output'a da yaz
                    System.Diagnostics.Debug.WriteLine(logLine);

                    // Dosya boyutu 10MB'ı geçerse rotate et
                    RotateLogIfNeeded();
                }
                catch (IOException ex)
                {
                    System.Diagnostics.Debug.WriteLine($"[LICENSE_ERROR] Logging failed - File I/O error: {ex.Message}");
                }
                catch (UnauthorizedAccessException ex)
                {
                    System.Diagnostics.Debug.WriteLine($"[LICENSE_ERROR] Logging failed - Access denied: {ex.Message}");
                }
                catch (Exception ex)
                {
                    System.Diagnostics.Debug.WriteLine($"[LICENSE_ERROR] Logging failed - Unexpected error: {ex.Message}");
                }
            }
        }

        private static void RotateLogIfNeeded()
        {
            try
            {
                if (File.Exists(LogFilePath))
                {
                    FileInfo fileInfo = new FileInfo(LogFilePath);
                    if (fileInfo.Length > 10 * 1024 * 1024) // 10MB
                    {
                        string backupPath = Path.Combine(
                            LogDirectory,
                            $"License_{DateTime.Now:yyyyMMdd_HHmmss}.log"
                        );
                        File.Move(LogFilePath, backupPath);
                    }
                }
            }
            catch (IOException ex)
            {
                System.Diagnostics.Debug.WriteLine($"[LICENSE_ERROR] Log rotation failed - File I/O error: {ex.Message}");
            }
            catch (UnauthorizedAccessException ex)
            {
                System.Diagnostics.Debug.WriteLine($"[LICENSE_ERROR] Log rotation failed - Access denied: {ex.Message}");
            }
            catch (Exception ex)
            {
                System.Diagnostics.Debug.WriteLine($"[LICENSE_ERROR] Log rotation failed - Unexpected error: {ex.Message}");
            }
        }

        /// <summary>
        /// Tüm log'ları temizle
        /// </summary>
        public static void ClearLogs()
        {
            lock (LockObject)
            {
                try
                {
                    if (File.Exists(LogFilePath))
                    {
                        File.Delete(LogFilePath);
                    }
                    LogInfo("Logs cleared");
                }
                catch (IOException ex)
                {
                    System.Diagnostics.Debug.WriteLine($"[LICENSE_ERROR] Clear logs failed - File I/O error: {ex.Message}");
                }
                catch (UnauthorizedAccessException ex)
                {
                    System.Diagnostics.Debug.WriteLine($"[LICENSE_ERROR] Clear logs failed - Access denied: {ex.Message}");
                }
                catch (Exception ex)
                {
                    System.Diagnostics.Debug.WriteLine($"[LICENSE_ERROR] Clear logs failed - Unexpected error: {ex.Message}");
                }
            }
        }

        /// <summary>
        /// Son N satırı oku (UI'de göstermek için)
        /// </summary>
        public static string GetRecentLogs(int lineCount = 100)
        {
            try
            {
                if (!File.Exists(LogFilePath))
                    return "No logs available";

                var lines = File.ReadAllLines(LogFilePath);
                int startIndex = Math.Max(0, lines.Length - lineCount);
                
                StringBuilder sb = new StringBuilder();
                for (int i = startIndex; i < lines.Length; i++)
                {
                    sb.AppendLine(lines[i]);
                }

                return sb.ToString();
            }
            catch (FileNotFoundException ex)
            {
                return $"Log file not found: {ex.Message}";
            }
            catch (IOException ex)
            {
                return $"Error reading logs - File I/O error: {ex.Message}";
            }
            catch (UnauthorizedAccessException ex)
            {
                return $"Error reading logs - Access denied: {ex.Message}";
            }
            catch (Exception ex)
            {
                return $"Error reading logs - Unexpected error: {ex.Message}";
            }
        }
    }
}
