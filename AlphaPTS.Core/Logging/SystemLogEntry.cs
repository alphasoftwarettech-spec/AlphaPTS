using System;

namespace AlphaPTS.Logging
{
    /// <summary>
    /// Represents a single system activity log entry
    /// </summary>
    public class SystemLogEntry
    {
        /// <summary>
        /// Unique identifier for the log entry
        /// </summary>
        public int Id { get; set; }

        /// <summary>
        /// Timestamp when the event occurred
        /// </summary>
        public DateTime EventTime { get; set; }

        /// <summary>
        /// Type of event that occurred
        /// </summary>
        public LogEventType EventType { get; set; }

        /// <summary>
        /// Severity level of the event
        /// </summary>
        public LogSeverity Severity { get; set; }

        /// <summary>
        /// User who performed the action (null for system events)
        /// </summary>
        public string Username { get; set; }

        /// <summary>
        /// User ID who performed the action (null for system events)
        /// </summary>
        public int? UserId { get; set; }

        /// <summary>
        /// Brief description of what happened
        /// </summary>
        public string Action { get; set; }

        /// <summary>
        /// Detailed information about the event
        /// </summary>
        public string Details { get; set; }

        /// <summary>
        /// IP address from where the action was performed
        /// </summary>
        public string IpAddress { get; set; }

        /// <summary>
        /// Machine/Computer name where the action was performed
        /// </summary>
        public string MachineName { get; set; }

        /// <summary>
        /// Related camera ID (if applicable)
        /// </summary>
        public int? CameraId { get; set; }

        /// <summary>
        /// Related camera name (if applicable)
        /// </summary>
        public string CameraName { get; set; }

        /// <summary>
        /// Related plate number (if applicable)
        /// </summary>
        public string PlateNumber { get; set; }

        /// <summary>
        /// Related user ID (if the action affects another user)
        /// </summary>
        public int? TargetUserId { get; set; }

        /// <summary>
        /// Related user name (if the action affects another user)
        /// </summary>
        public string TargetUsername { get; set; }

        /// <summary>
        /// Value before the change (for modifications)
        /// </summary>
        public string BeforeValue { get; set; }

        /// <summary>
        /// Value after the change (for modifications)
        /// </summary>
        public string AfterValue { get; set; }

        /// <summary>
        /// Additional data in JSON format
        /// </summary>
        public string AdditionalData { get; set; }

        /// <summary>
        /// Location name where the action occurred (e.g., "Ana Giriş Kapısı", "Arka Kapı")
        /// </summary>
        public string LocationName { get; set; }
    }
}
