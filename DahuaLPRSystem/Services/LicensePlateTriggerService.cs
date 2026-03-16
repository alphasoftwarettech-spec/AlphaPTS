using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using AlphaPTS.Models;

namespace AlphaPTS.Services
{
    /// <summary>
    /// Tespit edilen plakaları sistem tetikleriyle eşleştir
    /// - Abone mi kontrol et
    /// - Tetik ver (kapı açma, alarm, vs)
    /// - Event log'la
    /// </summary>
    public class LicensePlateTriggerService : IDisposable
    {

        public event EventHandler<VehicleEventArgs> OnTriggerExecuted;
        public event EventHandler<string> OnLog;
        public event EventHandler<Exception> OnError;

        public LicensePlateTriggerService()
        {
        }

        /// <summary>
        /// Tespit edilen plakayı işle ve tetik kontrol et
        /// </summary>
        public async Task<TriggerResult> ProcessDetectedPlateAsync(
            PlateRecognitionEvent plateEvent,
            Camera camera,
            string triggerType = "Geçiş")
        {
            try
            {
                var result = new TriggerResult
                {
                    PlateNumber = plateEvent.PlateNumber,
                    Confidence = plateEvent.Confidence,
                    DetectionTime = plateEvent.Timestamp,
                    CameraId = camera.CameraId,
                    CameraName = camera.CameraName
                };

                LogMessage($"Plaka tespit: {plateEvent.PlateNumber} (Güven: {plateEvent.Confidence:P})");

                // 1. Plakayı Geçiş_Grubu tablosunda ara (abone veritabanı)
                var vehicle = await CheckIfSubscriberAsync(plateEvent.PlateNumber);
                result.IsSubscriber = vehicle != null;

                if (vehicle == null)
                {
                    result.Status = "Abone Değil";
                    LogMessage($"Plaka abone değil: {plateEvent.PlateNumber}");
                    return result;
                }

                result.VehicleInfo = vehicle;
                LogMessage($"Abone bulundu: {vehicle.Name} ({vehicle.Phone})");

                // 2. Tetik tipine göre işlem yap
                var triggerExecuted = await ExecuteTriggerAsync(vehicle, camera, plateEvent, triggerType);
                result.TriggerExecuted = triggerExecuted;

                if (triggerExecuted)
                {
                    result.Status = "Tetik Başarılı";
                    OnTriggerExecuted?.Invoke(this, new VehicleEventArgs
                    {
                        PlateNumber = plateEvent.PlateNumber,
                        VehicleName = vehicle.Name,
                        Camera = camera.CameraName,
                        TriggerType = triggerType,
                        Timestamp = DateTime.Now
                    });
                }
                else
                {
                    result.Status = "Tetik Başarısız";
                }

                // 3. Event'i veritabanına kaydet
                await LogEventToDatabaseAsync(result);

                return result;
            }
            catch (Exception ex)
            {
                OnError?.Invoke(this, ex);
                LogMessage($"Hata: {ex.Message}");
                return new TriggerResult { Status = "Hata", PlateNumber = plateEvent.PlateNumber };
            }
        }

        /// <summary>
        /// Plakayı abone veritabanında ara
        /// </summary>
        private async Task<SubscriberVehicle> CheckIfSubscriberAsync(string plateNumber)
        {
            try
            {
                // Geçiş_Grubu tablosundan kontrol et
                // TODO: Actual database implementation
                // Örnek:
                // var vehicle = _dbManager.GetVehicleByPlate(plateNumber);
                // return vehicle;

                return null;
            }
            catch (Exception ex)
            {
                OnError?.Invoke(this, ex);
                return null;
            }
        }

        /// <summary>
        /// Tetik türüne göre işlemi execute et
        /// </summary>
        private async Task<bool> ExecuteTriggerAsync(
            SubscriberVehicle vehicle,
            Camera camera,
            PlateRecognitionEvent plateEvent,
            string triggerType)
        {
            try
            {
                switch (triggerType?.ToLower())
                {
                    case "geçiş":
                        return await ExecuteAccessControlTriggerAsync(vehicle, camera, plateEvent);
                    
                    case "alarm":
                        return await ExecuteAlarmTriggerAsync(vehicle, camera, plateEvent);
                    
                    case "göz_ısığı":
                        return await ExecuteLightTriggerAsync(vehicle, camera, plateEvent);
                    
                    case "ses_uyarı":
                        return await ExecuteAudioTriggerAsync(vehicle, camera, plateEvent);
                    
                    default:
                        return false;
                }
            }
            catch (Exception ex)
            {
                OnError?.Invoke(this, ex);
                return false;
            }
        }

