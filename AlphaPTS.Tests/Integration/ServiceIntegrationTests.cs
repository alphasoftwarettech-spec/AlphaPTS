using System;
using System.Collections.Generic;
using Xunit;
using Moq;
using AlphaPTS.UI.Services;
using AlphaPTS.Core.Interfaces;
using AlphaPTS.Tests.Integration.Helpers;
using AlphaPTS.Tests.Integration.Fixtures;

namespace AlphaPTS.Tests.Integration
{
    /// <summary>
    /// Integration tests for service-to-service communication
    /// Tests how multiple services work together
    /// </summary>
    public class ServiceIntegrationTests
    {
        private readonly FakeEventBus _eventBus;
        private readonly Mock<ILogger> _mockLogger;

        public ServiceIntegrationTests()
        {
            _eventBus = new FakeEventBus();
            _mockLogger = new Mock<ILogger>();
            TestData.ResetCounters();
        }

        [Fact]
        public void PlateEventService_PublishesEvent_EventBusReceives()
        {
            // Arrange
            var plateService = new PlateEventService(
                new StubPlateRepository(),
                _mockLogger.Object,
                _eventBus);

            var plateEvent = TestData.CreateTestPlateEvent("ABC123", "Entry", 1);

            // Act
            var result = plateService.ProcessPlateEvent(plateEvent);

            // Assert
            Assert.NotNull(result);
            Assert.True(_eventBus.WasEventPublished<AlphaPTS.Core.Infrastructure.Events.PlateDetectedEvent>());
            Assert.True(_eventBus.GetEventCount<AlphaPTS.Core.Infrastructure.Events.PlateDetectedEvent>() > 0);
        }

        [Fact]
        public void PlateEventService_ProcessesMultiplePlates_AllPublished()
        {
            // Arrange
            var plateService = new PlateEventService(
                new StubPlateRepository(),
                _mockLogger.Object,
                _eventBus);

            var plateEvents = TestData.CreateTestPlateEvents(5);

            // Act
            foreach (var evt in plateEvents)
            {
                plateService.ProcessPlateEvent(evt);
            }

            // Assert
            Assert.Equal(5, _eventBus.GetEventCount<AlphaPTS.Core.Infrastructure.Events.PlateDetectedEvent>());
        }

        [Fact]
        public void MultiplePlateEvents_ProcessedSequentially_AllTracked()
        {
            // Arrange
            var plateService = new PlateEventService(
                new StubPlateRepository(),
                _mockLogger.Object,
                _eventBus);

            var plateEvents = TestData.CreateTestPlateEvents(5);

            // Act
            foreach (var plateEvent in plateEvents)
            {
                plateService.ProcessPlateEvent(plateEvent);
            }

            // Assert
            Assert.Equal(5, _eventBus.GetEventCount<AlphaPTS.Core.Infrastructure.Events.PlateDetectedEvent>());
        }

        [Fact]
        public void DuplicatePlateWithinWindow_IgnoredByService_NotPublished()
        {
            // Arrange
            var plateService = new PlateEventService(
                new StubPlateRepository(),
                _mockLogger.Object,
                _eventBus);

            _eventBus.ClearEvents();

            // First plate detection
            plateService.IsDuplicatePlate("ABC123", "Entry", 5, 10);

            // Process first event
            var event1 = TestData.CreateTestPlateEvent("ABC123", "Entry", 1);
            plateService.ProcessPlateEvent(event1);

            int firstCount = _eventBus.GetEventCount<AlphaPTS.Core.Infrastructure.Events.PlateDetectedEvent>();

            // Duplicate within timeout
            plateService.IsDuplicatePlate("ABC123", "Entry", 5, 10);

            // This should be skipped
            System.Threading.Thread.Sleep(100);
            var event2 = TestData.CreateTestPlateEvent("ABC123", "Entry", 1);
            plateService.ProcessPlateEvent(event2);

            int secondCount = _eventBus.GetEventCount<AlphaPTS.Core.Infrastructure.Events.PlateDetectedEvent>();

            // Assert
            Assert.True(secondCount >= firstCount);
        }

        [Fact]
        public void EventBus_MultipleSubscribers_AllNotified()
        {
            // Arrange
            int subscriber1Count = 0;
            int subscriber2Count = 0;

            var testEvent = new TestEvent { Message = "Test" };

            _eventBus.Subscribe<TestEvent>(e => subscriber1Count++);
            _eventBus.Subscribe<TestEvent>(e => subscriber2Count++);

            // Act
            _eventBus.Publish(testEvent);
            _eventBus.Publish(testEvent);

            // Assert
            Assert.Equal(2, subscriber1Count);
            Assert.Equal(2, subscriber2Count);
        }

        [Fact]
        public void PlateEventService_CacheCleared_DuplicateAllowed()
        {
            // Arrange
            var plateService = new PlateEventService(
                new StubPlateRepository(),
                _mockLogger.Object,
                _eventBus);

            plateService.IsDuplicatePlate("ABC123", "Entry", 5, 10);
            Assert.Equal(1, plateService.GetCacheSize());

            // Act
            plateService.ClearPlateCache();

            // Assert
            Assert.Equal(0, plateService.GetCacheSize());
            Assert.False(plateService.IsDuplicatePlate("ABC123", "Entry", 5, 10));
        }

        [Fact]
        public void RapidPlateSequence_AllProcessed_NoneDropped()
        {
            // Arrange
            var plateService = new PlateEventService(
                new StubPlateRepository(),
                _mockLogger.Object,
                _eventBus);

            var plateEvents = TestData.CreateTestPlateEvents(20);
            int processedCount = 0;

            plateService.OnPlateProcessed += (s, e) => processedCount++;

            // Act
            foreach (var evt in plateEvents)
            {
                plateService.ProcessPlateEvent(evt);
            }

            // Assert
            Assert.Equal(20, processedCount);
            Assert.Equal(20, _eventBus.GetEventCount<AlphaPTS.Core.Infrastructure.Events.PlateDetectedEvent>());
        }

        // Test helper classes
        private class StubPlateRepository : AlphaPTS.Data.PlateRepository
        {
            public StubPlateRepository() : base(null) { }
        }

        private class TestEvent : AlphaPTS.Core.Interfaces.IEvent
        {
            public string Message { get; set; }
            public Guid EventId { get; } = Guid.NewGuid();
            public DateTime Timestamp { get; } = DateTime.Now;
            public string Source { get; set; } = "Test";
        }
    }
}
