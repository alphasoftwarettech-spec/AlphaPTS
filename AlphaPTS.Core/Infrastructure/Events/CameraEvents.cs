using System;
using AlphaPTS.Core.Interfaces;

namespace AlphaPTS.Core.Infrastructure.Events
{
    /// <summary>
    /// Event fired when camera connection status changes
    /// </summary>
    public class CameraStatusChangedEvent : EventBase
    {
        public int CameraId { get; set; }
        public string CameraName { get; set; }
        public CameraConnectionStatus Status { get; set; }
        public string StatusMessage { get; set; }
        
        public CameraStatusChangedEvent() : base("Camera") { }
        
        public CameraStatusChangedEvent(int cameraId, CameraConnectionStatus status) : base("Camera")
        {
            CameraId = cameraId;
            Status = status;
        }
    }
    
    /// <summary>
    /// Camera connection status enumeration
    /// </summary>
    public enum CameraConnectionStatus
    {
        Disconnected,
        Connecting,
        Connected,
        Error,
        Reconnecting
    }
    
    /// <summary>
    /// Event fired when stream starts/stops
    /// </summary>
    public class StreamStatusChangedEvent : EventBase
    {
        public int CameraId { get; set; }
        public bool IsStreaming { get; set; }
        public string StreamUrl { get; set; }
        public string ErrorMessage { get; set; }
        
        public StreamStatusChangedEvent() : base("Stream") { }
    }
    
    /// <summary>
    /// Event fired when emergency mode is toggled
    /// </summary>
    public class EmergencyModeEvent : EventBase
    {
        public bool IsActive { get; set; }
        public string ActivatedBy { get; set; }
        
        public EmergencyModeEvent() : base("Emergency") { }
        
        public EmergencyModeEvent(bool isActive, string activatedBy = null) : base("Emergency")
        {
            IsActive = isActive;
            ActivatedBy = activatedBy ?? "System";
        }
    }
}
