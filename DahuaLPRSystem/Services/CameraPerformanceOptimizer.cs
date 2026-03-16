using System;
using System.Collections.Generic;
using System.Linq;

namespace AlphaPTS.Services
{
    public class CameraPerformanceOptimizer
    {
        private readonly Dictionary<string, int> _ipUsageCount = new Dictionary<string, int>();
        private readonly Dictionary<int, DateTime> _lastFrameTime = new Dictionary<int, DateTime>();
        
        // Ayarlar
        public int MaxFrameRate { get; set; } = 10; // FPS limit (10 FPS yeterli)
        public int MaxConnectionsPerIP { get; set; } = 1; // Aynı IP'ye max 1 bağlantı
        public bool EnableFrameSkipping { get; set; } = true;
        
        /// <summary>
        /// Aynı IP'den çok fazla bağlantı var mı kontrol et
        /// </summary>
        public bool CanConnectToIP(string ipAddress)
        {
            if (!_ipUsageCount.ContainsKey(ipAddress))
            {
                _ipUsageCount[ipAddress] = 0;
            }
            
            return _ipUsageCount[ipAddress] < MaxConnectionsPerIP;
        }
        
        /// <summary>
        /// IP kullanımını artır
        /// </summary>
        public void RegisterIPUsage(string ipAddress)
        {
            if (!_ipUsageCount.ContainsKey(ipAddress))
            {
                _ipUsageCount[ipAddress] = 0;
            }
            
            _ipUsageCount[ipAddress]++;
        }
        
        /// <summary>
        /// IP kullanımını azalt
        /// </summary>
        public void UnregisterIPUsage(string ipAddress)
        {
            if (_ipUsageCount.ContainsKey(ipAddress))
            {
                _ipUsageCount[ipAddress]--;
                
                if (_ipUsageCount[ipAddress] <= 0)
                {
                    _ipUsageCount.Remove(ipAddress);
                }
            }
        }
        
        /// <summary>
        /// Frame'i render edebilir miyiz? (FPS limiti)
        /// </summary>
        public bool ShouldRenderFrame(int cameraId)
        {
            if (!EnableFrameSkipping)
                return true;
            
            var now = DateTime.Now;
            
            if (!_lastFrameTime.ContainsKey(cameraId))
            {
                _lastFrameTime[cameraId] = now;
                return true;
            }
            
            var elapsed = (now - _lastFrameTime[cameraId]).TotalMilliseconds;
            var minInterval = 1000.0 / MaxFrameRate; // ms per frame
            
            if (elapsed >= minInterval)
            {
                _lastFrameTime[cameraId] = now;
                return true;
            }
            
            return false;
        }
        
        /// <summary>
        /// Duplicate IP'leri tespit et
        /// </summary>
        public Dictionary<string, int> GetDuplicateIPReport()
        {
            return _ipUsageCount
                .Where(x => x.Value > 1)
                .ToDictionary(x => x.Key, x => x.Value);
        }
        
        /// <summary>
        /// Memory kullanımını al
        /// </summary>
        public long GetMemoryUsageKB()
        {
            var process = System.Diagnostics.Process.GetCurrentProcess();
            return process.WorkingSet64 / 1024;
        }
        
        /// <summary>
        /// Performans raporu
        /// </summary>
        public string GetPerformanceReport()
        {
            var duplicates = GetDuplicateIPReport();
            var memoryMB = GetMemoryUsageKB() / 1024;
            
            var report = $"Performans Raporu:\n";
            report += $"- Memory: {memoryMB} MB\n";
            report += $"- Aktif IP: {_ipUsageCount.Count}\n";
            report += $"- FPS Limit: {MaxFrameRate}\n";
            
            if (duplicates.Count > 0)
            {
                report += $"\n⚠️ UYARI: Duplicate IP'ler:\n";
                foreach (var dup in duplicates)
                {
                    report += $"  - {dup.Key}: {dup.Value} bağlantı\n";
                }
            }
            
            return report;
        }
    }
}
