using System;
using System.Collections.Generic;
using System.Data;
using System.Data.SqlClient;
using System.IO;
using AlphaPTS.Models;
using AlphaPTS.Services;

namespace AlphaPTS.Data
{
    public class AccessLogRepository
    {
        private readonly DatabaseHelper _db;

        public AccessLogRepository(DatabaseHelper db)
        {
            _db = db;
        }

        public void Add(AccessLog log)
        {
            try
            {
                string logPath = Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "db_insert.log");
                string logMsg = $"[{DateTime.Now:yyyy-MM-dd HH:mm:ss.fff}] ADD CALLED - Plate={log.PlateNumber}, EventType={log.EventType}, PlateImagePath={log.PlateImagePath}\n";
                File.AppendAllText(logPath, logMsg);

                var query = @"
                    INSERT INTO TabloGecis 
                    (Plaka, EventType, Tarihsaat, Kameraid, PlateImagePath, VehicleImagePath,
                     VehicleColor, VehicleType, Aciklama, Yon, islemok, OwnerName, CameraLocation, AboneID)
                    VALUES 
                    (@PlateNumber, @EventType, @EventTime, @CameraChannel, @PlateImagePath, @VehicleImagePath,
                     @VehicleColor, @VehicleType, @Notes, @Direction, @IsProcessed, @OwnerName, @CameraLocation, @SubscriberId)";

                // ✅ Abone kontrolü: Plakanın TabloAbone'de kaydı var mı?
                int? subscriberId = null;
                if (!string.IsNullOrEmpty(log.PlateNumber))
                {
                    var checkQuery = "SELECT TOP 1 ID FROM TabloAbone WHERE UPPER(Plaka) = UPPER(@PlateNumber) AND Aktif = 1";
                    var parameters2 = new[] { new SqlParameter("@PlateNumber", log.PlateNumber) };
                    var dt = _db.ExecuteQuery(checkQuery, parameters2);
                    if (dt != null && dt.Rows.Count > 0)
                    {
                        subscriberId = Convert.ToInt32(dt.Rows[0]["ID"]);
                    }
                }

                // ✅ Yon'u normalize et: Entry/Exit → Giriş/Çıkış
                string eventType = log.EventType ?? "";
                string normalizedYon;
                if (eventType.Equals("Entry", StringComparison.OrdinalIgnoreCase) || eventType.Equals("Giriş", StringComparison.OrdinalIgnoreCase))
                    normalizedYon = "Giriş";
                else if (eventType.Equals("Exit", StringComparison.OrdinalIgnoreCase) || eventType.Equals("Çıkış", StringComparison.OrdinalIgnoreCase))
                    normalizedYon = "Çıkış";
                else
                    normalizedYon = eventType;

                // ✅ CameraChannel=0 ise FK hatası olur (TabloKamera'da ID=0 yok)
                // Geçerli bir kamera ID'si bul veya NULL yap
                object cameraChannelParam;
                if (log.CameraChannel > 0)
                {
                    cameraChannelParam = log.CameraChannel;
                }
                else
                {
                    // TabloKamera'da ilk aktif kamerayı bul, yoksa NULL
                    try
                    {
                        var firstCamDt = _db.ExecuteQuery("SELECT TOP 1 ID FROM TabloKamera WHERE Aktif = 1 ORDER BY ID");
                        cameraChannelParam = (firstCamDt != null && firstCamDt.Rows.Count > 0)
                            ? (object)Convert.ToInt32(firstCamDt.Rows[0]["ID"])
                            : DBNull.Value;
                    }
                    catch
                    {
                        cameraChannelParam = DBNull.Value;
                    }
                    File.AppendAllText(logPath, $"[{DateTime.Now:yyyy-MM-dd HH:mm:ss.fff}] CameraChannel was 0, resolved to {cameraChannelParam}\n");
                }

                var parameters = new[]
                {
                    new SqlParameter("@PlateNumber", log.PlateNumber ?? ""),
                    new SqlParameter("@EventType", log.EventType ?? ""),
                    new SqlParameter("@EventTime", log.EventTime),
                    new SqlParameter("@CameraChannel", cameraChannelParam),
                    new SqlParameter("@PlateImagePath", (object)log.PlateImagePath ?? DBNull.Value),
                    new SqlParameter("@VehicleImagePath", (object)log.VehicleImagePath ?? DBNull.Value),
                    new SqlParameter("@VehicleColor", (object)log.VehicleColor ?? DBNull.Value),
                    new SqlParameter("@VehicleType", (object)log.VehicleType ?? DBNull.Value),
                    new SqlParameter("@Notes", (object)log.Notes ?? DBNull.Value),
                    new SqlParameter("@Direction", normalizedYon),  // ✅ Normalized: Giriş / Çıkış
                    new SqlParameter("@IsProcessed", 1),  // ✅ Her zaman 1 (işlem tamam)
                    new SqlParameter("@OwnerName", ""),
                    new SqlParameter("@CameraLocation", ""),
                    new SqlParameter("@SubscriberId", subscriberId ?? (object)DBNull.Value)  // ✅ NULL = Tanimsiz
                };

                int result = _db.ExecuteNonQuery(query, parameters);
                logMsg = $"[{DateTime.Now:yyyy-MM-dd HH:mm:ss.fff}] INSERT SUCCESS - Rows={result}, SubscriberId={subscriberId}\n";
                File.AppendAllText(logPath, logMsg);
                System.Diagnostics.Debug.WriteLine($"[DB INSERT] AccessLog added: Plate={log.PlateNumber}, SubscriberId={subscriberId}");
            }
            catch (Exception ex)
            {
                string logPath = Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "db_insert.log");
                string logMsg = $"[{DateTime.Now:yyyy-MM-dd HH:mm:ss.fff}] INSERT FAILED - {ex.GetType().Name}: {ex.Message}\n{ex.StackTrace}\n\n";
                File.AppendAllText(logPath, logMsg);
                System.Diagnostics.Debug.WriteLine($"[DB ERROR] {ex.Message}");
                // throw kaldırıldı: INSERT hatası tüm plaka işleme zincirini durdurmamalı
            }
        }

        public List<AccessLog> GetAll()
        {
            var query = @"
                SELECT ID, Plaka, EventType, Tarihsaat, Kameraid, PlateImagePath, VehicleImagePath,
                       VehicleColor, VehicleType, Aciklama, Yon, islemok
                FROM TabloGecis
                ORDER BY Tarihsaat DESC";

            return ExecuteLogQuery(query);
        }

        public List<AccessLog> GetRecent(int count)
        {
            var query = $@"
                SELECT TOP {count} 
                    ID, Plaka, EventType, Tarihsaat, Kameraid, PlateImagePath, VehicleImagePath,
                    VehicleColor, VehicleType, Aciklama, Yon, islemok
                FROM TabloGecis
                ORDER BY Tarihsaat DESC";

            return ExecuteLogQuery(query);
        }

        public List<AccessLog> GetByPlateNumber(string plateNumber, DateTime? startDate, DateTime? endDate)
        {
            var query = @"
                SELECT ID, Plaka, EventType, Tarihsaat, Kameraid, PlateImagePath, VehicleImagePath,
                       VehicleColor, VehicleType, Aciklama, Yon, islemok
                FROM TabloGecis
                WHERE Plaka = @PlateNumber";

            var paramList = new List<SqlParameter> { new SqlParameter("@PlateNumber", plateNumber) };

            if (startDate.HasValue)
            {
                query += " AND Tarihsaat >= @StartDate";
                paramList.Add(new SqlParameter("@StartDate", startDate.Value));
            }

            if (endDate.HasValue)
            {
                query += " AND Tarihsaat <= @EndDate";
                paramList.Add(new SqlParameter("@EndDate", endDate.Value));
            }

            query += " ORDER BY Tarihsaat DESC";

            return ExecuteLogQuery(query, paramList.ToArray());
        }

        public Dictionary<string, int> GetStatistics(DateTime? startDate, DateTime? endDate)
        {
            var query = @"
                SELECT 
                    COUNT(*) as Total,
                    SUM(CASE WHEN islemok = 1 THEN 1 ELSE 0 END) as Authorized,
                    SUM(CASE WHEN islemok = 0 THEN 1 ELSE 0 END) as Rejected,
                    0 as BlackList,
                    SUM(CASE WHEN islemok = 1 THEN 1 ELSE 0 END) as BarrierOpened,
                    COUNT(DISTINCT Plaka) as UniquePlates
                FROM TabloGecis
                WHERE 1=1";

            var paramList = new List<SqlParameter>();

            if (startDate.HasValue)
            {
                query += " AND Tarihsaat >= @StartDate";
                paramList.Add(new SqlParameter("@StartDate", startDate.Value));
            }

            if (endDate.HasValue)
            {
                query += " AND Tarihsaat <= @EndDate";
                paramList.Add(new SqlParameter("@EndDate", endDate.Value));
            }

            var stats = new Dictionary<string, int>();
            var dt = _db.ExecuteQuery(query, paramList.ToArray());

            if (dt.Rows.Count > 0)
            {
                var row = dt.Rows[0];
                stats["Total"] = row["Total"] == DBNull.Value ? 0 : Convert.ToInt32(row["Total"]);
                stats["Authorized"] = row["Authorized"] == DBNull.Value ? 0 : Convert.ToInt32(row["Authorized"]);
                stats["Rejected"] = row["Rejected"] == DBNull.Value ? 0 : Convert.ToInt32(row["Rejected"]);
                stats["BlackList"] = row["BlackList"] == DBNull.Value ? 0 : Convert.ToInt32(row["BlackList"]);
                stats["BarrierOpened"] = row["BarrierOpened"] == DBNull.Value ? 0 : Convert.ToInt32(row["BarrierOpened"]);
                stats["UniquePlates"] = row["UniquePlates"] == DBNull.Value ? 0 : Convert.ToInt32(row["UniquePlates"]);
            }

            return stats;
        }

        private List<AccessLog> ExecuteLogQuery(string query, params SqlParameter[] parameters)
        {
            var logs = new List<AccessLog>();
            var dt = _db.ExecuteQuery(query, parameters);

            foreach (DataRow row in dt.Rows)
            {
                logs.Add(new AccessLog
                {
                    Id = row["ID"] == DBNull.Value ? 0 : Convert.ToInt64(row["ID"]),
                    PlateNumber = row["Plaka"] == DBNull.Value ? "" : row["Plaka"].ToString(),
                    PlateId = null,
                    EventType = row["EventType"] == DBNull.Value ? "" : row["EventType"].ToString(),
                    EventTime = row["Tarihsaat"] == DBNull.Value ? DateTime.Now : Convert.ToDateTime(row["Tarihsaat"]),
                    CameraChannel = row["Kameraid"] == DBNull.Value ? 0 : Convert.ToInt32(row["Kameraid"]),
                    PlateImagePath = row["PlateImagePath"] == DBNull.Value ? null : row["PlateImagePath"].ToString(),
                    VehicleImagePath = row["VehicleImagePath"] == DBNull.Value ? null : row["VehicleImagePath"].ToString(),
                    VehicleColor = row["VehicleColor"] == DBNull.Value ? null : row["VehicleColor"].ToString(),
                    VehicleType = row["VehicleType"] == DBNull.Value ? null : row["VehicleType"].ToString(),
                    LaneNumber = 0,
                    Speed = 0m,
                    IsAuthorized = row["islemok"] == DBNull.Value ? false : Convert.ToBoolean(row["islemok"]),
                    BarrierOpened = row["islemok"] == DBNull.Value ? false : Convert.ToBoolean(row["islemok"]),
                    RejectionReason = null,
                    ProcessingTimeMs = 0,
                    Notes = row["Aciklama"] == DBNull.Value ? null : row["Aciklama"].ToString()
                });
            }

            return logs;
        }

        /// <summary>
        /// ✅ NEW: Find matching Entry record for Exit event
        /// </summary>
        public AccessLog GetRecentByPlate(string plateNumber, bool entryOnly = false, int hoursBack = 24)
        {
            try
            {
                string query = $@"
                    SELECT TOP 1 id, Plaka, EventType, Tarihsaat, Kameraid, PlateImagePath, Aciklama
                    FROM TabloGecis
                    WHERE Plaka = @PlateNumber
                    {(entryOnly ? "AND EventType = 'Entry'" : "")}
                    AND Tarihsaat >= DATEADD(HOUR, -{hoursBack}, GETDATE())
                    ORDER BY Tarihsaat DESC
                ";

                var parameters = new[] { new SqlParameter("@PlateNumber", plateNumber ?? "") };
                var dt = _db.ExecuteQuery(query, parameters);

                if (dt != null && dt.Rows.Count > 0)
                {
                    var row = dt.Rows[0];
                    return new AccessLog
                    {
                        Id = Convert.ToInt64(row["id"]),
                        PlateNumber = row["Plaka"].ToString(),
                        EventType = row["EventType"].ToString(),
                        EventTime = Convert.ToDateTime(row["Tarihsaat"]),
                        CameraChannel = row["Kameraid"] == DBNull.Value ? 0 : Convert.ToInt32(row["Kameraid"]),
                        PlateImagePath = row["PlateImagePath"] == DBNull.Value ? null : row["PlateImagePath"].ToString(),
                        Notes = row["Aciklama"] == DBNull.Value ? null : row["Aciklama"].ToString()
                    };
                }

                return null;
            }
            catch (Exception ex)
            {
                System.Diagnostics.Debug.WriteLine($"[GET_RECENT_BY_PLATE ERROR] {ex.Message}");
                return null;
            }
        }
    }
}
