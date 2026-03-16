using System;
using AlphaPTS.Models;

namespace AlphaPTS.Services
{
    /// <summary>
    /// Tüm kamera markalarının (Dahua, Dayzip vb.) implemente etmesi gereken ortak arayüz
    /// </summary>
    public interface ICameraService : IDisposable
    {
        // Bağlantı durumları
        bool IsConnected { get; }
        bool IsPlayingLive { get; }
        bool IsSubscribedToEvents { get; }

        // Eventler
        event EventHandler<PlateRecognitionEvent> OnPlateRecognized;
        event EventHandler<string> OnConnectionStatusChanged;
        event EventHandler<Exception> OnError;

        // Temel işlemler
        bool Initialize();
        bool Login(Camera camera);
        bool Logout();

        // Canlı görüntü
        bool StartLiveView(IntPtr windowHandle, int channel = 0);
        bool StopLiveView();

        // Plaka olayları
        bool SubscribePlateRecognitionEvents(int channel = 0);
        bool StopPlateRecognitionEvents();

        // Bariyer kontrolü
        bool OpenBarrier(int channel, string plateNumber = "", bool momentary = true, int momentaryDurationMs = 5000);
        bool KeepRelayOpen(int channel);
        bool CloseRelay(int channel);

        // RTSP URL (canlı görüntü için)
        string GetRtspUrl(int channel = 0);

        // Snapshot (Yüksek Kaliteli Fotoğraf)
        byte[] GetHighResSnapshot(int channel = 0);
        bool SaveHighResSnapshot(string filePath, int channel = 0);

        // Zoom kontrol (1=in, -1=out)
        bool ZoomCamera(int channel, int direction);

        // Plaka yönetimi (Beyaz liste / Kara liste)
        bool AddPlateToWhiteList(string plateNumber, string ownerName = "");
        bool RemovePlateFromWhiteList(string plateNumber);
        int SyncAllPlatesToWhiteList(System.Collections.Generic.List<CameraPlateInfo> plates);
    }

    /// <summary>
    /// Kameraya gönderilecek plaka bilgisi (ICameraService için)
    /// </summary>
    public class CameraPlateInfo
    {
        public string PlateNumber { get; set; }
        public string OwnerName { get; set; }
        public DateTime? StartTime { get; set; }
        public DateTime? EndTime { get; set; }
        public string GroupId { get; set; } = "1"; // Varsayılan beyaz liste grubu
    }
}
