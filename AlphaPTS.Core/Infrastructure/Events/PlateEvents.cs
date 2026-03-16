using System;
using AlphaPTS.Core.Interfaces;

namespace AlphaPTS.Core.Infrastructure.Events
{
    /// <summary>
    /// Event fired when a license plate is detected
    /// </summary>
    public class PlateDetectedEvent : EventBase
    {
        public int CameraId { get; set; }
        public int CameraChannel { get; set; }
        public string PlateNumber { get; set; }
        public string EventType { get; set; } // "Entry" or "Exit"
        public bool IsSubscriber { get; set; }
        public string OwnerName { get; set; }
        public byte[] PlateImage { get; set; }
        public byte[] VehicleImage { get; set; }
        public string PlateImagePath { get; set; }
        public string VehicleImagePath { get; set; }
        
        public PlateDetectedEvent() : base("PlateRecognition") { }
        
        public PlateDetectedEvent(int cameraId, string plateNumber) : base("PlateRecognition")
        {
            CameraId = cameraId;
            PlateNumber = plateNumber;
        }
    }
    
    /// <summary>
    /// Event fired when barrier is opened/closed
    /// </summary>
    public class BarrierActionEvent : EventBase
    {
        public int CameraId { get; set; }
        public int Channel { get; set; }
        public string PlateNumber { get; set; }
        public bool IsOpen { get; set; }
        public string Reason { get; set; } // "Subscriber", "Manual", "Emergency"
        
        public BarrierActionEvent() : base("Barrier") { }
    }
    
    /// <summary>
    /// Event fired when a blacklisted vehicle is detected
    /// </summary>
    public class BlacklistAlertEvent : EventBase
    {
        public string PlateNumber { get; set; }
        public string OwnerName { get; set; }
        public string Notes { get; set; }
        public int CameraId { get; set; }
        
        public BlacklistAlertEvent() : base("Blacklist") { }
    }
    
    /// <summary>
    /// Event fired when unknown vehicle detected
    /// </summary>
    public class UnknownVehicleEvent : EventBase
    {
        public string PlateNumber { get; set; }
        public int CameraId { get; set; }
        public int CameraChannel { get; set; }
        public byte[] VehicleImage { get; set; }
        public string VehicleImagePath { get; set; }
        
        public UnknownVehicleEvent() : base("UnknownVehicle") { }
    }
}
