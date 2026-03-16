using System;
using System.Collections.Generic;
using System.Drawing;
using System.Windows.Forms;
using AlphaPTS.Core.Interfaces;
using AlphaPTS.Core.Infrastructure.Events;
using AlphaPTS.Models;
using AlphaPTS.Data;

namespace AlphaPTS.UI.Services
{
    /// <summary>
    /// Manages plate recognition events, duplicate detection, and UI updates
    /// Extracted from MainFormV2 for better separation of concerns
    /// </summary>
    public class PlateEventService
    {
        private readonly ILogger _logger;
        private readonly IEventBus _eventBus;
        private readonly PlateRepository _plateRepository;
        
        // Duplicate plate detection
        private readonly Dictionary<string, DateTime> _lastPlateTimestamps = new Dictionary<string, DateTime>();
        private readonly object _plateCacheLock = new object();
        
        // UI references
        private ListView _plateEventList;
        private readonly Dictionary<int, Label> _cameraPlateLabels = new Dictionary<int, Label>();
        private readonly Dictionary<int, PictureBox> _vehicleImageBoxes = new Dictionary<int, PictureBox>();
        
        // Events
        public event EventHandler<PlateProcessedEventArgs> OnPlateProcessed;
        public event EventHandler<BlacklistAlertEventArgs> OnBlacklistAlert;
        public event EventHandler OnPlateAddedToListView;
        
        public PlateEventService(
            PlateRepository plateRepository,
            ILogger logger = null,
            IEventBus eventBus = null)
        {
            _plateRepository = plateRepository ?? throw new ArgumentNullException(nameof(plateRepository));
            _logger = logger;
            _eventBus = eventBus;
        }
        
        #region UI Registration
        
        /// <summary>
        /// Register the plate event ListView
        /// </summary>
        public void RegisterPlateEventList(ListView listView)
        {
            _plateEventList = listView;
        }
        
        /// <summary>
        /// Register a camera's plate label
        /// </summary>
        public void RegisterCameraPlateLabel(int cameraId, Label label)
        {
            _cameraPlateLabels[cameraId] = label;
        }
        
        /// <summary>
        /// Register a camera's vehicle image box
        /// </summary>
        public void RegisterVehicleImageBox(int cameraId, PictureBox pictureBox)
        {
            _vehicleImageBoxes[cameraId] = pictureBox;
        }
        
        #endregion
        
        #region Plate Event Processing
        
        /// <summary>
        /// Check if plate is duplicate (within timeout window)
        /// </summary>
        public bool IsDuplicatePlate(string plateNumber, string eventType, int entryTimeoutSeconds, int exitTimeoutSeconds)
        {
            int timeoutSeconds = (eventType == "Exit" || eventType == "Çıkış") 
                ? exitTimeoutSeconds 
                : entryTimeoutSeconds;
            
            lock (_plateCacheLock)
            {
                if (_lastPlateTimestamps.TryGetValue(plateNumber, out var lastTime))
                {
                    if ((DateTime.Now - lastTime).TotalSeconds < timeoutSeconds)
                    {
                        _logger?.Debug($"[DUPLICATE] {plateNumber} - {timeoutSeconds}s içinde işlendi, atlanıyor");
                        return true;
                    }
                }
                
                _lastPlateTimestamps[plateNumber] = DateTime.Now;
            }
            return false;
        }
        
