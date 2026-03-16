using System;

namespace AlphaPTS.Models
{
    public class Plate
    {
        public int Id { get; set; }
        public string PlateNumber { get; set; }
        public string PlateColor { get; set; }
        public string PlateType { get; set; }
        public string OwnerName { get; set; }
        public string OwnerPhone { get; set; }
        public string OwnerEmail { get; set; }
        public string VehicleBrand { get; set; }
        public string VehicleModel { get; set; }
        public int? VehicleBrandYear { get; set; }
        public string VehicleType { get; set; }
        public string VehicleColor { get; set; }
        public string VehicleSize { get; set; }
        public float? VehicleLength { get; set; }
        public bool IsActive { get; set; }
        public DateTime CreatedDate { get; set; }
        public DateTime UpdatedDate { get; set; }
        public int? CreatedBy { get; set; }
        public string Notes { get; set; }
        public string OwnerResidentName { get; set; }
        public int? BlockId { get; set; }
        public string ApartmentNumber { get; set; }
        public string Gender { get; set; }
        public bool IsBlacklisted { get; set; }
        public bool HasExcessivePassesAlarm { get; set; }
        public bool IsAccessBlocked { get; set; }
        
        // Tarih bazlı geçiş izni
        public bool HasDateBasedAccess { get; set; }
        public DateTime? AccessStartDate { get; set; }
        public DateTime? AccessEndDate { get; set; }
        
        // Araç durumu: İçeride, Dışarıda, Belirsiz
        public string VehicleStatus { get; set; } = "Belirsiz";
    }

    public class ScenarioType
    {
        public int Id { get; set; }
        public string Name { get; set; }
        public string Description { get; set; }
        public int Priority { get; set; }
        public string Color { get; set; }
        public int DuplicateWindowMinutes { get; set; }
        public bool AllowExit { get; set; }
    }

    public class PlateScenario
    {
        public int Id { get; set; }
        public int PlateId { get; set; }
        public int ScenarioTypeId { get; set; }
        public DateTime? StartDate { get; set; }
        public DateTime? EndDate { get; set; }
        public bool IsActive { get; set; }
        public DateTime CreatedDate { get; set; }
        
        public Plate Plate { get; set; }
        public ScenarioType ScenarioType { get; set; }
    }

    public class Quota
    {
        public int Id { get; set; }
        public int PlateId { get; set; }
        public string QuotaType { get; set; }
        public int MaxEntries { get; set; }
        public int CurrentEntries { get; set; }
        public DateTime ResetDate { get; set; }
        public bool IsActive { get; set; }
        public DateTime CreatedDate { get; set; }
        
        public Plate Plate { get; set; }
        
        public bool HasQuotaLeft()
        {
            if (!IsActive) return false;
            if (DateTime.Now > ResetDate) return true; // Quota reset gerekli
            return CurrentEntries < MaxEntries;
        }
    }

    public class AccessLog
    {
        public long Id { get; set; }
        public string PlateNumber { get; set; }
        public int? PlateId { get; set; }
        public string PlateColor { get; set; }
        public string PlateType { get; set; }
        public string EventType { get; set; }  // "Entry" veya "Exit"
        public DateTime EventTime { get; set; }
        public int CameraChannel { get; set; }
        public int? CameraId { get; set; }
        public string PlateImagePath { get; set; }
        public string VehicleImagePath { get; set; }
        public string VehicleColor { get; set; }
        public string VehicleType { get; set; }
        public int LaneNumber { get; set; }
        public decimal Speed { get; set; }
        public bool IsAuthorized { get; set; }
        public bool BarrierOpened { get; set; }
        public string RejectionReason { get; set; }
        public int ProcessingTimeMs { get; set; }
        public string Notes { get; set; }
        
        // ✅ NEW: Entry-Exit matching fields
        /// <summary>
        /// Exit recordu'nun karşılık gelen Entry recordu'na referans
        /// Sadece EventType = "Exit" olduğunda dolu
        /// </summary>
        public long? EntryLogId { get; set; }
        
        /// <summary>
        /// Giriş saati (Exit için: karşılık gelen Entry'nin zamanı)
        /// </summary>
        public DateTime? EntryTime { get; set; }
        
        /// <summary>
        /// Çıkış saati (Exit recordu'nda: EventTime, Entry'de NULL)
        /// </summary>
        public DateTime? ExitTime { get; set; }
        
        /// <summary>
        /// Parkta geçirilen süre (dakika cinsinden)
        /// Exit record'unda hesaplanır: (ExitTime - EntryTime).TotalMinutes
        /// </summary>
        public decimal? DurationMinutes { get; set; }
    }

    public class Camera
    {
        public int Id { get; set; }
        public string Name { get; set; }
        public string IpAddress { get; set; }
        public int Port { get; set; }
        public string Username { get; set; }
        public string Password { get; set; }
        public int Channel { get; set; }
        public string Location { get; set; }
        public string CameraType { get; set; }
        public string Direction { get; set; }
        public string FKey { get; set; }
        public bool IsActive { get; set; }
        public DateTime? LastConnected { get; set; }
        public DateTime CreatedDate { get; set; }
        
        /// <summary>
        /// Kamera markası: "Dahua" veya "RssCamera"
        /// </summary>
        public string Brand { get; set; } = "Dahua";
        
        /// <summary>
        /// Kamera türü: "Entry" (Giriş) veya "Exit" (Çıkış)
        /// </summary>
        public string Type { get; set; } = "Entry";
        
        // ✨ HOTKEY CONFIGURATION
        /// <summary>
        /// F tuşu ataması: F1, F2, F3, ... F12
        /// </summary>
        public string HotKey { get; set; } = ""; // Boşsa atanmamış

        /// <summary>
        /// Lokasyon ID (TabloLokasyon foreign key)
        /// </summary>
        public int? Lokasyonid { get; set; }

        /// <summary>
        /// LocationCode - Hardware ID (MachineId) to identify which PC/Kasa this camera belongs to
        /// </summary>
        public string LocationCode { get; set; }
    }

    public class BarrierDevice
    {
        public int Id { get; set; }
        public string Name { get; set; }
        public string DeviceType { get; set; }
        public string ControlType { get; set; }
        public string ConnectionString { get; set; }
        public int CameraId { get; set; }
        public bool IsActive { get; set; }
        public int OpenDurationSeconds { get; set; }
        public DateTime CreatedDate { get; set; }
        
        public Camera Camera { get; set; }
    }
}
