using System;
using Xunit;
using Moq;
using AlphaPTS.UI.Services;
using AlphaPTS.Core.Interfaces;

namespace AlphaPTS.Tests
{
    public class PlateEventServiceTests
    {
        [Fact]
        public void PlateEventService_ConstructorWithNullPlateRepository_ThrowsArgumentNullException()
        {
            // Act & Assert
            Assert.Throws<ArgumentNullException>(() =>
            {
                new PlateEventService(null);
            });
        }

        [Fact]
        public void IsDuplicatePlate_FirstOccurrence_ReturnsFalse()
        {
            // Arrange
            var mockLogger = new Mock<ILogger>();
            var mockEventBus = new Mock<IEventBus>();

            var service = new PlateEventService(
                new TestPlateRepository(),
                mockLogger.Object,
                mockEventBus.Object);

            // Act
            var result = service.IsDuplicatePlate("ABC123", "Entry", 5, 10);

            // Assert
            Assert.False(result);
        }

        [Fact]
        public void IsDuplicatePlate_WithinTimeout_ReturnsTrue()
        {
            // Arrange
            var mockLogger = new Mock<ILogger>();
            var mockEventBus = new Mock<IEventBus>();

            var service = new PlateEventService(
                new TestPlateRepository(),
                mockLogger.Object,
                mockEventBus.Object);

            // Register plate
            var first = service.IsDuplicatePlate("ABC123", "Entry", 5, 10);
            System.Threading.Thread.Sleep(100); // Small delay

            // Act
            var second = service.IsDuplicatePlate("ABC123", "Entry", 5, 10);

            // Assert
            Assert.False(first);
            Assert.True(second);
        }

        [Fact]
        public void ClearPlateCache_EmptiesCache()
        {
            // Arrange
            var mockLogger = new Mock<ILogger>();
            var mockEventBus = new Mock<IEventBus>();

            var service = new PlateEventService(
                new TestPlateRepository(),
                mockLogger.Object,
                mockEventBus.Object);

            service.IsDuplicatePlate("ABC123", "Entry", 5, 10);
            service.IsDuplicatePlate("DEF456", "Entry", 5, 10);
            Assert.Equal(2, service.GetCacheSize());

            // Act
            service.ClearPlateCache();

            // Assert
            Assert.Equal(0, service.GetCacheSize());
        }

        [Fact]
        public void GetCacheSize_ReturnsCorrectCount()
        {
            // Arrange
            var mockLogger = new Mock<ILogger>();
            var mockEventBus = new Mock<IEventBus>();

            var service = new PlateEventService(
                new TestPlateRepository(),
                mockLogger.Object,
                mockEventBus.Object);

            service.ClearPlateCache();

            // Act
            service.IsDuplicatePlate("ABC123", "Entry", 5, 10);
            service.IsDuplicatePlate("DEF456", "Entry", 5, 10);
            var cacheSize = service.GetCacheSize();

            // Assert
            Assert.Equal(2, cacheSize);
        }

        [Fact]
        public void IsDuplicatePlate_ExitEventType_UsesExitTimeout()
        {
            // Arrange
            var mockLogger = new Mock<ILogger>();
            var mockEventBus = new Mock<IEventBus>();

            var service = new PlateEventService(
                new TestPlateRepository(),
                mockLogger.Object,
                mockEventBus.Object);

            // Register with 2 second exit timeout
            service.IsDuplicatePlate("XYZ789", "Exit", 5, 2);
            System.Threading.Thread.Sleep(1000);

            // Act
            var result = service.IsDuplicatePlate("XYZ789", "Exit", 5, 2);

            // Assert
            Assert.True(result); // Still duplicate within 2 seconds
        }

        [Fact]
        public void ProcessPlateEvent_WithValidEvent_ReturnsResult()
        {
            // Arrange
            var mockLogger = new Mock<ILogger>();
            var mockEventBus = new Mock<IEventBus>();

            var service = new PlateEventService(
                new TestPlateRepository(),
                mockLogger.Object,
                mockEventBus.Object);

            var plateEvent = new AlphaPTS.Models.PlateRecognitionEvent
            {
                PlateNumber = "ABC123",
                EventType = "Entry",
                CameraChannel = 1
            };

            // Act
            var result = service.ProcessPlateEvent(plateEvent);

            // Assert
            Assert.NotNull(result);
            Assert.Equal("ABC123", result.PlateNumber);
            Assert.Equal("Entry", result.EventType);
        }

        // Test repository implementation
        private class TestPlateRepository : AlphaPTS.Data.PlateRepository
        {
            public TestPlateRepository() : base(null)
            {
            }
        }
    }
}
