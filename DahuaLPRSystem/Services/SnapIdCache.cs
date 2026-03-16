using System;
using System.Collections.Generic;
using System.Linq;

namespace AlphaPTS.Services
{
    /// <summary>
    /// RssCamera kameralarından gelen split event'leri eşleştirmek için SnapId cache.
    ///
    /// Sorun: RssCamera iki ayrı event gönderiyor:
    /// - Event 1: ai_snap_picture → Plaka (SnapId: "34HH9743")
    /// - Event 2: alarm_snap_data → Resim (img_data, img_id, SnapId)
    ///
    /// Çözüm: SnapId'ye göre plaka ve resim eşleştir.
    /// </summary>
    public class SnapIdCache
    {
        public class CacheEntry
        {
            public string PlateNumber { get; set; }
            public string CameraName { get; set; }
            public string ImageData { get; set; }
            public DateTime CreatedAt { get; set; }
            public string EventTypeDesc { get; set; }
        }

        private readonly Dictionary<string, CacheEntry> _cache = new Dictionary<string, CacheEntry>();
        private readonly int _timeoutSeconds;

        public SnapIdCache(int timeoutSeconds = 10)
        {
            _timeoutSeconds = timeoutSeconds;
        }

        public CacheEntry CachePlate(string snapId, string plateNumber, string cameraName, string eventTypeDesc)
        {
            if (string.IsNullOrWhiteSpace(snapId) || string.IsNullOrWhiteSpace(plateNumber))
                return null;

            lock (_cache)
            {
                var entry = GetOrCreateEntry(snapId);
                entry.PlateNumber = plateNumber;
                entry.CameraName = cameraName;
                entry.EventTypeDesc = eventTypeDesc;
                entry.CreatedAt = DateTime.Now;

                System.Diagnostics.Debug.WriteLine($"[SNAPID CACHE] Cached plate: {snapId} → {plateNumber} (Camera: {cameraName})");
                return entry;
            }
        }

        public CacheEntry CacheImage(string snapId, string imageData, string cameraName, string eventTypeDesc)
        {
            if (string.IsNullOrWhiteSpace(snapId) || string.IsNullOrWhiteSpace(imageData))
                return null;

            lock (_cache)
            {
                var entry = GetOrCreateEntry(snapId);
                entry.ImageData = imageData;
                entry.CameraName = cameraName;
                entry.EventTypeDesc = eventTypeDesc;
                entry.CreatedAt = DateTime.Now;

                System.Diagnostics.Debug.WriteLine($"[SNAPID CACHE] Cached image: {snapId} (Camera: {cameraName})");
                return entry;
            }
        }

        public bool TryRemoveEntry(string snapId, out CacheEntry entry)
        {
            lock (_cache)
            {
                if (!_cache.TryGetValue(snapId, out entry))
                    return false;

                if (IsExpired(entry))
                {
                    _cache.Remove(snapId);
                    entry = null;
                    return false;
                }

                _cache.Remove(snapId);
                return true;
            }
        }

        public void CleanupExpired()
        {
            lock (_cache)
            {
                var expiredKeys = _cache
                    .Where(kvp => IsExpired(kvp.Value))
                    .Select(kvp => kvp.Key)
                    .ToList();

                foreach (var key in expiredKeys)
                {
                    System.Diagnostics.Debug.WriteLine($"[SNAPID CACHE] Cleaned up expired entry: {key}");
                    _cache.Remove(key);
                }
            }
        }

        public int GetCacheSize()
        {
            lock (_cache)
            {
                return _cache.Count;
            }
        }

        public void Clear()
        {
            lock (_cache)
            {
                _cache.Clear();
                System.Diagnostics.Debug.WriteLine("[SNAPID CACHE] Cache cleared");
            }
        }

        private CacheEntry GetOrCreateEntry(string snapId)
        {
            if (!_cache.TryGetValue(snapId, out var entry))
            {
                entry = new CacheEntry();
                _cache[snapId] = entry;
            }

            entry.CreatedAt = DateTime.Now;
            return entry;
        }

        private bool IsExpired(CacheEntry entry)
        {
            return (DateTime.Now - entry.CreatedAt).TotalSeconds > _timeoutSeconds;
        }
    }
}
