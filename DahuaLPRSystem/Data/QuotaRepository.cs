using System;
using System.Collections.Generic;
using System.Data;
using System.Data.SqlClient;
using AlphaPTS.Models;
using AlphaPTS.Services;

namespace AlphaPTS.Data
{
    public class QuotaRepository
    {
        private readonly DatabaseHelper _db;

        public QuotaRepository(DatabaseHelper db)
        {
            _db = db;
        }

        public Quota GetActiveQuota(int plateId)
        {
            var query = @"
                SELECT Id, PlateId, QuotaType, MaxEntries, CurrentEntries, ResetDate, IsActive, CreatedDate
                FROM Quotas
                WHERE PlateId = @PlateId AND IsActive = 1";

            var parameters = new[] { new SqlParameter("@PlateId", plateId) };

            return _db.ExecuteReader(query, reader => new Quota
            {
                Id = reader.GetInt32(0),
                PlateId = reader.GetInt32(1),
                QuotaType = reader.GetString(2),
                MaxEntries = reader.GetInt32(3),
                CurrentEntries = reader.GetInt32(4),
                ResetDate = reader.GetDateTime(5),
                IsActive = reader.GetBoolean(6),
                CreatedDate = reader.GetDateTime(7)
            }, parameters);
        }

        public void IncrementUsage(int quotaId)
        {
            var query = @"
                UPDATE Quotas
                SET CurrentEntries = CurrentEntries + 1
                WHERE Id = @Id";

            _db.ExecuteNonQuery(query, new SqlParameter("@Id", quotaId));
        }

        public void ResetQuota(int quotaId)
        {
            var query = @"
                UPDATE Quotas
                SET CurrentEntries = 0,
                    ResetDate = CASE 
                        WHEN QuotaType = 'Daily' THEN DATEADD(DAY, 1, GETDATE())
                        WHEN QuotaType = 'Weekly' THEN DATEADD(WEEK, 1, GETDATE())
                        WHEN QuotaType = 'Monthly' THEN DATEADD(MONTH, 1, GETDATE())
                        ELSE ResetDate
                    END
                WHERE Id = @Id";

            _db.ExecuteNonQuery(query, new SqlParameter("@Id", quotaId));
        }

        public List<Quota> GetExpiredQuotas()
        {
            var query = @"
                SELECT Id, PlateId, QuotaType, MaxEntries, CurrentEntries, ResetDate, IsActive, CreatedDate
                FROM Quotas
                WHERE IsActive = 1 AND ResetDate < GETDATE()";

            var quotas = new List<Quota>();
            var dt = _db.ExecuteQuery(query);

            foreach (DataRow row in dt.Rows)
            {
                quotas.Add(new Quota
                {
                    Id = Convert.ToInt32(row["Id"]),
                    PlateId = Convert.ToInt32(row["PlateId"]),
                    QuotaType = row["QuotaType"].ToString(),
                    MaxEntries = Convert.ToInt32(row["MaxEntries"]),
                    CurrentEntries = Convert.ToInt32(row["CurrentEntries"]),
                    ResetDate = Convert.ToDateTime(row["ResetDate"]),
                    IsActive = Convert.ToBoolean(row["IsActive"]),
                    CreatedDate = Convert.ToDateTime(row["CreatedDate"])
                });
            }

            return quotas;
        }

        public void Add(Quota quota)
        {
            var query = @"
                INSERT INTO Quotas (PlateId, QuotaType, MaxEntries, CurrentEntries, ResetDate, IsActive)
                VALUES (@PlateId, @QuotaType, @MaxEntries, @CurrentEntries, @ResetDate, @IsActive)";

            var parameters = new[]
            {
                new SqlParameter("@PlateId", quota.PlateId),
                new SqlParameter("@QuotaType", quota.QuotaType),
                new SqlParameter("@MaxEntries", quota.MaxEntries),
                new SqlParameter("@CurrentEntries", quota.CurrentEntries),
                new SqlParameter("@ResetDate", quota.ResetDate),
                new SqlParameter("@IsActive", quota.IsActive)
            };

            _db.ExecuteNonQuery(query, parameters);
        }

        public void Update(Quota quota)
        {
            var query = @"
                UPDATE Quotas
                SET QuotaType = @QuotaType,
                    MaxEntries = @MaxEntries,
                    CurrentEntries = @CurrentEntries,
                    ResetDate = @ResetDate,
                    IsActive = @IsActive
                WHERE Id = @Id";

            var parameters = new[]
            {
                new SqlParameter("@Id", quota.Id),
                new SqlParameter("@QuotaType", quota.QuotaType),
                new SqlParameter("@MaxEntries", quota.MaxEntries),
                new SqlParameter("@CurrentEntries", quota.CurrentEntries),
                new SqlParameter("@ResetDate", quota.ResetDate),
                new SqlParameter("@IsActive", quota.IsActive)
            };

            _db.ExecuteNonQuery(query, parameters);
        }
    }
}
