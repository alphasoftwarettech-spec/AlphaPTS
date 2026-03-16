using System;

namespace AlphaPTS.Logging
{
    /// <summary>
    /// Filter criteria for system log queries
    /// </summary>
    public class SystemLogFilter
    {
        /// <summary>
        /// Start date for log entries (inclusive)
        /// </summary>
        public DateTime? StartDate { get; set; }

        /// <summary>
        /// End date for log entries (inclusive)
        /// </summary>
        public DateTime? EndDate { get; set; }

        /// <summary>
        /// Filter by event type
        /// </summary>
        public LogEventType? EventType { get; set; }

        /// <summary>
        /// Filter by severity level
        /// </summary>
        public LogSeverity? Severity { get; set; }

        /// <summary>
        /// Filter by username
        /// </summary>
        public string Username { get; set; }

        /// <summary>
        /// Filter by user ID
        /// </summary>
        public int? UserId { get; set; }

        /// <summary>
        /// Filter by camera ID
        /// </summary>
        public int? CameraId { get; set; }

        /// <summary>
        /// Filter by plate number
        /// </summary>
        public string PlateNumber { get; set; }

        /// <summary>
        /// Free text search in Action/Details
        /// </summary>
        public string SearchText { get; set; }

        /// <summary>
        /// Maximum number of records to return
        /// </summary>
        public int PageSize { get; set; } = 100;

        /// <summary>
        /// Page number for pagination (0-based)
        /// </summary>
        public int PageNumber { get; set; } = 0;

        /// <summary>
        /// Default filter: last 30 days, all severity, all types
        /// </summary>
        public SystemLogFilter()
        {
            StartDate = DateTime.Now.AddDays(-30);
            EndDate = DateTime.Now;
        }
    }
}
