using System;
using System.Collections.Generic;
using System.Data;
using System.Data.SqlClient;
using System.Linq;
using System.Threading.Tasks;
using AlphaPTS.Interfaces;
using AlphaPTS.Logging;
using AlphaPTS.Models;

namespace AlphaPTS.Data.Repositories
{
    /// <summary>
    /// Repository for SystemActivityLog data access
    /// Implements Unit of Work pattern with dependency injection
    /// </summary>
    public class SystemLogRepository : ISystemLogRepository
    {
        private readonly DatabaseHelper _db;

        /// <summary>
        /// Initialize repository with database helper
        /// </summary>
        /// <param name="db">Database helper instance</param>
        public SystemLogRepository(DatabaseHelper db)
        {
            _db = db ?? throw new ArgumentNullException(nameof(db));
        }

        /// <summary>
        /// Insert a new log entry
        /// </summary>
        /// <param name="entry">Log entry to insert</param>
        /// <returns>ID of inserted entry</returns>
        /// <exception cref="ArgumentNullException">Thrown when entry is null</exception>
        /// <exception cref="InvalidOperationException">Thrown on database error</exception>
        public async Task<int> InsertAsync(SystemLogEntry entry)
        {
            if (entry == null)
                throw new ArgumentNullException(nameof(entry));

            try
            {
                // Tablo sütunları: Id, EventTime, Severity, EventType, UserId, Action, Details, IpAddress, CameraId, PlateNumber, LocationName
                var query = @"
                    INSERT INTO [dbo].[SystemActivityLog] 
                    (EventTime, Severity, EventType, UserId, Action, Details, IpAddress, CameraId, PlateNumber, LocationName)
                    VALUES
                    (@EventTime, @Severity, @EventType, @UserId, @Action, @Details, @IpAddress, @CameraId, @PlateNumber, @LocationName);
                    SELECT CAST(SCOPE_IDENTITY() as int)";

                var parameters = new[]
                {
                    new SqlParameter("@EventTime", entry.EventTime),
                    new SqlParameter("@EventType", entry.EventType.ToString()),
                    new SqlParameter("@Severity", entry.Severity.ToString()),
                    new SqlParameter("@UserId", entry.UserId ?? (object)DBNull.Value),
                    new SqlParameter("@Action", entry.Action ?? (object)DBNull.Value),
                    new SqlParameter("@Details", entry.Details ?? (object)DBNull.Value),
                    new SqlParameter("@IpAddress", entry.IpAddress ?? (object)DBNull.Value),
                    new SqlParameter("@CameraId", entry.CameraId ?? (object)DBNull.Value),
                    new SqlParameter("@PlateNumber", entry.PlateNumber ?? (object)DBNull.Value),
                    new SqlParameter("@LocationName", entry.LocationName ?? (object)DBNull.Value)
                };

                var result = _db.ExecuteScalar(query, parameters);
                return Convert.ToInt32(result);
            }
            catch (Exception ex)
            {
                throw new InvalidOperationException("Failed to insert system log entry.", ex);
            }
        }

        /// <summary>
        /// Get logs matching filter criteria with pagination
        /// </summary>
        /// <param name="filter">Filter criteria</param>
        /// <returns>List of matching log entries</returns>
        /// <exception cref="ArgumentNullException">Thrown when filter is null</exception>
        public async Task<List<SystemLogEntry>> GetByFilterAsync(SystemLogFilter filter)
        {
            if (filter == null)
                throw new ArgumentNullException(nameof(filter));

            try
            {
                var query = BuildFilterQuery(filter);
                var parameters = BuildFilterParameters(filter);

                var dt = _db.ExecuteQuery(query, parameters);
                var logs = new List<SystemLogEntry>();

                foreach (DataRow row in dt.Rows)
                {
                    logs.Add(MapRowToEntry(row));
                }

                return logs;
            }
            catch (Exception ex)
            {
                throw new InvalidOperationException("Failed to retrieve system logs.", ex);
            }
        }

        /// <summary>
        /// Get total count of logs matching filter
        /// </summary>
        /// <param name="filter">Filter criteria</param>
        /// <returns>Total count</returns>
        public async Task<int> GetCountByFilterAsync(SystemLogFilter filter)
        {
            if (filter == null)
                throw new ArgumentNullException(nameof(filter));

            try
            {
                var query = BuildCountQuery(filter);
                var parameters = BuildFilterParameters(filter);

                var result = _db.ExecuteScalar(query, parameters);
                return Convert.ToInt32(result ?? 0);
            }
            catch (Exception ex)
            {
                throw new InvalidOperationException("Failed to count system logs.", ex);
            }
        }

