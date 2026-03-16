using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Linq;
using AlphaPTS.Models;
using AlphaPTS.Data;
using AlphaPTS.License;

namespace AlphaPTS.Services
{
    public class AccessControlService
    {
        private readonly PlateRepository _plateRepository;
        private readonly AccessLogRepository _accessLogRepository;
        private readonly QuotaRepository _quotaRepository;
        private readonly DahuaCameraService _cameraService;
        private readonly AntiDuplicateEngine _antiDuplicateEngine = new AntiDuplicateEngine();
        private readonly CameraRepository _cameraRepository;
        private readonly UnknownVehicleRepository _unknownVehicleRepository;

        public event EventHandler<AccessDecision> OnAccessDecisionMade;
        public event EventHandler<AccessLog> OnAccessLogged;
        public event EventHandler<UnknownVehicle> OnUnknownVehicleDetected;

        public AccessControlService(
            PlateRepository plateRepository,
            AccessLogRepository accessLogRepository,
            QuotaRepository quotaRepository,
            DahuaCameraService cameraService,
            CameraRepository cameraRepository = null,
            UnknownVehicleRepository unknownVehicleRepository = null)
        {
            _plateRepository = plateRepository;
            _accessLogRepository = accessLogRepository;
            _quotaRepository = quotaRepository;
            _cameraService = cameraService;
            _cameraRepository = cameraRepository;
            _unknownVehicleRepository = unknownVehicleRepository;
        }

