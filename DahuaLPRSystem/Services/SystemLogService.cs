using System;
using System.Collections.Generic;
using System.Net;
using System.Threading.Tasks;
using AlphaPTS.Interfaces;
using AlphaPTS.Logging;

namespace AlphaPTS.Services
{
    /// <summary>
    /// Service for managing system activity logs
    /// Implements business logic for logging and retrieving system events
    /// </summary>
    public class SystemLogService : ISystemLogService
    {
        private readonly ISystemLogRepository _repository;

        /// <summary>
        /// Initialize service with repository
        /// </summary>
        /// <param name="repository">System log repository</param>
        /// <exception cref="ArgumentNullException">Thrown when repository is null</exception>
        public SystemLogService(ISystemLogRepository repository)
        {
            _repository = repository ?? throw new ArgumentNullException(nameof(repository));
        }

        /// <summary>
        /// Log a system event with complete details
        /// </summary>
        /// <param name="entry">Log entry to record</param>
        /// <exception cref="ArgumentNullException">Thrown when entry is null</exception>
        public async Task LogEventAsync(SystemLogEntry entry)
        {
            if (entry == null)
                throw new ArgumentNullException(nameof(entry));

            // Set defaults if not provided
            if (entry.EventTime == default(DateTime))
                entry.EventTime = DateTime.Now;

            if (string.IsNullOrWhiteSpace(entry.MachineName))
                entry.MachineName = Environment.MachineName;

            if (string.IsNullOrWhiteSpace(entry.IpAddress))
                entry.IpAddress = GetLocalIpAddress();

            try
            {
                await _repository.InsertAsync(entry);
            }
            catch (Exception ex)
            {
                // Log to debug output but don't throw to prevent cascading failures
                System.Diagnostics.Debug.WriteLine($"[SystemLogService] Failed to log event: {ex.Message}");
            }
        }

        /// <summary>
        /// Log a user action with minimal parameters
        /// </summary>
        /// <param name="userId">User ID</param>
        /// <param name="username">Username</param>
        /// <param name="eventType">Event type</param>
        /// <param name="action">Action description</param>
        /// <param name="details">Detailed information</param>
        /// <param name="severity">Event severity</param>
        public async Task LogUserActionAsync(int userId, string username, LogEventType eventType, 
            string action, string details, LogSeverity severity = LogSeverity.Info)
        {
            var entry = new SystemLogEntry
            {
                EventTime = DateTime.Now,
                EventType = eventType,
                Severity = severity,
                UserId = userId,
                Username = username,
                Action = action,
                Details = details,
                MachineName = Environment.MachineName,
                IpAddress = GetLocalIpAddress()
            };

            await LogEventAsync(entry);
        }

        /// <summary>
        /// Get logs matching filter criteria
        /// </summary>
        /// <param name="filter">Filter criteria</param>
        /// <returns>List of matching log entries</returns>
        public async Task<List<SystemLogEntry>> GetLogsAsync(SystemLogFilter filter)
        {
            if (filter == null)
                throw new ArgumentNullException(nameof(filter));

            return await _repository.GetByFilterAsync(filter);
        }

        /// <summary>
        /// Get total count of logs matching filter
        /// </summary>
        /// <param name="filter">Filter criteria</param>
        /// <returns>Total count</returns>
        public async Task<int> GetLogCountAsync(SystemLogFilter filter)
        {
            if (filter == null)
                throw new ArgumentNullException(nameof(filter));

            return await _repository.GetCountByFilterAsync(filter);
        }

        /// <summary>
        /// Delete logs older than specified date
        /// </summary>
        /// <param name="olderThan">Cutoff date</param>
        /// <returns>Number of deleted entries</returns>
        public async Task<int> DeleteOldLogsAsync(DateTime olderThan)
        {
            return await _repository.DeleteOldAsync(olderThan);
        }

        /// <summary>
        /// Clear all logs (dangerous operation - requires confirmation)
        /// </summary>
        /// <returns>Number of deleted entries</returns>
        public async Task<int> ClearAllLogsAsync()
        {
            return await _repository.DeleteAllAsync();
        }

        /// <summary>
        /// Get audit summary for date range
        /// </summary>
        /// <param name="startDate">Start date</param>
        /// <param name="endDate">End date</param>
        /// <returns>Dictionary with counts by event type</returns>
        public async Task<Dictionary<string, int>> GetAuditSummaryAsync(DateTime startDate, DateTime endDate)
        {
            return await _repository.GetAuditSummaryAsync(startDate, endDate);
        }

        // ===== HELPER METHODS =====

        /// <summary>
        /// Get local IP address for logging
        /// </summary>
        /// <returns>IP address or empty string if not found</returns>
        private string GetLocalIpAddress()
        {
            try
            {
                var host = Dns.GetHostEntry(Dns.GetHostName());
                foreach (var ip in host.AddressList)
                {
                    if (ip.AddressFamily == System.Net.Sockets.AddressFamily.InterNetwork)
                    {
                        return ip.ToString();
                    }
                }
            }
            catch
            {
                // Silent fail, IP logging is not critical
            }
            return string.Empty;
        }
    }
}
