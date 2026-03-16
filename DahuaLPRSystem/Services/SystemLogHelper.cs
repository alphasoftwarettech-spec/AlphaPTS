using System;
using AlphaPTS.Interfaces;
using AlphaPTS.Logging;

namespace AlphaPTS.Services
{
    /// <summary>
    /// Helper class for common logging scenarios
    /// Provides convenient methods for standard log entries
    /// </summary>
    public class SystemLogHelper
    {
        private readonly ISystemLogService _logService;

        /// <summary>
        /// Initialize helper with service
        /// </summary>
        /// <param name="logService">System log service instance</param>
        public SystemLogHelper(ISystemLogService logService)
        {
            _logService = logService ?? throw new ArgumentNullException(nameof(logService));
        }

        // ===== USER MANAGEMENT =====

        /// <summary>
        /// Log user login event
        /// </summary>
        public async void LogUserLogin(int userId, string username, string ipAddress = null)
        {
            var entry = new SystemLogEntry
            {
                EventTime = DateTime.Now,
                EventType = LogEventType.UserLogin,
                Severity = LogSeverity.Info,
                UserId = userId,
                Username = username,
                Action = $"Kullanıcı giriş yaptı",
                Details = $"Kullanıcı: {username}",
                IpAddress = ipAddress,
                MachineName = Environment.MachineName
            };

            await _logService.LogEventAsync(entry);
        }

        /// <summary>
        /// Log user logout event
        /// </summary>
        public async void LogUserLogout(int userId, string username, string ipAddress = null)
        {
            var entry = new SystemLogEntry
            {
                EventTime = DateTime.Now,
                EventType = LogEventType.UserLogout,
                Severity = LogSeverity.Info,
                UserId = userId,
                Username = username,
                Action = $"Kullanıcı çıkış yaptı",
                Details = $"Kullanıcı: {username}",
                IpAddress = ipAddress,
                MachineName = Environment.MachineName
            };

            await _logService.LogEventAsync(entry);
        }

        /// <summary>
        /// Log user deleted event
        /// </summary>
        public async void LogUserDeleted(int userId, string username, int targetUserId, string targetUsername)
        {
            var entry = new SystemLogEntry
            {
                EventTime = DateTime.Now,
                EventType = LogEventType.UserDeleted,
                Severity = LogSeverity.Warning,
                UserId = userId,
                Username = username,
                TargetUserId = targetUserId,
                TargetUsername = targetUsername,
                Action = $"Kullanıcı silindi",
                Details = $"Silinen kullanıcı: {targetUsername}",
                MachineName = Environment.MachineName
            };

            await _logService.LogEventAsync(entry);
        }

        /// <summary>
        /// Log user created event
        /// </summary>
        public async void LogUserCreated(int userId, string username, int newUserId, string newUsername)
        {
            var entry = new SystemLogEntry
            {
                EventTime = DateTime.Now,
                EventType = LogEventType.UserCreated,
                Severity = LogSeverity.Info,
                UserId = userId,
                Username = username,
                TargetUserId = newUserId,
                TargetUsername = newUsername,
                Action = $"Kullanıcı oluşturuldu",
                Details = $"Yeni kullanıcı: {newUsername}",
                MachineName = Environment.MachineName
            };

            await _logService.LogEventAsync(entry);
        }

        /// <summary>
        /// Log password change event
        /// </summary>
        public async void LogPasswordChanged(int userId, string username, string targetUsername = null)
        {
            var entry = new SystemLogEntry
            {
                EventTime = DateTime.Now,
                EventType = LogEventType.PasswordChanged,
                Severity = LogSeverity.Warning,
                UserId = userId,
                Username = username,
                TargetUsername = targetUsername ?? username,
                Action = $"Şifre değiştirildi",
                Details = $"Şifresi değiştirilecek: {targetUsername ?? username}",
                MachineName = Environment.MachineName
            };

            await _logService.LogEventAsync(entry);
        }

        // ===== PLATE MANAGEMENT =====

        /// <summary>
        /// Log plate deleted event
        /// </summary>
        public async void LogPlateDeleted(int userId, string username, string plateNumber, string locationName = null)
        {
            var entry = new SystemLogEntry
            {
                EventTime = DateTime.Now,
                EventType = LogEventType.PlateDeleted,
                Severity = LogSeverity.Warning,
                UserId = userId,
                Username = username,
                PlateNumber = plateNumber,
                Action = $"Plaka silindi: {plateNumber}",
                Details = $"Silinen plaka: {plateNumber}",
                LocationName = locationName ?? "Plata Yönetimi",
                MachineName = Environment.MachineName
            };

            await _logService.LogEventAsync(entry);
        }

        /// <summary>
        /// Log plate added event
        /// </summary>
        public async void LogPlateAdded(int userId, string username, string plateNumber, string details)
        {
            var entry = new SystemLogEntry
            {
                EventTime = DateTime.Now,
                EventType = LogEventType.PlateAdded,
                Severity = LogSeverity.Info,
                UserId = userId,
                Username = username,
                PlateNumber = plateNumber,
                Action = $"Plaka eklendi: {plateNumber}",
                Details = details,
                MachineName = Environment.MachineName
            };

            await _logService.LogEventAsync(entry);
        }

        /// <summary>
        /// Log plate blacklisted event
        /// </summary>
        public async void LogPlateBlacklisted(int userId, string username, string plateNumber, string reason)
        {
            var entry = new SystemLogEntry
            {
                EventTime = DateTime.Now,
                EventType = LogEventType.PlateBlacklisted,
                Severity = LogSeverity.Warning,
                UserId = userId,
                Username = username,
                PlateNumber = plateNumber,
                Action = $"Plaka kara listeye eklendi: {plateNumber}",
                Details = $"Sebep: {reason}",
                MachineName = Environment.MachineName
            };

            await _logService.LogEventAsync(entry);
        }