        public AccessDecision ProcessPlateRecognition(PlateRecognitionEvent plateEvent)
        {
            System.Diagnostics.Debug.WriteLine($"[PROCESS_PLATE_START] Plaka={plateEvent?.PlateNumber}, CameraChannel={plateEvent?.CameraChannel}");
            
            var stopwatch = Stopwatch.StartNew();
            var decision = new AccessDecision
            {
                PlateNumber = plateEvent.PlateNumber,
                IsAuthorized = false,
                OpenBarrier = false,
                Reason = "Unknown",
                ProcessingTimeMs = 0
            };

            // ✅ Lisans kontrolü: geçersiz lisans varsa plaka işlenmiyor
            bool isLicenseValid = true;
            try
            {
                var license = LicenseManager.CheckLicenseFromRegistry();
                if (license == null)
                {
                    System.Diagnostics.Debug.WriteLine($"[ACCESS_CONTROL] License missing. Plate {plateEvent.PlateNumber} will NOT be processed.");
                    decision.Reason = "❌ Lisans yok - Sistem devre dışı";
                    decision.IsAuthorized = false;
                    decision.OpenBarrier = false;
                    isLicenseValid = false;
                }
            }
            catch (Exception licenseEx)
            {
                System.Diagnostics.Debug.WriteLine($"[LICENSE_CHECK_ERROR] {licenseEx.Message}");
                // Hata varsa işlemeye devam et (offline mode)
            }

            // Lisans yoksa hiçbir işlem yapma
            if (!isLicenseValid)
            {
                stopwatch.Stop();
                decision.ProcessingTimeMs = (int)stopwatch.ElapsedMilliseconds;
                LogAccess(plateEvent, decision, null);
                return decision;
            }
            
            try
            {
                var camera = _cameraRepository?.GetById(plateEvent.CameraChannel);
                var cameraType = camera?.CameraType ?? "Entry";

                // PlateNumber'ı normalize et (trim, uppercase)
                var normalizedPlateNumber = plateEvent.PlateNumber?.Trim().ToUpper() ?? "";
                System.Diagnostics.Debug.WriteLine($"[PROCESS PLATE] Raw:{plateEvent.PlateNumber} -> Normalized:{normalizedPlateNumber}");
                
                var plate = _plateRepository.GetByPlateNumber(normalizedPlateNumber);
                System.Diagnostics.Debug.WriteLine($"[PLATE LOOKUP] {normalizedPlateNumber} -> Found:{plate != null}, IsActive:{plate?.IsActive ?? false}");

                if (plate == null)
                {
                    decision.Reason = "Plaka sistemde kayıtlı değil - Tanımsız araç";
                    decision.IsAuthorized = false;

                    if (_unknownVehicleRepository != null)
                    {
                        var unknownVehicle = new UnknownVehicle
                        {
                            PlateNumber = plateEvent.PlateNumber,
                            VehicleColor = plateEvent.VehicleColor,
                            VehicleType = plateEvent.VehicleType,
                            VehicleImagePath = plateEvent.VehicleImagePath,
                            PlateImagePath = plateEvent.PlateImagePath,
                            CameraChannel = plateEvent.CameraChannel
                        };

                        try
                        {
                            _unknownVehicleRepository.AddOrUpdate(unknownVehicle);
                        }
                        catch (Exception uvEx)
                        {
                            System.Diagnostics.Debug.WriteLine($"[UNKNOWN_VEHICLE_SKIP] TabloTanimsizAraclar write failed (table may not exist): {uvEx.Message}");
                        }
                        
                        OnUnknownVehicleDetected?.Invoke(this, unknownVehicle);
                        System.Diagnostics.Debug.WriteLine($"[UNKNOWN VEHICLE EVENT] OnUnknownVehicleDetected invoked - Plate:{plateEvent.PlateNumber}, Channel:{plateEvent.CameraChannel}");

                        if (AppSettings.Instance.UnknownVehicleAutoOpen)
                        {
                            decision.OpenBarrier = true;
                            decision.Reason = "Tanımsız araç - Otomatik açma aktif";
                            System.Diagnostics.Debug.WriteLine($"[UNKNOWN VEHICLE AUTO OPEN] Enabled for {plateEvent.PlateNumber}");
                        }
                    }
                    
                    System.Diagnostics.Debug.WriteLine($"[UNKNOWN VEHICLE] Adding to AccessLogs: Plate={plateEvent.PlateNumber}, ImagePath={plateEvent.PlateImagePath}");
                }
                else if (!plate.IsActive)
                {
                    decision.Reason = "Plaka kayıdı pasif durumda";
                    decision.IsAuthorized = false;
                }
                else if (plate.HasDateBasedAccess && !IsWithinDateRange(plate))
                {
                    decision.Reason = $"Tarih bazlı geçiş izni dışında ({plate.AccessStartDate:dd.MM.yyyy} - {plate.AccessEndDate:dd.MM.yyyy})";
                    decision.IsAuthorized = false;
                }
                // Kapasite kontrolü - sadece giriş kamerası için ve aktifse
                else if (cameraType == "Entry" && IsCapacityEnabledForChannel(plateEvent.CameraChannel) && IsParkingFullByChannel(plateEvent.CameraChannel))
                {
                    decision.Reason = "🚫 OTOPARK DOLU - Kapasite aşıldı";
                    decision.IsAuthorized = false;
                    decision.OpenBarrier = false;
                    System.Diagnostics.Debug.WriteLine($"[CAPACITY] Otopark dolu! Giriş reddedildi: {plateEvent.PlateNumber}, Kamera: {plateEvent.CameraChannel}");
                }
                else
                {
                    decision.IsAuthorized = true;
                    decision.OpenBarrier = true;
                    decision.Reason = $"✅ Geçiş izni verildi - {plate.OwnerName}";
                }

                stopwatch.Stop();
                decision.ProcessingTimeMs = (int)stopwatch.ElapsedMilliseconds;

                // ✅ HER PLAKA (abone veya tanımsız) AccessLogs'a yazılmalı
                LogAccess(plateEvent, decision, plate);

                if (decision.OpenBarrier)
                {
                    System.Diagnostics.Debug.WriteLine($"[ACCESS CONTROL] OpenBarrier=true, CameraChannel={plateEvent.CameraChannel}, Plate={plateEvent.PlateNumber}");
                    _cameraService.OpenBarrier(plateEvent.CameraChannel, plateEvent.PlateNumber);
                }
                else
                {
                    System.Diagnostics.Debug.WriteLine($"[ACCESS CONTROL] OpenBarrier=false for plate={plateEvent.PlateNumber}");
                }

                OnAccessDecisionMade?.Invoke(this, decision);
            }
            catch (Exception ex)
            {
                stopwatch.Stop();
                decision.IsAuthorized = false;
                decision.Reason = $"Hata: {ex.Message}";
                decision.ProcessingTimeMs = (int)stopwatch.ElapsedMilliseconds;
            }

            return decision;
        }

