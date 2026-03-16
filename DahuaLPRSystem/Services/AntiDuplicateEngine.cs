using System;
using System.Collections.Generic;
using System.Linq;

namespace AlphaPTS.Services
{
    public class AntiDuplicateEngine
    {
        private readonly Dictionary<string, PlateReadHistory> _plateHistory = new Dictionary<string, PlateReadHistory>();
        
        public int DuplicateWindowMinutes { get; set; } = 5;
        public bool EnableAntiDuplicate { get; set; } = true;

        public bool IsDuplicate(string plateNumber, int cameraId, string cameraType, out TimeSpan timeSinceLastRead)
        {
            timeSinceLastRead = TimeSpan.Zero;
            
            if (!EnableAntiDuplicate)
                return false;

            var key = $"{plateNumber}_{cameraId}";
            
            if (!_plateHistory.ContainsKey(key))
            {
                RegisterPlateRead(plateNumber, cameraId, cameraType);
                return false;
            }

            var history = _plateHistory[key];
            var elapsed = DateTime.Now - history.LastReadTime;
            timeSinceLastRead = elapsed;

            if (elapsed.TotalMinutes < DuplicateWindowMinutes)
            {
                history.DuplicateCount++;
                history.LastDuplicateTime = DateTime.Now;
                return true;
            }

            history.LastReadTime = DateTime.Now;
            history.TotalReadCount++;
            history.DuplicateCount = 0;
            return false;
        }

        public void RegisterPlateRead(string plateNumber, int cameraId, string cameraType)
        {
            var key = $"{plateNumber}_{cameraId}";
            
            if (_plateHistory.ContainsKey(key))
            {
                _plateHistory[key].LastReadTime = DateTime.Now;
                _plateHistory[key].TotalReadCount++;
            }
            else
            {
                _plateHistory[key] = new PlateReadHistory
                {
                    PlateNumber = plateNumber,
                    CameraId = cameraId,
                    CameraType = cameraType,
                    FirstReadTime = DateTime.Now,
                    LastReadTime = DateTime.Now,
                    TotalReadCount = 1
                };
            }
        }

        public void CleanupOldRecords()
        {
            var cutoffTime = DateTime.Now.AddMinutes(-DuplicateWindowMinutes * 2);
            var keysToRemove = _plateHistory
                .Where(x => x.Value.LastReadTime < cutoffTime)
                .Select(x => x.Key)
                .ToList();

            foreach (var key in keysToRemove)
            {
                _plateHistory.Remove(key);
            }
        }

        public PlateReadHistory GetHistory(string plateNumber, int cameraId)
        {
            var key = $"{plateNumber}_{cameraId}";
            return _plateHistory.ContainsKey(key) ? _plateHistory[key] : null;
        }

        public List<PlateReadHistory> GetAllHistory()
        {
            return _plateHistory.Values.OrderByDescending(x => x.LastReadTime).ToList();
        }

        public int GetActiveRecordsCount()
        {
            return _plateHistory.Count;
        }

        public string GetStatusReport()
        {
            var report = "Anti-Duplicate Durum:\n";
            report += $"- Aktif Kayıt: {_plateHistory.Count}\n";
            report += $"- Mükerrer Pencere: {DuplicateWindowMinutes} dakika\n";
            report += $"- Durum: {(EnableAntiDuplicate ? "Aktif ✅" : "Pasif ❌")}\n";
            
            var recentDuplicates = _plateHistory.Values
                .Where(x => x.DuplicateCount > 0 && 
                           (DateTime.Now - x.LastDuplicateTime.Value).TotalMinutes < DuplicateWindowMinutes)
                .OrderByDescending(x => x.DuplicateCount)
                .Take(5)
                .ToList();

            if (recentDuplicates.Any())
            {
                report += $"\n📋 Son Mükerrer Okumalar:\n";
                foreach (var dup in recentDuplicates)
                {
                    report += $"  - {dup.PlateNumber} (Kamera {dup.CameraId}): {dup.DuplicateCount} tekrar\n";
                }
            }

            return report;
        }
    }

    public class PlateReadHistory
    {
        public string PlateNumber { get; set; }
        public int CameraId { get; set; }
        public string CameraType { get; set; }
        public DateTime FirstReadTime { get; set; }
        public DateTime LastReadTime { get; set; }
        public DateTime? LastDuplicateTime { get; set; }
        public int TotalReadCount { get; set; }
        public int DuplicateCount { get; set; }
    }
}
