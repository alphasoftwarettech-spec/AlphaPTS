using System;
using System.Configuration;
using System.IO;

namespace AlphaPTS.Core.Configuration
{
    /// <summary>
    /// Centralized configuration management for AlphaPTS
    /// Reads from App.config and provides strongly-typed access to settings
    /// </summary>
    public static class ConfigurationHelper
    {
        #region Image & Storage Settings
        
        public static string ImageSavePath => 
            ExpandPath(GetSetting("ImageSavePath", Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData), "AlphaPTS", "Images")));
        
        public static bool SavePlateImages => 
            GetBoolSetting("SavePlateImages", true);
        
        public static int MaxImageAgeDays => 
            GetIntSetting("MaxImageAge", 30);
        
        #endregion

        #region Barrier & Automation Settings
        
        public static bool AutoOpenBarrier => 
            GetBoolSetting("AutoOpenBarrier", true);
        
        public static int BarrierOpenDurationSeconds => 
            GetIntSetting("BarrierOpenDuration", 2);
        
        #endregion

        #region License Settings
        
        public static string LicenseApiUrl => 
            GetSetting("LicenseApiUrl", "http://193.111.77.225:5008/api/license");
        
        public static int LicenseHeartbeatIntervalSeconds => 
            GetIntSetting("LicenseHeartbeatInterval", 3600);
        
        #endregion

        #region Database Settings
        
        public static string ConnectionString => 
            GetConnectionString();
        
        public static int DatabaseConnectionTimeoutSeconds => 
            GetIntSetting("DatabaseConnectionTimeout", 15);
        
        public static int DatabaseCommandTimeoutSeconds => 
            GetIntSetting("DatabaseCommandTimeout", 30);
        
        #endregion

        #region Logging Settings
        
        public static string LogFilePath => 
            ExpandPath(GetSetting("LogFilePath", Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData), "AlphaPTS", "Logs")));
        
        public static int LogRetentionDays => 
            GetIntSetting("LogRetentionDays", 7);
        
        public static bool EnableFileLogging => 
            GetBoolSetting("EnableFileLogging", true);
        
        #endregion

        #region UI Settings
        
        public static int CameraRefreshRateMs => 
            GetIntSetting("CameraRefreshRate", 33);  // ~30 FPS
        
        public static int PlateListRefreshRateMs => 
            GetIntSetting("PlateListRefreshRate", 1000);
        
        #endregion

        #region Camera Settings
        
        public static int CameraConnectionTimeoutSeconds => 
            GetIntSetting("CameraConnectionTimeout", 10);
        
        public static int CameraRetryAttempts => 
            GetIntSetting("CameraRetryAttempts", 3);
        
        public static int CameraRetryDelayMs => 
            GetIntSetting("CameraRetryDelay", 1000);
        
        #endregion

        #region Feature Flags
        
        public static bool EnableRemoteLicensing => 
            GetBoolSetting("EnableRemoteLicensing", true);
        
        public static bool EnableOfflineMode => 
            GetBoolSetting("EnableOfflineMode", true);
        
        public static bool EnableKeyboardShortcuts => 
            GetBoolSetting("EnableKeyboardShortcuts", true);
        
        #endregion

        #region Helper Methods
        
        /// <summary>
        /// Get database connection string from config
        /// </summary>
        private static string GetConnectionString()
        {
            try
            {
                var connectionString = ConfigurationManager.ConnectionStrings["AlphaPTS"]?.ConnectionString;
                if (string.IsNullOrEmpty(connectionString))
                {
                    // Fallback to default local connection
                    return "Server=localhost;Database=AlphaDB;Integrated Security=true;";
                }
                return connectionString;
            }
            catch
            {
                return "Server=localhost;Database=AlphaDB;Integrated Security=true;";
            }
        }
        
        /// <summary>
        /// Expand environment variables in path (e.g., {APPDATA})
        /// </summary>
        private static string ExpandPath(string path)
        {
            try
            {
                return Environment.ExpandEnvironmentVariables(path);
            }
            catch
            {
                return path;
            }
        }
        
        /// <summary>
        /// Get string configuration value
        /// </summary>
        private static string GetSetting(string key, string defaultValue = "")
        {
            try
            {
                var setting = ConfigurationManager.AppSettings[key];
                return !string.IsNullOrEmpty(setting) ? setting : defaultValue;
            }
            catch
            {
                return defaultValue;
            }
        }
        
        /// <summary>
        /// Get boolean configuration value
        /// </summary>
        private static bool GetBoolSetting(string key, bool defaultValue = false)
        {
            try
            {
                var setting = ConfigurationManager.AppSettings[key];
                if (string.IsNullOrEmpty(setting))
                    return defaultValue;
                
                if (bool.TryParse(setting, out var result))
                    return result;
                
                // Handle "1"/"0" values
                if (int.TryParse(setting, out var intValue))
                    return intValue != 0;
                
                return defaultValue;
            }
            catch
            {
                return defaultValue;
            }
        }
        
        /// <summary>
        /// Get integer configuration value
        /// </summary>
        private static int GetIntSetting(string key, int defaultValue = 0)
        {
            try
            {
                var setting = ConfigurationManager.AppSettings[key];
                if (string.IsNullOrEmpty(setting))
                    return defaultValue;
                
                if (int.TryParse(setting, out var result))
                    return result;
                
                return defaultValue;
            }
            catch
            {
                return defaultValue;
            }
        }
        
        /// <summary>
        /// Ensure log directory exists
        /// </summary>
        public static void EnsureLogDirectory()
        {
            try
            {
                if (!Directory.Exists(LogFilePath))
                    Directory.CreateDirectory(LogFilePath);
            }
            catch (Exception ex)
            {
                System.Diagnostics.Debug.WriteLine($"[ConfigurationHelper.EnsureLogDirectory] Error: {ex.Message}");
            }
        }
        
        /// <summary>
        /// Ensure image directory exists
        /// </summary>
        public static void EnsureImageDirectory()
        {
            try
            {
                if (!Directory.Exists(ImageSavePath))
                    Directory.CreateDirectory(ImageSavePath);
            }
            catch (Exception ex)
            {
                System.Diagnostics.Debug.WriteLine($"[ConfigurationHelper.EnsureImageDirectory] Error: {ex.Message}");
            }
        }
        
        #endregion
    }
}
