using System;
using System.Data.SqlClient;
using AlphaPTS.Data;

namespace AlphaPTS.Services
{
    public class SystemLogger
    {
        private readonly DatabaseHelper _db;

        public SystemLogger(DatabaseHelper db)
        {
            _db = db;
        }

        public void LogManualTrigger(int cameraId, string cameraName, string username = "Admin")
        {
            Log("ManualTrigger", username, $"Kameraya manuel tetik verildi: {cameraName}", 
                $"Kamera ID: {cameraId}", cameraId);
        }

        public void LogCameraDisconnected(int cameraId, string cameraName)
        {
            Log("CameraDisconnected", "System", $"Kamera bağlantısı kesildi: {cameraName}", 
                $"Kamera ID: {cameraId}", cameraId);
        }

        public void LogCameraConnected(int cameraId, string cameraName)
        {
            Log("CameraConnected", "System", $"Kamera bağlandı: {cameraName}", 
                $"Kamera ID: {cameraId}", cameraId);
        }

        public void LogPlateDeleted(string plateNumber, string username = "Admin")
        {
            Log("PlateDeleted", username, $"Plaka silindi: {plateNumber}", 
                $"Plaka: {plateNumber}", null, plateNumber);
        }

        public void LogPlateAdded(string plateNumber, string username = "Admin")
        {
            Log("PlateAdded", username, $"Plaka eklendi: {plateNumber}", 
                $"Plaka: {plateNumber}", null, plateNumber);
        }

        public void LogCameraDeleted(int cameraId, string cameraName, string username = "Admin")
        {
            Log("CameraDeleted", username, $"Kamera silindi: {cameraName}", 
                $"Kamera ID: {cameraId}", cameraId);
        }

        private void Log(string logType, string username, string action, string details, int? cameraId = null, string plateNumber = null)
        {
            try
            {
                if (_db == null) return;
                
                var query = @"
                    INSERT INTO SystemActivityLog (LogTime, LogType, Username, Action, Details, CameraId, PlateNumber)
                    VALUES (GETDATE(), @LogType, @Username, @Action, @Details, @CameraId, @PlateNumber)";

                var parameters = new[]
                {
                    new SqlParameter("@LogType", logType),
                    new SqlParameter("@Username", username),
                    new SqlParameter("@Action", action),
                    new SqlParameter("@Details", (object)details ?? DBNull.Value),
                    new SqlParameter("@CameraId", (object)cameraId ?? DBNull.Value),
                    new SqlParameter("@PlateNumber", (object)plateNumber ?? DBNull.Value)
                };

                _db.ExecuteNonQuery(query, parameters);
            }
            catch
            {
            }
        }
    }
}
