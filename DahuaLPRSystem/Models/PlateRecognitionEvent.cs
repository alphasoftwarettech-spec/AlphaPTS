using System;

namespace AlphaPTS.Models
{
    public class PlateRecognitionEvent
    {
        public string PlateNumber { get; set; }
        public string PlateColor { get; set; }
        public string PlateType { get; set; }
        public string VehicleColor { get; set; }
        public string VehicleType { get; set; }
        public int LaneNumber { get; set; }
        public DateTime EventTime { get; set; }
        public int CameraChannel { get; set; }
        public byte[] PlateImage { get; set; }
        public byte[] VehicleImage { get; set; }
        public string PlateImagePath { get; set; }
        public string VehicleImagePath { get; set; }
        public string EventTypeDesc { get; set; }
        public decimal Speed { get; set; }
        public string EventType { get; set; } = "Entry"; // Entry, Exit
        public string SnapId { get; set; } // RssCamera SnapId for matching split events
    }

    public class AccessDecision
    {
        public string PlateNumber { get; set; }
        public bool IsAuthorized { get; set; }
        public bool OpenBarrier { get; set; }
        public string Reason { get; set; }
        public ScenarioType Scenario { get; set; }
        public Quota Quota { get; set; }
        public int ProcessingTimeMs { get; set; }
    }
}