        /// <summary>
        /// Process a plate recognition event
        /// </summary>
        public PlateProcessResult ProcessPlateEvent(PlateRecognitionEvent e, string directionFilter = null)
        {
            var result = new PlateProcessResult
            {
                PlateNumber = e.PlateNumber,
                EventType = e.EventType,
                CameraChannel = e.CameraChannel,
                Timestamp = DateTime.Now
            };

            try
            {
                if (!string.IsNullOrEmpty(directionFilter) &&
                    !string.Equals(e.EventType, directionFilter, StringComparison.OrdinalIgnoreCase))
                {
                    _logger?.Debug($"[DIRECTION_FILTER] {e.PlateNumber} - EventType={e.EventType}, Filter={directionFilter}, Skipping");
                    result.IsFiltered = true;
                    return result;
                }

                // Get plate info from database
                var plate = _plateRepository.GetByPlateNumber(e.PlateNumber);
                result.IsSubscriber = plate != null;
                result.OwnerName = plate?.OwnerName ?? "Tanımsız";
                result.IsBlacklisted = plate?.IsBlacklisted ?? false;
                result.Notes = plate?.Notes;

                _logger?.Debug($"[PLATE] {e.PlateNumber} -> Subscriber={result.IsSubscriber}, Blacklisted={result.IsBlacklisted}");

                // Check blacklist
                if (result.IsBlacklisted)
                {
                    var alertArgs = new BlacklistAlertEventArgs
                    {
                        PlateNumber = e.PlateNumber,
                        OwnerName = result.OwnerName,
                        Notes = result.Notes,
                        CameraId = e.CameraChannel
                    };

                    OnBlacklistAlert?.Invoke(this, alertArgs);

                    _eventBus?.Publish(new BlacklistAlertEvent
                    {
                        PlateNumber = e.PlateNumber,
                        OwnerName = result.OwnerName,
                        Notes = result.Notes,
                        CameraId = e.CameraChannel
                    });
                }

                // Publish event
                _eventBus?.Publish(new PlateDetectedEvent
                {
                    CameraId = e.CameraChannel,
                    CameraChannel = e.CameraChannel,
                    PlateNumber = e.PlateNumber,
                    EventType = e.EventType,
                    IsSubscriber = result.IsSubscriber,
                    OwnerName = result.OwnerName,
                    PlateImagePath = e.PlateImagePath,
                    VehicleImagePath = e.VehicleImagePath
                });

                OnPlateProcessed?.Invoke(this, new PlateProcessedEventArgs { Result = result });
            }
            catch (NullReferenceException ex)
            {
                _logger?.Error($"[PLATE] NullReferenceException processing {e.PlateNumber}", ex);
                result.Error = "Null reference during processing";
            }
            catch (InvalidOperationException ex)
            {
                _logger?.Error($"[PLATE] InvalidOperationException processing {e.PlateNumber}", ex);
                result.Error = "Invalid operation during processing";
            }
            catch (Exception ex)
            {
                _logger?.Error($"[PLATE] Unexpected error processing {e.PlateNumber}", ex);
                result.Error = ex.Message;
            }

            return result;
        }
        
        #endregion
        
        #region UI Updates
        
        /// <summary>
        /// Update camera plate label
        /// </summary>
        public void UpdatePlateLabel(int cameraChannel, string plateNumber, int resetDelayMs = 5000)
        {
            if (!_cameraPlateLabels.TryGetValue(cameraChannel, out var label))
                return;
            
            if (label.InvokeRequired)
            {
                label.BeginInvoke(new Action(() => UpdatePlateLabelInternal(label, plateNumber, resetDelayMs)));
            }
            else
            {
                UpdatePlateLabelInternal(label, plateNumber, resetDelayMs);
            }
        }
        
        public void UpdatePlateStatusBar(int cameraChannel, string plateNumber, string ownerName = "", bool isSubscriber = false)
        {
            if (!_cameraPlateLabels.TryGetValue(cameraChannel, out var label))
                return;
            
            if (label.InvokeRequired)
            {
                label.BeginInvoke(new Action(() => UpdatePlateStatusBarInternal(cameraChannel, plateNumber, ownerName, isSubscriber)));
            }
            else
            {
                UpdatePlateStatusBarInternal(cameraChannel, plateNumber, ownerName, isSubscriber);
            }
        }