        private void LogAccess(PlateRecognitionEvent plateEvent, AccessDecision decision, Plate plate = null)
        {
            System.Diagnostics.Debug.WriteLine($"[LOG_ACCESS_START] Plaka={plateEvent?.PlateNumber}, IsAuthorized={decision?.IsAuthorized}");
            
            // PlateNumber'ı normalize et
            var normalizedPlateNumber = plateEvent.PlateNumber?.Trim().ToUpper() ?? "";
            string eventType = plateEvent.EventType ?? "Entry";
            
            var log = new AccessLog
            {
                PlateNumber = normalizedPlateNumber,
                PlateId = plate?.Id,
                PlateColor = plate?.PlateColor,
                PlateType = plate?.PlateType,
                EventType = eventType,  // "Entry" or "Exit"
                EventTime = plateEvent.EventTime,
                CameraChannel = plateEvent.CameraChannel,
                VehicleColor = plateEvent.VehicleColor,
                VehicleType = plateEvent.VehicleType,
                LaneNumber = plateEvent.LaneNumber,
                Speed = plateEvent.Speed,
                IsAuthorized = decision.IsAuthorized,
                BarrierOpened = decision.OpenBarrier,
                RejectionReason = decision.IsAuthorized ? null : decision.Reason,
                ProcessingTimeMs = decision.ProcessingTimeMs,
                Notes = plateEvent.EventTypeDesc,
                PlateImagePath = plateEvent.PlateImagePath,
                VehicleImagePath = plateEvent.VehicleImagePath
            };

            // ✅ NEW: If Exit event, find matching Entry and populate entry fields
            if (eventType == "Exit")
            {
                var recentEntry = _accessLogRepository.GetRecentByPlate(normalizedPlateNumber, entryOnly: true, hoursBack: 24);
                if (recentEntry != null)
                {
                    log.EntryLogId = recentEntry.Id;
                    log.EntryTime = recentEntry.EventTime;
                    log.ExitTime = plateEvent.EventTime;
                    log.DurationMinutes = (decimal)(plateEvent.EventTime - recentEntry.EventTime).TotalMinutes;
                    
                    System.Diagnostics.Debug.WriteLine($"[EXIT MATCH] Plaka={normalizedPlateNumber}, Entry={recentEntry.EventTime}, Exit={plateEvent.EventTime}, Duration={log.DurationMinutes} min");
                }
                else
                {
                    log.ExitTime = plateEvent.EventTime;
                    System.Diagnostics.Debug.WriteLine($"[EXIT NO_MATCH] Plaka={normalizedPlateNumber} - no matching entry found");
                }
            }
            else if (eventType == "Entry")
            {
                log.EntryTime = plateEvent.EventTime;
            }

            _accessLogRepository.Add(log);
            OnAccessLogged?.Invoke(this, log);
        }

        public List<AccessLog> GetRecentLogs(int count = 100)
        {
            return _accessLogRepository.GetRecent(count);
        }

        public List<AccessLog> GetLogsByPlate(string plateNumber, DateTime? startDate = null, DateTime? endDate = null)
        {
            return _accessLogRepository.GetByPlateNumber(plateNumber, startDate, endDate);
        }

        public Dictionary<string, int> GetStatistics(DateTime? startDate = null, DateTime? endDate = null)
        {
            return _accessLogRepository.GetStatistics(startDate, endDate);
        }

        private bool IsWithinDateRange(Plate plate)
        {
            if (!plate.HasDateBasedAccess) return true;
            if (!plate.AccessStartDate.HasValue || !plate.AccessEndDate.HasValue) return true;

            var now = DateTime.Now;
            return now >= plate.AccessStartDate.Value && now <= plate.AccessEndDate.Value;
        }

        private bool IsParkingFull()
        {
            // Genel kapasite kontrolü - varsayılan grup için
            return IsParkingFullByChannel(0);
        }

        private bool IsCapacityEnabledForChannel(int cameraChannel)
        {
            try
            {
                string connStr = System.Configuration.ConfigurationManager.ConnectionStrings["AlphaPTS"]?.ConnectionString;
                if (string.IsNullOrEmpty(connStr)) return false;

                using (var conn = new System.Data.SqlClient.SqlConnection(connStr))
                {
                    conn.Open();

                    // Bu kameranın kapasite grubunun aktif olup olmadığını kontrol et
                     // KapasiteAktifMi = Turkish column name for IsCapacityEnabled
                     string sql = @"
                         SELECT ISNULL(cg.KapasiteAktifMi, 0)
                         FROM Cameras c
                         LEFT JOIN CapacityGroups cg ON c.CapacityGroupId = cg.Id
                         WHERE c.Channel = @Channel";

                    using (var cmd = new System.Data.SqlClient.SqlCommand(sql, conn))
                    {
                        cmd.Parameters.AddWithValue("@Channel", cameraChannel);
                        var result = cmd.ExecuteScalar();
                        if (result != null && result != DBNull.Value)
                        {
                            return Convert.ToBoolean(result);
                        }
                    }
                }
                return false;
            }
            catch (Exception ex)
            {
                System.Diagnostics.Debug.WriteLine($"[CAPACITY_ENABLED_CHECK] Hata: {ex.Message}");
                return false;
            }
        }

