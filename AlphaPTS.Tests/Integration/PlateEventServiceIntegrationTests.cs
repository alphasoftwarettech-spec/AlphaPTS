using System;
using System.Collections.Generic;
using System.Windows.Forms;
using Xunit;
using Moq;
using AlphaPTS.UI.Services;
using AlphaPTS.Core.Interfaces;
using AlphaPTS.Tests.Integration.Helpers;
using AlphaPTS.Tests.Integration.Fixtures;

namespace AlphaPTS.Tests.Integration
{
    /// <summary>
    /// Integration tests for PlateEventService with UI components
    /// Tests event processing with real UI control interactions
    /// </summary>
    public class PlateEventServiceIntegrationTests
    {
        private readonly FakeEventBus _eventBus;
        private readonly Mock<ILogger> _mockLogger;
        private readonly PlateEventService _service;

        public PlateEventServiceIntegrationTests()
        {
            _eventBus = new FakeEventBus();
            _mockLogger = new Mock<ILogger>();
            
            var stubRepo = new StubPlateRepository();
            _service = new PlateEventService(
                stubRepo,
                _mockLogger.Object,
                _eventBus);

            TestData.ResetCounters();
        }

        [Fact]
        public void ProcessPlateEvent_ValidEvent_ReturnsResult()
        {
            // Arrange
            var plateEvent = TestData.CreateTestPlateEvent("ABC123", "Entry", 1);

            // Act
            var result = _service.ProcessPlateEvent(plateEvent);

            // Assert
            Assert.NotNull(result);
            Assert.Equal("ABC123", result.PlateNumber);
            Assert.Equal("Entry", result.EventType);
        }

        [Fact]
        public void ProcessPlateEvent_MultipleEvents_AllPublished()
        {
            // Arrange
            var events = new[]
            {
                TestData.CreateTestPlateEvent("ABC123", "Entry", 1),
                TestData.CreateTestPlateEvent("DEF456", "Entry", 1),
                TestData.CreateTestPlateEvent("GHI789", "Entry", 1),
            };

            // Act
            foreach (var evt in events)
            {
                _service.ProcessPlateEvent(evt);
            }

            // Assert
            Assert.Equal(3, _eventBus.GetEventCount<AlphaPTS.Core.Infrastructure.Events.PlateDetectedEvent>());
        }

        [Fact]
        public void PlateEventPublished_EventBusReceives()
        {
            // Arrange
            var plateEvent = TestData.CreateTestPlateEvent("ABC123", "Entry", 1);

            // Act
            _service.ProcessPlateEvent(plateEvent);

            // Assert
            Assert.True(_eventBus.WasEventPublished<AlphaPTS.Core.Infrastructure.Events.PlateDetectedEvent>());
            var publishedEvent = _eventBus.GetLastPublishedEvent<AlphaPTS.Core.Infrastructure.Events.PlateDetectedEvent>();
            Assert.NotNull(publishedEvent);
            Assert.Equal("ABC123", publishedEvent.PlateNumber);
        }

        [Fact]
        public void RegisterUIComponents_PlateLabel_CanBeUpdated()
        {
            // Arrange
            var plateLabel = new Label();
            int cameraId = 1;
            
            _service.RegisterCameraPlateLabel(cameraId, plateLabel);

            // Act
            _service.UpdatePlateLabel(cameraId, "ABC123", 100);

            // Assert - Check label was updated
            Assert.NotNull(plateLabel.Text);
            Assert.Contains("ABC123", plateLabel.Text);
        }

        [Fact]
        public void RegisterVehicleImageBox_CanRetrieveImageBox()
        {
            // Arrange
            var imageBox = new PictureBox();
            int cameraId = 1;
            
            _service.RegisterVehicleImageBox(cameraId, imageBox);

            // Act
            var retrieved = _service.GetVehicleImageBox(cameraId);

            // Assert
            Assert.NotNull(retrieved);
            Assert.Same(imageBox, retrieved);
        }

        [Fact]
        public void ProcessPlateEvent_DifferentEventTypes_Tracked()
        {
            // Arrange
            var entryEvent = TestData.CreateTestPlateEvent("ABC123", "Entry", 1);
            var exitEvent = TestData.CreateTestPlateEvent("ABC123", "Exit", 1);

            // Act
            var entryResult = _service.ProcessPlateEvent(entryEvent);
            var exitResult = _service.ProcessPlateEvent(exitEvent);

            // Assert
            Assert.Equal("Entry", entryResult.EventType);
            Assert.Equal("Exit", exitResult.EventType);
            Assert.Equal(2, _eventBus.GetEventCount<AlphaPTS.Core.Infrastructure.Events.PlateDetectedEvent>());
        }

        [Fact]
        public void PlateEventProcessing_EventRaised_OnPlateProcessed()
        {
            // Arrange
            var plateEvent = TestData.CreateTestPlateEvent("ABC123", "Entry", 1);
            bool eventRaised = false;
            PlateProcessResult capturedResult = null;

            _service.OnPlateProcessed += (s, e) =>
            {
                eventRaised = true;
                capturedResult = e.Result;
            };

            // Act
            _service.ProcessPlateEvent(plateEvent);

            // Assert
            Assert.True(eventRaised);
            Assert.NotNull(capturedResult);
            Assert.Equal("ABC123", capturedResult.PlateNumber);
        }

        [Fact]
        public void CacheTimeout_ExitPlate_UsesExitTimeout()
        {
            // Arrange
            int entryTimeout = 10;
            int exitTimeout = 5;

            _service.IsDuplicatePlate("ABC123", "Exit", entryTimeout, exitTimeout);
            System.Threading.Thread.Sleep(1000); // Sleep 1 second

            // Act
            var isDuplicate = _service.IsDuplicatePlate("ABC123", "Exit", entryTimeout, exitTimeout);

            // Assert
            Assert.True(isDuplicate); // Should still be duplicate within 5 seconds
        }

        [Fact]
        public void ProcessManyPlates_NoMemoryIssues_StressTest()
        {
            // Arrange
            int plateCount = 100;
            var plateEvents = TestData.CreateTestPlateEvents(plateCount);
            int successCount = 0;

            // Act
            foreach (var evt in plateEvents)
            {
                var result = _service.ProcessPlateEvent(evt);
                if (result != null && !result.HasError)
                {
                    successCount++;
                }
            }

            // Assert
            Assert.Equal(plateCount, successCount);
            Assert.Equal(plateCount, _eventBus.GetEventCount<AlphaPTS.Core.Infrastructure.Events.PlateDetectedEvent>());
        }

        [Fact]
        public void GetCacheSize_MultipleOperations_Accurate()
        {
            // Arrange
            _service.ClearPlateCache();

            // Act & Assert
            Assert.Equal(0, _service.GetCacheSize());

            _service.IsDuplicatePlate("ABC123", "Entry", 5, 10);
            Assert.Equal(1, _service.GetCacheSize());

            _service.IsDuplicatePlate("DEF456", "Entry", 5, 10);
            Assert.Equal(2, _service.GetCacheSize());

            _service.ClearPlateCache();
            Assert.Equal(0, _service.GetCacheSize());
        }

        // Test helper
        private class StubPlateRepository : AlphaPTS.Data.PlateRepository
        {
            public StubPlateRepository() : base(null) { }
        }
    }
}