        private void UpdatePlateStatusBarInternal(int cameraChannel, string plateNumber, string ownerName, bool isSubscriber)
        {
            // Plaka label'ını güncelle
            if (_cameraPlateLabels.TryGetValue(cameraChannel, out var plateLabel))
            {
                plateLabel.Text = plateNumber;
            }
            
            // Parent'ı bul ve infoDictionary'den abone/durum label'larını al
            var vehicleBox = GetVehicleImageBox(cameraChannel);
            if (vehicleBox == null) return;
            
            var vehicleLayout = vehicleBox.Parent;
            var streamVehicleLayout = vehicleLayout?.Parent;
            var mainLayout = streamVehicleLayout?.Parent;
            var cameraPanel = mainLayout?.Parent;
            
            var infoDictionary = cameraPanel?.Tag as System.Collections.Generic.Dictionary<string, Control>;
            if (infoDictionary == null) return;
            
            // Araç Statüsü label'ını güncelle (SATIR 0, KOLON 2)
            // Eğer abone ise: "Ad Soyad Daire Blok" yazacak
            // Eğer sistemde kaydı yoksa: "Tanımsız" yazacak
            if (infoDictionary.TryGetValue("vehicleStatus", out var vehicleStatusControl) && vehicleStatusControl is Label vehicleStatusLabel)
            {
                vehicleStatusLabel.Text = isSubscriber ? (ownerName ?? "Bilinmiyor") : "Tanımsız";
            }
            
            // Saat label'ını güncelle (SATIR 1, KOLON 1) - her zaman mavi
            if (infoDictionary.TryGetValue("statusTime", out var timeControl) && timeControl is Label timeLabel)
            {
                timeLabel.Text = DateTime.Now.ToString("HH:mm:ss");
            }
            
            // Geçiş Statüsü label'ını güncelle (SATIR 1, KOLON 2)
            // "Geçiş Onaylandı" yazacak
            if (infoDictionary.TryGetValue("transitStatus", out var transitStatusControl) && transitStatusControl is Label transitStatusLabel)
            {
                transitStatusLabel.Text = "Geçiş Onaylandı";
            }
        }
        
        private void UpdatePlateLabelInternal(Label label, string plateNumber, int resetDelayMs)
        {
            label.Text = plateNumber;
            // Plaka panelde kalır, reset yapma
        }
        
        /// <summary>
        /// Add plate event to ListView
        /// </summary>
        public void AddToListView(PlateProcessResult result)
        {
            if (_plateEventList == null || _plateEventList.IsDisposed)
                return;
            
            if (_plateEventList.InvokeRequired)
            {
                _plateEventList.BeginInvoke(new Action(() => AddToListViewInternal(result)));
            }
            else
            {
                AddToListViewInternal(result);
            }
        }
        
        private void AddToListViewInternal(PlateProcessResult result)
        {
            bool isEntry = (result.EventType == "Entry" || result.EventType == "Giriş");
            string plateWithIcon = result.PlateNumber;  // Emoji kaldırıldı
            string direction = isEntry ? "GİRİŞ" : "ÇIKIŞ";
            string directionWithIcon = isEntry ? $"▼ {direction}" : $"▲ {direction}";
            string currentTime = result.Timestamp.ToString("HH:mm:ss");
            
            var item = new ListViewItem(new[] { plateWithIcon, result.OwnerName, directionWithIcon, currentTime });
            item.Tag = result;
            
            item.ForeColor = result.IsSubscriber 
                ? Color.FromArgb(39, 174, 96)   // Yeşil - Abone
                : Color.FromArgb(243, 156, 18); // Turuncu - Tanımsız
            
            _plateEventList.Items.Insert(0, item);
            
            // Limit list size
            while (_plateEventList.Items.Count > 100)
            {
                _plateEventList.Items.RemoveAt(_plateEventList.Items.Count - 1);
            }
            
            // Notify that a plate was added
            OnPlateAddedToListView?.Invoke(this, EventArgs.Empty);
        }
        
        /// <summary>
        /// Get vehicle image PictureBox for a camera
        /// </summary>
        public PictureBox GetVehicleImageBox(int cameraId)
        {
            return _vehicleImageBoxes.TryGetValue(cameraId, out var box) ? box : null;
        }
        
        #endregion
        
        #region Cache Management
        
        /// <summary>
        /// Clear duplicate plate cache
        /// </summary>
        public void ClearPlateCache()
        {
            lock (_plateCacheLock)
            {
                _lastPlateTimestamps.Clear();
            }
            _logger?.Info("[PLATE] Cache cleared");
        }
        
        /// <summary>
        /// Get cache size
        /// </summary>
        public int GetCacheSize()
        {
            lock (_plateCacheLock)
            {
                return _lastPlateTimestamps.Count;
            }
        }
        