        // ===== CAMERA MANAGEMENT =====

        /// <summary>
        /// Log camera deleted event
        /// </summary>
        public async void LogCameraDeleted(int userId, string username, int cameraId, string cameraName)
        {
            var entry = new SystemLogEntry
            {
                EventTime = DateTime.Now,
                EventType = LogEventType.CameraDeleted,
                Severity = LogSeverity.Warning,
                UserId = userId,
                Username = username,
                CameraId = cameraId,
                CameraName = cameraName,
                Action = $"Kamera silindi: {cameraName}",
                Details = $"Silinen kamera: {cameraName} (ID: {cameraId})",
                MachineName = Environment.MachineName
            };

            await _logService.LogEventAsync(entry);
        }

        /// <summary>
        /// Log camera connected event
        /// </summary>
        public async void LogCameraConnected(int cameraId, string cameraName)
        {
            var entry = new SystemLogEntry
            {
                EventTime = DateTime.Now,
                EventType = LogEventType.CameraConnected,
                Severity = LogSeverity.Info,
                CameraId = cameraId,
                CameraName = cameraName,
                Action = $"Kamera bağlandı: {cameraName}",
                Details = $"Kamera başarıyla bağlandı",
                MachineName = Environment.MachineName
            };

            await _logService.LogEventAsync(entry);
        }

        /// <summary>
        /// Log camera disconnected event
        /// </summary>
        public async void LogCameraDisconnected(int cameraId, string cameraName)
        {
            var entry = new SystemLogEntry
            {
                EventTime = DateTime.Now,
                EventType = LogEventType.CameraDisconnected,
                Severity = LogSeverity.Error,
                CameraId = cameraId,
                CameraName = cameraName,
                Action = $"Kamera bağlantısı kesildi: {cameraName}",
                Details = $"Kamera bağlantı hatası oluştu",
                MachineName = Environment.MachineName
            };

            await _logService.LogEventAsync(entry);
        }

        /// <summary>
        /// Log manual camera trigger
        /// </summary>
        public async void LogManualTrigger(int userId, string username, int cameraId, string cameraName)
        {
            var entry = new SystemLogEntry
            {
                EventTime = DateTime.Now,
                EventType = LogEventType.ManualTrigger,
                Severity = LogSeverity.Info,
                UserId = userId,
                Username = username,
                CameraId = cameraId,
                CameraName = cameraName,
                Action = $"Manuel tetik: {cameraName}",
                Details = $"Kameraya manuel tetik verildi: {cameraName}",
                MachineName = Environment.MachineName
            };

            await _logService.LogEventAsync(entry);
        }

        // ===== SYSTEM EVENTS =====

        /// <summary>
        /// Log system startup
        /// </summary>
        public async void LogSystemStartup()
        {
            var entry = new SystemLogEntry
            {
                EventTime = DateTime.Now,
                EventType = LogEventType.SystemStartup,
                Severity = LogSeverity.Info,
                Action = "Sistem başlatıldı",
                Details = "AlphaPTS sistemi başlatılmıştır",
                MachineName = Environment.MachineName
            };

            await _logService.LogEventAsync(entry);
        }

        /// <summary>
        /// Log system shutdown
        /// </summary>
        public async void LogSystemShutdown()
        {
            var entry = new SystemLogEntry
            {
                EventTime = DateTime.Now,
                EventType = LogEventType.SystemShutdown,
                Severity = LogSeverity.Info,
                Action = "Sistem kapatıldı",
                Details = "AlphaPTS sistemi kapatılmıştır",
                MachineName = Environment.MachineName
            };

            await _logService.LogEventAsync(entry);
        }

        /// <summary>
        /// Log settings change
        /// </summary>
        public async void LogSettingsChanged(int userId, string username, string settingName, string beforeValue, string afterValue)
        {
            var entry = new SystemLogEntry
            {
                EventTime = DateTime.Now,
                EventType = LogEventType.SettingsChanged,
                Severity = LogSeverity.Warning,
                UserId = userId,
                Username = username,
                Action = $"Ayar değiştirildi: {settingName}",
                Details = $"Ayar: {settingName}",
                BeforeValue = beforeValue,
                AfterValue = afterValue,
                MachineName = Environment.MachineName
            };

            await _logService.LogEventAsync(entry);
        }

        /// <summary>
        /// Log unauthorized access attempt
        /// </summary>
        public async void LogUnauthorizedAccess(string username, string reason, string ipAddress = null)
        {
            var entry = new SystemLogEntry
            {
                EventTime = DateTime.Now,
                EventType = LogEventType.UnauthorizedAccessAttempt,
                Severity = LogSeverity.Critical,
                Username = username,
                Action = $"Yetkisiz erişim denemesi",
                Details = reason,
                IpAddress = ipAddress,
                MachineName = Environment.MachineName
            };

            await _logService.LogEventAsync(entry);
        }

        /// <summary>
        /// Log report generated event
        /// </summary>
        public async void LogReportGenerated(int userId, string username, string reportType)
        {
            var entry = new SystemLogEntry
            {
                EventTime = DateTime.Now,
                EventType = LogEventType.ReportGenerated,
                Severity = LogSeverity.Info,
                UserId = userId,
                Username = username,
                Action = $"Rapor oluşturuldu: {reportType}",
                Details = $"Rapor türü: {reportType}",
                MachineName = Environment.MachineName
            };

            await _logService.LogEventAsync(entry);
        }
    }
}
