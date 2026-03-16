using System;
using System.Collections.Generic;
using System.Diagnostics;
using Xunit;
using Moq;
using AlphaPTS.UI.Services;
using AlphaPTS.Core.Interfaces;
using AlphaPTS.Tests.Integration.Helpers;
using AlphaPTS.Tests.Integration.Fixtures;

namespace AlphaPTS.Tests.Integration
{
    /// <summary>
    /// Performance tests for PlateEventService
    /// Verifies that service can handle realistic load
    /// </summary>
    public class PerformanceTests
    {
        private readonly FakeEventBus _eventBus;
        private readonly Mock<ILogger> _mockLogger;

        public PerformanceTests()
        {
            _eventBus = new FakeEventBus();
            _mockLogger = new Mock<ILogger>();
            TestData.ResetCounters();
        }

        [Fact]
        public void ProcessPlates_100Plates_CompleteInUnder1Second()
        {
            // Arrange
            var service = new PlateEventService(
                new StubPlateRepository(),
                _mockLogger.Object,
                _eventBus);

            var plateEvents = TestData.CreateTestPlateEvents(100);
            var sw = Stopwatch.StartNew();

            // Act
            foreach (var evt in plateEvents)
            {
                service.ProcessPlateEvent(evt);
            }
            sw.Stop();

            // Assert
            Assert.True(sw.ElapsedMilliseconds < 1000,
                $"Processing 100 plates took {sw.ElapsedMilliseconds}ms (should be < 1000ms)");
        }

        [Fact]
        public void ProcessPlates_500Plates_CompleteInUnder5Seconds()
        {
            // Arrange
            var service = new PlateEventService(
                new StubPlateRepository(),
                _mockLogger.Object,
                _eventBus);

            var plateEvents = TestData.CreateTestPlateEvents(500);
            var sw = Stopwatch.StartNew();

            // Act
            foreach (var evt in plateEvents)
            {
                service.ProcessPlateEvent(evt);
            }
            sw.Stop();

            // Assert
            Assert.True(sw.ElapsedMilliseconds < 5000,
                $"Processing 500 plates took {sw.ElapsedMilliseconds}ms (should be < 5000ms)");
        }

        [Fact]
        public void DuplicateDetection_1000Checks_CompleteInUnder500ms()
        {
            // Arrange
            var service = new PlateEventService(
                new StubPlateRepository(),
                _mockLogger.Object,
                _eventBus);

            var sw = Stopwatch.StartNew();

            // Act
            for (int i = 0; i < 1000; i++)
            {
                string plateNumber = $"PLT{i % 100:D3}"; // Reuse plate numbers
                service.IsDuplicatePlate(plateNumber, "Entry", 5, 10);
            }
            sw.Stop();

            // Assert
            Assert.True(sw.ElapsedMilliseconds < 500,
                $"1000 duplicate checks took {sw.ElapsedMilliseconds}ms (should be < 500ms)");
        }

        [Fact]
        public void CacheOperations_LargeCache_StillFast()
        {
            // Arrange
            var service = new PlateEventService(
                new StubPlateRepository(),
                _mockLogger.Object,
                _eventBus);

            // Populate cache
            for (int i = 0; i < 1000; i++)
            {
                service.IsDuplicatePlate($"PLT{i:D4}", "Entry", 5, 10);
            }

            var sw = Stopwatch.StartNew();

            // Act - Clear large cache
            service.ClearPlateCache();
            sw.Stop();

            // Assert
            Assert.Equal(0, service.GetCacheSize());
            Assert.True(sw.ElapsedMilliseconds < 100,
                $"Clearing 1000 items took {sw.ElapsedMilliseconds}ms (should be < 100ms)");
        }

        [Fact]
        public void EventBusPublishing_1000Events_AllDelivered()
        {
            // Arrange
            var eventBus = new FakeEventBus();
            int receivedCount = 0;

            eventBus.Subscribe<TestEvent>(e => receivedCount++);

            var sw = Stopwatch.StartNew();

            // Act
            for (int i = 0; i < 1000; i++)
            {
                eventBus.Publish(new TestEvent { Id = i });
            }
            sw.Stop();

            // Assert
            Assert.Equal(1000, receivedCount);
            Assert.True(sw.ElapsedMilliseconds < 500,
                $"Publishing 1000 events took {sw.ElapsedMilliseconds}ms");
        }

        [Fact]
        public void RapidSequentialPlateDetection_100Plates_Throughput()
        {
            // Arrange
            var service = new PlateEventService(
                new StubPlateRepository(),
                _mockLogger.Object,
                _eventBus);

            var plateEvents = TestData.CreateTestPlateEvents(100);
            var sw = Stopwatch.StartNew();

            // Act
            foreach (var evt in plateEvents)
            {
                service.ProcessPlateEvent(evt);
            }
            sw.Stop();

            double throughput = 100.0 / (sw.ElapsedMilliseconds / 1000.0);

            // Assert
            Assert.True(sw.ElapsedMilliseconds < 1000);
            Assert.True(throughput > 50, // At least 50 plates/second
                $"Throughput: {throughput:F0} plates/sec (expected > 50)");
        }

        [Fact]
        public void MemoryStability_RepeatedOperations_NoLeaks()
        {
            // Arrange
            var service = new PlateEventService(
                new StubPlateRepository(),
                _mockLogger.Object,
                _eventBus);

            long initialMemory = GC.GetTotalMemory(true);

            // Act - Do many operations
            for (int iteration = 0; iteration < 10; iteration++)
            {
                var events = TestData.CreateTestPlateEvents(50);
                foreach (var evt in events)
                {
                    service.ProcessPlateEvent(evt);
                }
                service.ClearPlateCache();
            }

            long finalMemory = GC.GetTotalMemory(true);
            long memoryIncrease = (finalMemory - initialMemory) / 1024 / 1024; // In MB

            // Assert
            Assert.True(memoryIncrease < 50,
                $"Memory increased by {memoryIncrease}MB (should be < 50MB)");
        }

        // Test helpers
        private class StubPlateRepository : AlphaPTS.Data.PlateRepository
        {
            public StubPlateRepository() : base(null) { }
        }

        private class TestEvent : AlphaPTS.Core.Interfaces.IEvent
        {
            public int Id { get; set; }
            public Guid EventId { get; } = Guid.NewGuid();
            public DateTime Timestamp { get; } = DateTime.Now;
            public string Source { get; set; } = "Test";
        }
    }
}