        /// <summary>
        /// Get single log entry by ID
        /// </summary>
        /// <param name="id">Log entry ID</param>
        /// <returns>Log entry or null</returns>
        public async Task<SystemLogEntry> GetByIdAsync(int id)
        {
            try
            {
                var query = "SELECT * FROM [dbo].[SystemActivityLog] WHERE Id = @Id";
                var parameter = new SqlParameter("@Id", id);

                var dt = _db.ExecuteQuery(query, parameter);

                if (dt.Rows.Count == 0)
                    return null;

                return MapRowToEntry(dt.Rows[0]);
            }
            catch (Exception ex)
            {
                throw new InvalidOperationException($"Failed to retrieve system log entry with ID {id}.", ex);
            }
        }

        /// <summary>
        /// Delete logs older than specified date
        /// </summary>
        /// <param name="olderThan">Delete entries before this date</param>
        /// <returns>Number of deleted entries</returns>
        public async Task<int> DeleteOldAsync(DateTime olderThan)
        {
            try
            {
                var query = "DELETE FROM [dbo].[SystemActivityLog] WHERE EventTime < @Date";
                var parameter = new SqlParameter("@Date", olderThan);

                return _db.ExecuteNonQuery(query, parameter);
            }
            catch (Exception ex)
            {
                throw new InvalidOperationException("Failed to delete old system logs.", ex);
            }
        }

        /// <summary>
        /// Delete all logs (irreversible operation)
        /// </summary>
        /// <returns>Number of deleted entries</returns>
        public async Task<int> DeleteAllAsync()
        {
            try
            {
                var query = "DELETE FROM [dbo].[SystemActivityLog]";
                return _db.ExecuteNonQuery(query);
            }
            catch (Exception ex)
            {
                throw new InvalidOperationException("Failed to delete all system logs.", ex);
            }
        }

        /// <summary>
        /// Get audit summary by event type
        /// </summary>
        /// <param name="startDate">Start date</param>
        /// <param name="endDate">End date</param>
        /// <returns>Dictionary with counts</returns>
        public async Task<Dictionary<string, int>> GetAuditSummaryAsync(DateTime startDate, DateTime endDate)
        {
            try
            {
                var query = @"
                    SELECT EventType, COUNT(*) as Count
                    FROM [dbo].[SystemActivityLog]
                    WHERE EventTime >= @StartDate AND EventTime <= @EndDate
                    GROUP BY EventType
                    ORDER BY Count DESC";

                var parameters = new[]
                {
                    new SqlParameter("@StartDate", startDate),
                    new SqlParameter("@EndDate", endDate)
                };

                var dt = _db.ExecuteQuery(query, parameters);
                var summary = new Dictionary<string, int>();

                foreach (DataRow row in dt.Rows)
                {
                    summary[row["EventType"].ToString()] = Convert.ToInt32(row["Count"]);
                }

                return summary;
            }
            catch (Exception ex)
            {
                throw new InvalidOperationException("Failed to retrieve audit summary.", ex);
            }
        }

        // ===== HELPER METHODS =====

        private string BuildFilterQuery(SystemLogFilter filter)
        {
            // Tablo sütunları: Id, EventTime, Severity, EventType, UserId, Action, Details, IpAddress, CameraId, PlateNumber, LocationName
            var query = @"
                 SELECT Id, EventTime, Severity, EventType, UserId, Action, Details, IpAddress, CameraId, PlateNumber, LocationName
                 FROM [dbo].[SystemActivityLog]
                 WHERE 1=1";

            if (filter.StartDate.HasValue)
                query += " AND EventTime >= @StartDate";

            if (filter.EndDate.HasValue)
                query += " AND EventTime <= @EndDate";

            if (filter.EventType.HasValue)
                query += " AND EventType = @EventType";

            if (filter.Severity.HasValue)
                query += " AND Severity = @Severity";

            if (filter.UserId.HasValue)
                query += " AND UserId = @UserId";

            if (filter.CameraId.HasValue)
                query += " AND CameraId = @CameraId";

            if (!string.IsNullOrWhiteSpace(filter.PlateNumber))
                query += " AND PlateNumber LIKE @PlateNumber";

            if (!string.IsNullOrWhiteSpace(filter.SearchText))
                query += " AND (Action LIKE @SearchText OR Details LIKE @SearchText)";

            query += " ORDER BY EventTime DESC";
            query += $" OFFSET {filter.PageNumber * filter.PageSize} ROWS FETCH NEXT {filter.PageSize} ROWS ONLY";

            return query;
        }

