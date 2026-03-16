using System;

namespace AlphaPTS.Core.Constants
{
    /// <summary>
    /// Central location for all magic numbers and constants
    /// </summary>
    public static class ApplicationConstants
    {
        #region UI Sizing Constants
        
        /// <summary>
        /// Default form width
        /// </summary>
        public const int DefaultFormWidth = 1024;
        
        /// <summary>
        /// Default form height
        /// </summary>
        public const int DefaultFormHeight = 768;
        
        /// <summary>
        /// Camera panel default width
        /// </summary>
        public const int CameraPanelWidth = 577;
        
        /// <summary>
        /// Vehicle image panel width
        /// </summary>
        public const int VehicleImagePanelWidth = 193;
        
        /// <summary>
        /// Responsive grid total width percentage
        /// </summary>
        public const double ResponsiveGridWidthPercent = 0.90;
        
        /// <summary>
        /// Single camera panel height
        /// </summary>
        public const int SingleCameraPanelHeight = 270;
        
        /// <summary>
        /// Camera grid panel height divisor (for responsive layout)
        /// </summary>
        public const int CameraGridHeightDivisor = 600;
        
        /// <summary>
        /// Default row height per camera
        /// </summary>
        public const int DefaultRowHeightPerCamera = 135;
        
        #endregion

        #region Camera & Streaming Constants
        
        /// <summary>
        /// Camera video frame rate (FPS)
        /// </summary>
        public const int CameraFrameRate = 30;
        
        /// <summary>
        /// Camera image update interval (milliseconds)
        /// </summary>
        public const int CameraImageUpdateIntervalMs = 33;
        
        /// <summary>
        /// Maximum cameras for 1x1 layout
        /// </summary>
        public const int MaxCamerasFor1x1Layout = 2;
        
        /// <summary>
        /// Maximum cameras for 1x2 layout
        /// </summary>
        public const int MaxCamerasFor1x2Layout = 3;
        
        /// <summary>
        /// Minimum camera sleep interval (milliseconds)
        /// </summary>
        public const int CameraSleepIntervalMs = 50;
        
        #endregion

        #region Image & Path Constants
        
        /// <summary>
        /// Image extension filter for dialogs
        /// </summary>
        public const string ImageExtensionFilter = "Image Files|*.jpg;*.jpeg;*.png;*.bmp|All Files|*.*";
        
        /// <summary>
        /// Excel file extension filter for import
        /// </summary>
        public const string ExcelFileFilter = "Excel Files|*.xlsx;*.xls;*.csv;*.txt|All Files|*.*";
        
        /// <summary>
        /// Image viewer placeholder size
        /// </summary>
        public const int ImageViewerSize = 800;
        
        #endregion

        #region Database Constants
        
        /// <summary>
        /// Database command timeout (seconds)
        /// </summary>
        public const int DatabaseCommandTimeoutSeconds = 30;
        
        /// <summary>
        /// Database connection timeout (seconds)
        /// </summary>
        public const int DatabaseConnectionTimeoutSeconds = 15;
        
        /// <summary>
        /// Batch size for database operations
        /// </summary>
        public const int DatabaseBatchSize = 100;
        
        /// <summary>
        /// Query records limit (Excel import, etc)
        /// </summary>
        public const int MaxRecordsPerQuery = 10000;
        
        #endregion

        #region Parking & Capacity Constants
        
        /// <summary>
        /// Default parking capacity limit
        /// </summary>
        public const int DefaultParkingCapacity = 100;
        
        /// <summary>
        /// Low capacity warning threshold (percentage)
        /// </summary>
        public const int LowCapacityWarningPercent = 10;
        
        /// <summary>
        /// Capacity history days to keep
        /// </summary>
        public const int CapacityHistoryDays = 30;
        
        #endregion

        #region License & Security Constants
        
        /// <summary>
        /// License API timeout (seconds)
        /// </summary>
        public const int LicenseApiTimeoutSeconds = 10;
        
        /// <summary>
        /// License heartbeat interval (seconds)
        /// </summary>
        public const int LicenseHeartbeatIntervalSeconds = 3600;  // 1 hour
        
        /// <summary>
        /// Password hash iterations
        /// </summary>
        public const int PasswordHashIterations = 10000;
        
        /// <summary>
        /// Minimum password length
        /// </summary>
        public const int MinimumPasswordLength = 6;
        
        #endregion

        #region UI Behavior Constants
        
        /// <summary>
        /// Form padding (pixels)
        /// </summary>
        public const int FormPadding = 10;
        
        /// <summary>
        /// Control spacing (pixels)
        /// </summary>
        public const int ControlSpacing = 5;
        
        /// <summary>
        /// Message box timeout (milliseconds)
        /// </summary>
        public const int MessageBoxTimeoutMs = 5000;
        
        /// <summary>
        /// Auto-close form delay (milliseconds)
        /// </summary>
        public const int AutoCloseDelayMs = 3000;
        
        #endregion

        #region Logging Constants
        
        /// <summary>
        /// Max log file size (MB) before rotation
        /// </summary>
        public const int MaxLogFileSizeMB = 10;
        
        /// <summary>
        /// Log retention days
        /// </summary>
        public const int LogRetentionDays = 7;
        
        #endregion

        #region HTTP & Network Constants
        
        /// <summary>
        /// HTTP request timeout (milliseconds)
        /// </summary>
        public const int HttpRequestTimeoutMs = 15000;
        
        /// <summary>
        /// Network retry attempts
        /// </summary>
        public const int NetworkRetryAttempts = 3;
        
        /// <summary>
        /// Retry delay between attempts (milliseconds)
        /// </summary>
        public const int RetryDelayMs = 1000;
        
        #endregion

        #region Validation Constants
        
        /// <summary>
        /// Maximum plate number length
        /// </summary>
        public const int MaxPlateNumberLength = 12;
        
        /// <summary>
        /// Minimum plate number length
        /// </summary>
        public const int MinPlateNumberLength = 5;
        
        /// <summary>
        /// Maximum vehicle owner name length
        /// </summary>
        public const int MaxOwnerNameLength = 100;
        
        /// <summary>
        /// Maximum notes field length
        /// </summary>
        public const int MaxNotesLength = 500;
        
        #endregion

        #region Performance Constants
        
        /// <summary>
        /// Cache expiration time (minutes)
        /// </summary>
        public const int CacheExpirationMinutes = 60;
        
        /// <summary>
        /// High performance threshold (events per second)
        /// </summary>
        public const int HighPerformanceThreshold = 100;
        
        /// <summary>
        /// Memory check interval (seconds)
        /// </summary>
        public const int MemoryCheckIntervalSeconds = 60;
        
        #endregion
    }
}
