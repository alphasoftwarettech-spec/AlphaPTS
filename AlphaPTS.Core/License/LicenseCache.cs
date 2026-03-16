using System;
using System.IO;
using Newtonsoft.Json;

namespace AlphaPTS.License
{
    /// <summary>
    /// License cache system - Offline fallback
    /// Cache file: %AppData%\AlphaPTS\License\LicenseCache.json
    /// </summary>
    public class LicenseCache
    {
        [JsonProperty("licenseKey")]
        public string LicenseKey { get; set; }

        [JsonProperty("isValid")]
        public bool IsValid { get; set; }

        [JsonProperty("maxCameras")]
        public int MaxCameras { get; set; }

        [JsonProperty("supportEndDate")]
        public DateTime SupportEndDate { get; set; }

        [JsonProperty("lastVerifyDate")]
        public DateTime LastVerifyDate { get; set; }

        [JsonProperty("cacheExpireDate")]
        public DateTime CacheExpireDate { get; set; }

        [JsonProperty("activationCode")]
        public string ActivationCode { get; set; }

        [JsonProperty("machineId")]
        public string MachineId { get; set; }

        [JsonIgnore]
        public bool IsExpired => DateTime.Now > CacheExpireDate;

        [JsonIgnore]
        public bool IsLicenseExpired => DateTime.Now > SupportEndDate;

        [JsonIgnore]
        public int DaysUntilExpiry => (int)(SupportEndDate - DateTime.Now).TotalDays;

        private static readonly string CacheFilePath = Path.Combine(
            Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData),
            "AlphaPTS",
            "License",
            "LicenseCache.json"
        );

        private static readonly object LockObject = new object();

        static LicenseCache()
        {
            string cacheDir = Path.GetDirectoryName(CacheFilePath);
            if (!Directory.Exists(cacheDir))
            {
                Directory.CreateDirectory(cacheDir);
            }
        }

        /// <summary>
        /// Load license info from cache
        /// </summary>
        public static LicenseCache Load()
        {
            lock (LockObject)
            {
                try
                {
                    if (!File.Exists(CacheFilePath))
                    {
                        LicenseLogger.LogDebug("Cache file not found");
                        return null;
                    }

                    string json = File.ReadAllText(CacheFilePath);
                    var cache = JsonConvert.DeserializeObject<LicenseCache>(json);

                    if (cache.IsExpired)
                    {
                        LicenseLogger.LogWarning($"Cache expired at {cache.CacheExpireDate}");
                        return null;
                    }

                    LicenseLogger.LogDebug("Cache loaded successfully");
                    return cache;
                }
                catch (FileNotFoundException ex)
                {
                    LicenseLogger.LogError("Cache file not found", ex);
                    return null;
                }
                catch (JsonSerializationException ex)
                {
                    LicenseLogger.LogError("Cache JSON deserialization error", ex);
                    return null;
                }
                catch (IOException ex)
                {
                    LicenseLogger.LogError("Cache read error", ex);
                    return null;
                }
                catch (Exception ex)
                {
                    LicenseLogger.LogError("Cache load unexpected error", ex);
                    return null;
                }
            }
        }

        /// <summary>
        /// Save license info to cache (valid for 24 hours)
        /// </summary>
        public static void Save(LicenseCache cache)
        {
            lock (LockObject)
            {
                try
                {
                    cache.LastVerifyDate = DateTime.Now;
                    cache.CacheExpireDate = DateTime.Now.AddHours(24);

                    string json = JsonConvert.SerializeObject(cache, Newtonsoft.Json.Formatting.Indented);
                    File.WriteAllText(CacheFilePath, json);

                    LicenseLogger.LogDebug($"Cache saved, expires at {cache.CacheExpireDate}");
                }
                catch (JsonSerializationException ex)
                {
                    LicenseLogger.LogError("Cache serialization error", ex);
                }
                catch (IOException ex)
                {
                    LicenseLogger.LogError("Cache write error", ex);
                }
                catch (Exception ex)
                {
                    LicenseLogger.LogError("Cache save unexpected error", ex);
                }
            }
        }

        /// <summary>
        /// Delete cache file
        /// </summary>
        public static void Clear()
        {
            lock (LockObject)
            {
                try
                {
                    if (File.Exists(CacheFilePath))
                    {
                        File.Delete(CacheFilePath);
                        LicenseLogger.LogInfo("Cache cleared");
                    }
                }
                catch (IOException ex)
                {
                    LicenseLogger.LogError("Cache delete I/O error", ex);
                }
                catch (UnauthorizedAccessException ex)
                {
                    LicenseLogger.LogError("Cache delete access denied", ex);
                }
                catch (Exception ex)
                {
                    LicenseLogger.LogError("Cache clear unexpected error", ex);
                }
            }
        }

        /// <summary>
        /// Get full cache file path
        /// </summary>
        public static string GetCacheFilePath() => CacheFilePath;
    }
}