        private bool IsParkingFullByChannel(int cameraChannel)
        {
            try
            {
                string connStr = System.Configuration.ConfigurationManager.ConnectionStrings["AlphaPTS"]?.ConnectionString;
                if (string.IsNullOrEmpty(connStr)) return false;

                int parkingCapacity = 300;
                int currentCount = 0;
                int capacityGroupId = 1;

                using (var conn = new System.Data.SqlClient.SqlConnection(connStr))
                {
                    conn.Open();

                    // Bu kameranın kapasite grubunu bul
                    if (cameraChannel > 0)
                    {
                        string groupSql = "SELECT ISNULL(CapacityGroupId, 1) FROM Cameras WHERE Channel = @Channel";
                        using (var cmd = new System.Data.SqlClient.SqlCommand(groupSql, conn))
                        {
                            cmd.Parameters.AddWithValue("@Channel", cameraChannel);
                            var result = cmd.ExecuteScalar();
                            if (result != null && result != DBNull.Value)
                            {
                                capacityGroupId = Convert.ToInt32(result);
                            }
                        }
                    }

                    // Bu grubun kapasite ayarını al
                    string capacitySql = "SELECT ISNULL(TotalCapacity, 300) FROM CapacityGroups WHERE Id = @GroupId";
                    using (var cmd = new System.Data.SqlClient.SqlCommand(capacitySql, conn))
                    {
                        cmd.Parameters.AddWithValue("@GroupId", capacityGroupId);
                        var result = cmd.ExecuteScalar();
                        if (result != null && result != DBNull.Value)
                        {
                            parkingCapacity = Convert.ToInt32(result);
                        }
                    }

                    // Bu gruptaki kameraların channel'larını al
                    var channels = new System.Collections.Generic.List<int>();
                    string channelSql = "SELECT Channel FROM Cameras WHERE ISNULL(CapacityGroupId, 1) = @GroupId AND IsActive = 1";
                    using (var cmd = new System.Data.SqlClient.SqlCommand(channelSql, conn))
                    {
                        cmd.Parameters.AddWithValue("@GroupId", capacityGroupId);
                        using (var reader = cmd.ExecuteReader())
                        {
                            while (reader.Read())
                            {
                                channels.Add(reader.GetInt32(0));
                            }
                        }
                    }

                    if (channels.Count == 0)
                    {
                        // Kanal bulunamazsa genel sorgu yap
                        string sql = @"
                            SELECT COUNT(*) FROM (
                                SELECT PlateNumber, 
                                       (SELECT TOP 1 EventType FROM AccessLogs a2 
                                        WHERE a2.PlateNumber = a1.PlateNumber 
                                        ORDER BY EventTime DESC) as LastEvent
                                FROM AccessLogs a1
                                WHERE EventTime >= DATEADD(DAY, -30, GETDATE())
                                GROUP BY PlateNumber
                            ) sub
                            WHERE LastEvent = 'Entry'";

                        using (var cmd = new System.Data.SqlClient.SqlCommand(sql, conn))
                        {
                            var result = cmd.ExecuteScalar();
                            currentCount = result != null ? Convert.ToInt32(result) : 0;
                        }
                    }
                    else
                    {
                        // Bu gruptaki kanallara göre içerdeki araç sayısını hesapla
                        string channelList = string.Join(",", channels);
                        string sql = $@"
                            SELECT COUNT(*) FROM (
                                SELECT PlateNumber, 
                                       (SELECT TOP 1 EventType FROM AccessLogs a2 
                                        WHERE a2.PlateNumber = a1.PlateNumber 
                                        AND a2.CameraChannel IN ({channelList})
                                        ORDER BY EventTime DESC) as LastEvent
                                FROM AccessLogs a1
                                WHERE EventTime >= DATEADD(DAY, -30, GETDATE())
                                AND CameraChannel IN ({channelList})
                                GROUP BY PlateNumber
                            ) sub
                            WHERE LastEvent = 'Entry'";

                        using (var cmd = new System.Data.SqlClient.SqlCommand(sql, conn))
                        {
                            var result = cmd.ExecuteScalar();
                            currentCount = result != null ? Convert.ToInt32(result) : 0;
                        }
                    }
                }

                System.Diagnostics.Debug.WriteLine($"[CAPACITY_CHECK] Grup:{capacityGroupId} İçerde: {currentCount} / Kapasite: {parkingCapacity}");
                return currentCount >= parkingCapacity;
            }
            catch (Exception ex)
            {
                System.Diagnostics.Debug.WriteLine($"[CAPACITY_ERROR] {ex.Message}");
                return false; // Hata durumunda geçişe izin ver
            }
        }
    }

    public interface IPlateRepository
    {
        Plate GetByPlateNumber(string plateNumber);
        Plate GetByPlateNumberAll(string plateNumber);
        List<Plate> GetAll();
        int Add(Plate plate);
        void Update(Plate plate);
        void Delete(int id);
        int GetPlateGroupId(int plateId);
        void UpdatePlateGroup(int plateId, int groupId);
    }

    public interface IAccessLogRepository
    {
        void Add(AccessLog log);
        List<AccessLog> GetRecent(int count);
        List<AccessLog> GetByPlateNumber(string plateNumber, DateTime? startDate, DateTime? endDate);
        Dictionary<string, int> GetStatistics(DateTime? startDate, DateTime? endDate);
    }

    public interface IQuotaRepository
    {
        Quota GetActiveQuota(int plateId);
        void IncrementUsage(int quotaId);
        void ResetQuota(int quotaId);
        List<Quota> GetExpiredQuotas();
    }
}
