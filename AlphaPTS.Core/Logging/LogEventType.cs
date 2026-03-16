namespace AlphaPTS.Logging
{
    /// <summary>
    /// System activity log event types
    /// </summary>
    public enum LogEventType
    {
        // User Management
        UserLogin,
        UserLogout,
        UserCreated,
        UserDeleted,
        UserModified,
        PasswordChanged,
        PermissionChanged,

        // Camera Management
        CameraAdded,
        CameraDeleted,
        CameraModified,
        CameraConnected,
        CameraDisconnected,

        // Plate Management
        PlateAdded,
        PlateDeleted,
        PlateModified,
        PlateBlacklisted,

        // Access Groups
        AccessGroupCreated,
        AccessGroupDeleted,
        AccessGroupModified,

        // Reports
        ReportGenerated,
        ReportExported,
        ReportDownloaded,

        // System
        SystemStartup,
        SystemShutdown,
        SettingsChanged,
        ConfigurationModified,

        // Camera Triggers
        ManualTrigger,
        AutomaticTrigger,

        // License
        LicenseActivated,
        LicenseDeactivated,
        LicenseExpired,

        // Security
        UnauthorizedAccessAttempt,
        DataAccessLog,

        // Other
        Other
    }
}