        /// <summary>
        /// Draw timestamp overlay on vehicle image (blue stripe with plate, date, time, direction)
        /// ✅ Font size and stripe height are calculated based on image dimensions
        /// ✅ Giriş Kameraması için fontunu küçülten için cameraChannel parametresi eklendi
        /// </summary>
        public Bitmap AddTimestampOverlay(Bitmap vehicleImage, string plateNumber, string eventType, string versionInfo = "", int cameraChannel = -1)
        {
            if (vehicleImage == null)
                return null;
            
            try
            {
                // Create a copy to avoid modifying original
                Bitmap overlay = new Bitmap(vehicleImage.Width, vehicleImage.Height);
                using (Graphics g = Graphics.FromImage(overlay))
                {
                    // High quality rendering
                    g.SmoothingMode = System.Drawing.Drawing2D.SmoothingMode.AntiAlias;
                    g.TextRenderingHint = System.Drawing.Text.TextRenderingHint.ClearTypeGridFit;
                    
                    // Draw original image
                    g.DrawImage(vehicleImage, 0, 0);
                    
                    // ✅ DINAMIK BOYUTLANDIRMA: Resim boyutuna göre stripe ve font hesapla
                    // Stripe height: resim yüksekliğinin %15-18'i (minimum 85px, maximum 120px - DAHA BÜYÜK)
                    int stripeHeight = Math.Max(85, Math.Min(120, overlay.Height / 5));
                    int stripeTop = overlay.Height - stripeHeight;
                    
                    // ✅ FONT BOYUTU: Giriş Kamerası (channel 1) için küçük, diğerleri normal
                    // Giriş Kameraması çok küçük resim çekiyor, bu yüzden font daha küçük olmalı
                    float fontSize;
                    if (cameraChannel == 1 || cameraChannel == 0)  // Giriş Kameraması
                    {
                        fontSize = Math.Max(15f, Math.Min(25f, overlay.Width / 30f));  // 3 punto daha küçük: 15-25pt
                    }
                    else
                    {
                        fontSize = Math.Max(36f, Math.Min(54f, overlay.Width / 22f));  // Normal: 36-54pt
                    }
                    
                    // Blue background
                    using (Brush blueBrush = new SolidBrush(Color.FromArgb(0, 102, 204)))
                    {
                        g.FillRectangle(blueBrush, 0, stripeTop, overlay.Width, stripeHeight);
                    }
                    
                    // Format: "PLATE | HH:MM:SS DD.MM.YYYY | GİRİŞ/ÇIKIŞ"
                    bool isEntry = (eventType == "Entry" || eventType == "Giriş");
                    string direction = isEntry ? "GİRİŞ" : "ÇIKIŞ";
                    string timestamp = DateTime.Now.ToString("HH:mm:ss dd.MM.yyyy");
                    string overlayText = $"{plateNumber}  |  {timestamp}  |  {direction}";
                    if (!string.IsNullOrEmpty(versionInfo))
                        overlayText += $"  |  {versionInfo}";
                    
                    // Draw text in white with dynamic font size - SOLA HIZALA
                    using (Font font = new Font("Arial", fontSize, FontStyle.Bold))
                    using (Brush whiteBrush = new SolidBrush(Color.White))
                    {
                        // Text rect'i hesapla (SOLA HIZALANMIŞ)
                        StringFormat format = new StringFormat
                        {
                            Alignment = StringAlignment.Near,  // ✅ Sola hizala (Center → Near)
                            LineAlignment = StringAlignment.Center
                        };
                        
                        Rectangle textRect = new Rectangle(10, stripeTop, overlay.Width - 20, stripeHeight);  // 10px padding
                        g.DrawString(overlayText, font, whiteBrush, textRect, format);
                    }
                }
                
                return overlay;
            }
            catch (Exception ex)
            {
                _logger?.Error($"[TIMESTAMP_OVERLAY] Error adding overlay: {ex.Message}");
                return vehicleImage;  // Return original if error
            }
        }
        
        #endregion
    }
    
    #region Event Args & Result Classes
    
    public class PlateProcessResult
    {
        public string PlateNumber { get; set; }
        public string EventType { get; set; }
        public int CameraChannel { get; set; }
        public DateTime Timestamp { get; set; }
        public bool IsSubscriber { get; set; }
        public string OwnerName { get; set; }
        public bool IsBlacklisted { get; set; }
        public string Notes { get; set; }
        public string Error { get; set; }
        public bool IsFiltered { get; set; }
        public bool HasError => !string.IsNullOrEmpty(Error);
    }
    
    public class PlateProcessedEventArgs : EventArgs
    {
        public PlateProcessResult Result { get; set; }
    }
    
    public class BlacklistAlertEventArgs : EventArgs
    {
        public string PlateNumber { get; set; }
        public string OwnerName { get; set; }
        public string Notes { get; set; }
        public int CameraId { get; set; }
    }
    
    #endregion
}
