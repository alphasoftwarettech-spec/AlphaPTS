using System;
using System.IO;
using Newtonsoft.Json;

namespace AlphaPTS.Models
{
    public class SystemSettings
    {
        public int Id { get; set; }
        public string SettingKey { get; set; }
        public string SettingValue { get; set; }
        public string Description { get; set; }
        public DateTime UpdatedDate { get; set; }
    }

    public class AppSettings
      {
          private static AppSettings _instance;
          private static readonly object _lock = new object();

          public bool UnknownVehicleAutoOpen { get; set; }
          public bool KeyboardShortcutsEnabled { get; set; }
          public bool SaveImages { get; set; }
          public string ImagePath { get; set; }
          public int LogRetentionDays { get; set; }
          public bool AutoOpenBarrier { get; set; }
          public int BarrierOpenDuration { get; set; }
          public int EmergencyModeInterval { get; set; }  // Acil durum röle kontrol interval (ms)
          
          // ✨ Tanımsız Araç Periyodik Tetik
          public bool UnknownVehiclePeriodicTrigger { get; set; }
          public int UnknownVehicleTriggerInterval { get; set; }
          
          // ✨ Abone Araçları Tetik
          public bool SubscriberAutoTrigger { get; set; }
          public int SubscriberTriggerInterval { get; set; }
          
          // 🚫 Mükerrer Plaka Deduplikasyonu
          public int EntryDuplicatePlateTimeoutSeconds { get; set; }
          public int ExitDuplicatePlateTimeoutSeconds { get; set; }

          private AppSettings()
          {
              UnknownVehicleAutoOpen = false;
              KeyboardShortcutsEnabled = true;
              SaveImages = true;
              ImagePath = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData), "AlphaPTS", "Images");
              LogRetentionDays = 90;
              AutoOpenBarrier = true;
              BarrierOpenDuration = 7;
              EmergencyModeInterval = 500;  // Varsayılan 500ms
              
              // ✨ Yeni Settings
              UnknownVehiclePeriodicTrigger = false;
              UnknownVehicleTriggerInterval = 5000;  // 5 saniye
              SubscriberAutoTrigger = true;
              SubscriberTriggerInterval = 500;  // 500ms
              
              // 🚫 Mükerrer Plaka Deduplikasyonu (varsayılan 5 saniye)
              EntryDuplicatePlateTimeoutSeconds = 5;
              ExitDuplicatePlateTimeoutSeconds = 5;
              }

        public static AppSettings Instance
        {
            get
            {
                if (_instance == null)
                {
                    lock (_lock)
                    {
                        if (_instance == null)
                        {
                            _instance = new AppSettings();
                        }
                    }
                }
                return _instance;
            }
        }

        private static string GetConfigFilePath()
        {
            string configDir = Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "Ayarlar");
            if (!Directory.Exists(configDir))
                Directory.CreateDirectory(configDir);
            return Path.Combine(configDir, "AppSettings.json");
        }

        public void LoadFromDatabase()
        {
            try
            {
                string filePath = GetConfigFilePath();
                if (File.Exists(filePath))
                {
                    string json = File.ReadAllText(filePath);
                    var data = JsonConvert.DeserializeObject<dynamic>(json);
                    
                    if (data != null)
                    {
                        UnknownVehicleAutoOpen = data.UnknownVehicleAutoOpen ?? false;
                        KeyboardShortcutsEnabled = data.KeyboardShortcutsEnabled ?? true;
                        SaveImages = data.SaveImages ?? true;
                        ImagePath = data.ImagePath ?? Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData), "AlphaPTS", "Images");
                        LogRetentionDays = data.LogRetentionDays ?? 90;
                        AutoOpenBarrier = data.AutoOpenBarrier ?? true;
                        BarrierOpenDuration = data.BarrierOpenDuration ?? 7;
                        EmergencyModeInterval = data.EmergencyModeInterval ?? 500;
                        
                        // ✨ Yeni Settings
                         UnknownVehiclePeriodicTrigger = data.UnknownVehiclePeriodicTrigger ?? false;
                         UnknownVehicleTriggerInterval = data.UnknownVehicleTriggerInterval ?? 5000;
                         SubscriberAutoTrigger = data.SubscriberAutoTrigger ?? true;
                         SubscriberTriggerInterval = data.SubscriberTriggerInterval ?? 500;
                         
                         // 🚫 Mükerrer Plaka Deduplikasyonu
                         EntryDuplicatePlateTimeoutSeconds = data.EntryDuplicatePlateTimeoutSeconds ?? 5;
                         ExitDuplicatePlateTimeoutSeconds = data.ExitDuplicatePlateTimeoutSeconds ?? 5;
                        }
                        }
                        }
                        catch (Exception ex)
                        {
                            System.Diagnostics.Debug.WriteLine($"Settings load failed: {ex.Message}");
                        }
                        }

        public void SaveToDatabase()
        {
            try
            {
                string filePath = GetConfigFilePath();
                var data = new
                {
                    UnknownVehicleAutoOpen,
                    KeyboardShortcutsEnabled,
                    SaveImages,
                    ImagePath,
                    LogRetentionDays,
                    AutoOpenBarrier,
                    BarrierOpenDuration,
                    EmergencyModeInterval,
                    // ✨ Yeni Settings
                     UnknownVehiclePeriodicTrigger,
                     UnknownVehicleTriggerInterval,
                     SubscriberAutoTrigger,
                     SubscriberTriggerInterval,
                     // 🚫 Mükerrer Plaka Deduplikasyonu
                     EntryDuplicatePlateTimeoutSeconds,
                     ExitDuplicatePlateTimeoutSeconds
                    };
                    
                    string json = JsonConvert.SerializeObject(data, Formatting.Indented);
                File.WriteAllText(filePath, json);
            }
            catch (Exception ex)
            {
                System.Diagnostics.Debug.WriteLine($"Settings save failed: {ex.Message}");
            }
        }
    }

    public class UnknownVehicle
    {
        public long Id { get; set; }
        public string PlateNumber { get; set; }
        public DateTime FirstSeenDate { get; set; }
        public DateTime LastSeenDate { get; set; }
        public int OccurrenceCount { get; set; }
        public int CameraChannel { get; set; }
        public string PlateImagePath { get; set; }
        public string VehicleImagePath { get; set; }
        public string VehicleColor { get; set; }
        public string VehicleType { get; set; }
        public bool IsApproved { get; set; }
        public string ApprovedBy { get; set; }
        public DateTime? ApprovedDate { get; set; }
        public bool IsRejected { get; set; }
        public string Notes { get; set; }
    }
}