        /// <summary>
        /// Kapı açma / Geçiş kontrol tetiklemesi
        /// </summary>
        private async Task<bool> ExecuteAccessControlTriggerAsync(
            SubscriberVehicle vehicle,
            Camera camera,
            PlateRecognitionEvent plateEvent)
        {
            try
            {
                LogMessage($"Geçiş tetigi: {vehicle.Name} - {camera.CameraName}");
                
                // Rele kontrolü yapılacak (GPIO, HTTP endpoint, vb)
                // Örnek:
                // await _relayController.OpenGateAsync(camera.RelayPin);
                
                return true; // Başarılı
            }
            catch (Exception ex)
            {
                OnError?.Invoke(this, ex);
                return false;
            }
        }

        /// <summary>
        /// Alarm tetiklemesi
        /// </summary>
        private async Task<bool> ExecuteAlarmTriggerAsync(
            SubscriberVehicle vehicle,
            Camera camera,
            PlateRecognitionEvent plateEvent)
        {
            try
            {
                LogMessage($"Alarm tetigi: {vehicle.Name} - {camera.CameraName}");
                
                // Alarm cihazı kontrolü
                // Örnek:
                // await _alarmController.TriggerAlarmAsync(camera.AlarmPin);
                
                return true;
            }
            catch (Exception ex)
            {
                OnError?.Invoke(this, ex);
                return false;
            }
        }

        /// <summary>
        /// Işık (göz ışığı) tetiklemesi
        /// </summary>
        private async Task<bool> ExecuteLightTriggerAsync(
            SubscriberVehicle vehicle,
            Camera camera,
            PlateRecognitionEvent plateEvent)
        {
            try
            {
                LogMessage($"Işık tetigi: {vehicle.Name} - {camera.CameraName}");
                
                // LED/Işık kontrolü
                // Örnek:
                // await _lightController.FlashLightAsync(camera.LightPin, duration: 2000);
                
                return true;
            }
            catch (Exception ex)
            {
                OnError?.Invoke(this, ex);
                return false;
            }
        }

        /// <summary>
        /// Ses uyarı tetiklemesi
        /// </summary>
        private async Task<bool> ExecuteAudioTriggerAsync(
            SubscriberVehicle vehicle,
            Camera camera,
            PlateRecognitionEvent plateEvent)
        {
            try
            {
                LogMessage($"Ses uyarı tetigi: {vehicle.Name} - {camera.CameraName}");
                
                // Ses sistemi kontrolü
                // Örnek:
                // await _audioController.PlayToneAsync(camera.AudioPin, frequency: 1000);
                
                return true;
            }
            catch (Exception ex)
            {
                OnError?.Invoke(this, ex);
                return false;
            }
        }

        /// <summary>
        /// Event'i veritabanına kaydet
        /// </summary>
        private async Task LogEventToDatabaseAsync(TriggerResult result)
        {
            try
            {
                // TODO: Actual database implementation
                // _dbManager.LogVehicleEvent(result);
                
                LogMessage($"Event kaydedildi: {result.PlateNumber}");
            }
            catch (Exception ex)
            {
                OnError?.Invoke(this, ex);
            }
        }

        /// <summary>
        /// Log mesajı
        /// </summary>
        private void LogMessage(string message)
        {
            OnLog?.Invoke(this, $"[{DateTime.Now:HH:mm:ss}] {message}");
        }

        public void Dispose()
        {
            // Cleanup if needed
        }
    }

    /// <summary>
    /// Tetik sonucu
    /// </summary>
    public class TriggerResult
    {
        public string PlateNumber { get; set; }
        public float Confidence { get; set; }
        public DateTime DetectionTime { get; set; }
        public int CameraId { get; set; }
        public string CameraName { get; set; }
        public bool IsSubscriber { get; set; }
        public SubscriberVehicle VehicleInfo { get; set; }
        public bool TriggerExecuted { get; set; }
        public string Status { get; set; } // "Abone Değil", "Tetik Başarılı", "Tetik Başarısız", "Hata"
    }

    /// <summary>
    /// Abone araç bilgisi
    /// </summary>
    public class SubscriberVehicle
    {
        public string PlateNumber { get; set; }
        public string Name { get; set; }
        public string Phone { get; set; }
        public string Email { get; set; }
        public DateTime SubscriptionDate { get; set; }
        public bool IsActive { get; set; }
    }

    /// <summary>
    /// Tetik event'i args
    /// </summary>
    public class VehicleEventArgs : EventArgs
    {
        public string PlateNumber { get; set; }
        public string VehicleName { get; set; }
        public string Camera { get; set; }
        public string TriggerType { get; set; }
        public DateTime Timestamp { get; set; }
    }
}
