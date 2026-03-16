using System;
using System.Collections.Generic;
using System.Threading.Tasks;
using AlphaPTS.Logging;

namespace AlphaPTS.Interfaces
{
    /// <summary>
    /// Data access interface for system activity logs
    /// </summary>
    public interface ISystemLogRepository
    {
        /// <summary>
        /// Insert a new log entry into the database
        /// </summary>
        /// <param name="entry">Log entry to insert</param>
        /// <returns>ID of inserted entry</returns>
        Task<int> InsertAsync(SystemLogEntry entry);

        /// <summary>
        /// Get logs by filter criteria
        /// </summary>
        /// <param name="filter">Filter criteria</param>
        /// <returns>List of matching log entries</returns>
        Task<List<SystemLogEntry>> GetByFilterAsync(SystemLogFilter filter);

        /// <summary>
        /// Get total count of logs matching filter
        /// </summary>
        /// <param name="filter">Filter criteria</param>
        /// <returns>Total count</returns>
        Task<int> GetCountByFilterAsync(SystemLogFilter filter);

        /// <summary>
        /// Get a single log entry by ID
        /// </summary>
        /// <param name="id">Log entry ID</param>
        /// <returns>Log entry or null if not found</returns>
        Task<SystemLogEntry> GetByIdAsync(int id);

        /// <summary>
        /// Delete logs older than specified date
        /// </summary>
        /// <param name="olderThan">Delete entries before this date</param>
        /// <returns>Number of deleted entries</returns>
        Task<int> DeleteOldAsync(DateTime olderThan);

        /// <summary>
        /// Delete all logs
        /// </summary>
        /// <returns>Number of deleted entries</returns>
        Task<int> DeleteAllAsync();

        /// <summary>
        /// Get audit summary statistics
        /// </summary>
        /// <param name="startDate">Start date</param>
        /// <param name="endDate">End date</param>
        /// <returns>Dictionary with counts by event type</returns>
        Task<Dictionary<string, int>> GetAuditSummaryAsync(DateTime startDate, DateTime endDate);
    }
}
