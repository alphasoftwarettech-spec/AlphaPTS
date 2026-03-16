using System;
using System.Collections.Generic;
using AlphaPTS.Models;

namespace AlphaPTS.Tests.Integration.Fixtures
{
    /// <summary>
    /// Test data factory for creating realistic test objects
    /// </summary>
    public static class TestData
    {
        private static int _cameraIdCounter = 1;
        private static int _plateIdCounter = 1;

        /// <summary>
        /// Create a test camera with default or custom values
        /// </summary>
        public static Camera CreateTestCamera(
            int? id = null,
            string name = null,
            string ipAddress = null,
            string brand = "RssCamera")
        {
            return new Camera
            {
                Id = id ?? (_cameraIdCounter++),
                Name = name ?? $"Test Camera {_cameraIdCounter}",
                IpAddress = ipAddress ?? "192.168.1.100",
                Username = "admin",
                Password = "12345",
                Channel = 1,
                Brand = brand,
                IsActive = true
            };
        }

        /// <summary>
        /// Create a test plate with default or custom values
        /// </summary>
        public static Plate CreateTestPlate(
            string plateNumber = null,
            string ownerName = null,
            bool isBlacklisted = false,
            string notes = null)
        {
            return new Plate
            {
                Id = _plateIdCounter++,
                PlateNumber = plateNumber ?? "ABC123",
                OwnerName = ownerName ?? "Test Owner",
                IsBlacklisted = isBlacklisted,
                Notes = notes,
                CreatedDate = DateTime.Now,
                IsActive = true
            };
        }

        /// <summary>
        /// Create a test plate recognition event
        /// </summary>
        public static PlateRecognitionEvent CreateTestPlateEvent(
            string plateNumber = null,
            string eventType = "Entry",
            int cameraChannel = 1)
        {
            return new PlateRecognitionEvent
            {
                PlateNumber = plateNumber ?? "ABC123",
                EventType = eventType,
                CameraChannel = cameraChannel,
                PlateImagePath = "/path/plate.jpg",
                VehicleImagePath = "/path/vehicle.jpg",
                EventTime = DateTime.Now,
                PlateColor = "White",
                VehicleColor = "Red",
                VehicleType = "Car"
            };
        }

        /// <summary>
        /// Create multiple test cameras
        /// </summary>
        public static List<Camera> CreateTestCameras(int count)
        {
            var cameras = new List<Camera>();
            for (int i = 0; i < count; i++)
            {
                cameras.Add(CreateTestCamera(null, $"Camera {i + 1}"));
            }
            return cameras;
        }

        /// <summary>
        /// Create multiple test plates
        /// </summary>
        public static List<Plate> CreateTestPlates(int count, bool includeBlacklisted = false)
        {
            var plates = new List<Plate>();
            
            for (int i = 0; i < count; i++)
            {
                bool isBlacklisted = includeBlacklisted && (i % 3 == 0); // Every 3rd is blacklisted
                plates.Add(CreateTestPlate(
                    plateNumber: $"PLT{i:D4}",
                    ownerName: $"Owner {i}",
                    isBlacklisted: isBlacklisted
                ));
            }
            
            return plates;
        }

        /// <summary>
        /// Create multiple plate recognition events
        /// </summary>
        public static List<PlateRecognitionEvent> CreateTestPlateEvents(int count)
        {
            var events = new List<PlateRecognitionEvent>();
            
            for (int i = 0; i < count; i++)
            {
                events.Add(CreateTestPlateEvent(
                    plateNumber: $"PLT{i:D4}",
                    eventType: (i % 2 == 0) ? "Entry" : "Exit"
                ));
            }
            
            return events;
        }

        /// <summary>
        /// Reset counters for fresh test runs
        /// </summary>
        public static void ResetCounters()
        {
            _cameraIdCounter = 1;
            _plateIdCounter = 1;
        }

        /// <summary>
        /// Create a realistic camera setup (multi-camera scenario)
        /// </summary>
        public static List<Camera> CreateRealisticCameraSetup()
        {
            return new List<Camera>
            {
                CreateTestCamera(1, "Entry Gate", "192.168.1.101", "RssCamera"),
                CreateTestCamera(2, "Exit Gate", "192.168.1.102", "RssCamera"),
                CreateTestCamera(3, "Parking Lot 1", "192.168.1.103", "Dahua"),
                CreateTestCamera(4, "Parking Lot 2", "192.168.1.104", "Dahua"),
            };
        }

        /// <summary>
        /// Create a realistic plate database (mix of subscribers and unknown)
        /// </summary>
        public static List<Plate> CreateRealisticPlateDatabase()
        {
            return new List<Plate>
            {
                CreateTestPlate("ABC123", "John Doe", false),
                CreateTestPlate("XYZ789", "Suspect Vehicle", true, "Wanted for theft"),
                CreateTestPlate("DEF456", "Jane Smith", false),
                CreateTestPlate("GHI012", "Blacklist Test", true, "Traffic violation"),
                CreateTestPlate("JKL345", "Regular User", false),
            };
        }
    }
}