        private string BuildCountQuery(SystemLogFilter filter)
        {
            var query = @"
                SELECT COUNT(*) FROM [dbo].[SystemActivityLog]
                WHERE 1=1";

            if (filter.StartDate.HasValue)
                query += " AND EventTime >= @StartDate";

            if (filter.EndDate.HasValue)
                query += " AND EventTime <= @EndDate";

            if (filter.EventType.HasValue)
                query += " AND EventType = @EventType";

            if (filter.Severity.HasValue)
                query += " AND Severity = @Severity";

            if (filter.UserId.HasValue)
                query += " AND UserId = @UserId";

            if (filter.CameraId.HasValue)
                query += " AND CameraId = @CameraId";

            if (!string.IsNullOrWhiteSpace(filter.PlateNumber))
                query += " AND PlateNumber LIKE @PlateNumber";

            if (!string.IsNullOrWhiteSpace(filter.SearchText))
                query += " AND (Action LIKE @SearchText OR Details LIKE @SearchText)";

            return query;
        }

        private SqlParameter[] BuildFilterParameters(SystemLogFilter filter)
        {
            var parameters = new List<SqlParameter>();

            if (filter.StartDate.HasValue)
                parameters.Add(new SqlParameter("@StartDate", filter.StartDate.Value));

            if (filter.EndDate.HasValue)
                parameters.Add(new SqlParameter("@EndDate", filter.EndDate.Value.AddDays(1)));

            if (filter.EventType.HasValue)
                parameters.Add(new SqlParameter("@EventType", filter.EventType.Value.ToString()));

            if (filter.Severity.HasValue)
                parameters.Add(new SqlParameter("@Severity", filter.Severity.Value.ToString()));

            if (filter.UserId.HasValue)
                parameters.Add(new SqlParameter("@UserId", filter.UserId.Value));

            if (filter.CameraId.HasValue)
                parameters.Add(new SqlParameter("@CameraId", filter.CameraId.Value));

            if (!string.IsNullOrWhiteSpace(filter.PlateNumber))
                parameters.Add(new SqlParameter("@PlateNumber", $"%{filter.PlateNumber}%"));

            if (!string.IsNullOrWhiteSpace(filter.SearchText))
                parameters.Add(new SqlParameter("@SearchText", $"%{filter.SearchText}%"));

            return parameters.ToArray();
        }

        private SystemLogEntry MapRowToEntry(DataRow row)
        {
            // Tablo sütunları: Id, LogTime, LogLevel, LogType, UserId, Action, Details, IpAddress, CameraId, PlateNumber, LocationName
            var entry = new SystemLogEntry
            {
                Id = Convert.ToInt32(row["Id"]),
                EventTime = Convert.ToDateTime(row["EventTime"]),
                Action = row["Action"] == DBNull.Value ? null : row["Action"].ToString(),
                Details = row["Details"] == DBNull.Value ? null : row["Details"].ToString(),
                IpAddress = row["IpAddress"] == DBNull.Value ? null : row["IpAddress"].ToString(),
                UserId = row["UserId"] == DBNull.Value ? null : (int?)Convert.ToInt32(row["UserId"]),
                CameraId = row["CameraId"] == DBNull.Value ? null : (int?)Convert.ToInt32(row["CameraId"]),
                PlateNumber = row["PlateNumber"] == DBNull.Value ? null : row["PlateNumber"].ToString(),
                LocationName = row["LocationName"] == DBNull.Value ? null : row["LocationName"].ToString()
            };

            // EventType mapping
            if (row["EventType"] != DBNull.Value)
            {
                if (Enum.TryParse<LogEventType>(row["EventType"].ToString(), out var eventType))
                    entry.EventType = eventType;
                else
                    entry.EventType = LogEventType.Other;
            }

            // Severity mapping
            if (row["Severity"] != DBNull.Value)
            {
                if (Enum.TryParse<LogSeverity>(row["Severity"].ToString(), out var severity))
                    entry.Severity = severity;
                else
                    entry.Severity = LogSeverity.Info;
            }

            return entry;
        }
    }
}
