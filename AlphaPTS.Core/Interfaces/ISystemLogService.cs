using System;
using System.Collections.Generic;
using System.Threading.Tasks;
using AlphaPTS.Logging;

namespace AlphaPTS.Interfaces
{
    /// <summary>
    /// Service for managing system activity logs
    /// </summary>
    public interface ISystemLogService
    {
        /// <summary>
        /// Log a system event
        /// </summary>
        /// <param name="entry">Log entry to record</param>
        /// <returns>Task representing async operation</returns>
        Task LogEventAsync(SystemLogEntry entry);

        /// <summary>
        /// Log a user action
        /// </summary>
        /// <param name="userId">ID of the user performing the action</param>
        /// <param name="username">Username of the user</param>
        /// <param name="eventType">Type of event</param>
        /// <param name="action">Brief description of action</param>
        /// <param name="details">Detailed information</param>
        /// <param name="severity">Event severity level</param>
        /// <returns>Task representing async operation</returns>
        Task LogUserActionAsync(int userId, string username, LogEventType eventType, 
            string action, string details, LogSeverity severity = LogSeverity.Info);

        /// <summary>
        /// Get logs matching the specified filter
        /// </summary>
        /// <param name="filter">Filter criteria</param>
        /// <returns>List of matching log entries</returns>
        Task<List<SystemLogEntry>> GetLogsAsync(SystemLogFilter filter);

        /// <summary>
        /// Get total count of logs matching the filter
        /// </summary>
        /// <param name="filter">Filter criteria</param>
        /// <returns>Total count</returns>
        Task<int> GetLogCountAsync(SystemLogFilter filter);

        /// <summary>
        /// Delete logs older than specified date
        /// </summary>
        /// <param name="olderThan">Delete logs before this date</param>
        /// <returns>Number of deleted entries</returns>
        Task<int> DeleteOldLogsAsync(DateTime olderThan);

        /// <summary>
        /// Clear all logs (dangerous operation)
        /// </summary>
        /// <returns>Number of deleted entries</returns>
        Task<int> ClearAllLogsAsync();

        /// <summary>
        /// Get audit summary for a specific date range
        /// </summary>
        /// <param name="startDate">Start date</param>
        /// <param name="endDate">End date</param>
        /// <returns>Dictionary with summary statistics</returns>
        Task<Dictionary<string, int>> GetAuditSummaryAsync(DateTime startDate, DateTime endDate);
    }
}
