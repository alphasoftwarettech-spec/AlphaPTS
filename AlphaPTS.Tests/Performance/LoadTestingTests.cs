using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Linq;
using System.Threading.Tasks;
using Xunit;
using Moq;
using AlphaPTS.UI.Services;
using AlphaPTS.Core.Interfaces;
using AlphaPTS.Tests.Integration.Helpers;
using AlphaPTS.Tests.Integration.Fixtures;

namespace AlphaPTS.Tests.Performance
{
    /// <summary>
    /// Load testing and stress testing
    /// Verifies system behavior under realistic loads
    /// </summary>
    public class LoadTestingTests
    {
        [Fact]
        public void PlateProcessing_1000Plates_UnderFiveSeconds()
        {
            // Arrange
            var service = new PlateEventService(
                new StubPlateRepository(),
                new Mock<ILogger>().Object,
                new FakeEventBus());

            var plateEvents = TestData.CreateTestPlateEvents(1000);
            var sw = Stopwatch.StartNew();

            // Act
            foreach (var evt in plateEvents)
            {
                service.ProcessPlateEvent(evt);
            }
            sw.Stop();

            // Assert
            Assert.True(sw.ElapsedMilliseconds < 5000,
                $"Processing 1000 plates took {sw.ElapsedMilliseconds}ms (should be < 5000ms)");
        }

        [Fact]
        public void PlateProcessing_2000Plates_UnderTenSeconds()
        {
            // Arrange
            var service = new PlateEventService(
                new StubPlateRepository(),
                new Mock<ILogger>().Object,
                new FakeEventBus());

            var plateEvents = TestData.CreateTestPlateEvents(2000);
            var sw = Stopwatch.StartNew();

            // Act
            foreach (var evt in plateEvents)
            {
                service.ProcessPlateEvent(evt);
            }
            sw.Stop();

            // Assert
            Assert.True(sw.ElapsedMilliseconds < 10000,
                $"Processing 2000 plates took {sw.ElapsedMilliseconds}ms (should be < 10000ms)");

            // Calculate throughput
            double throughput = 2000.0 / (sw.ElapsedMilliseconds / 1000.0);
            Assert.True(throughput > 100, $"Throughput {throughput:F0} plates/sec (expected > 100)");
        }

        [Fact]
        public void DuplicateDetection_LoadTest_10000Checks()
        {
            // Arrange
            var service = new PlateEventService(
                new StubPlateRepository(),
                new Mock<ILogger>().Object,
                new FakeEventBus());

            var sw = Stopwatch.StartNew();

            // Act
            for (int i = 0; i < 10000; i++)
            {
                string plateNumber = $"PLT{i % 1000:D4}";
                service.IsDuplicatePlate(plateNumber, "Entry", 5, 10);
            }
            sw.Stop();

            // Assert
            Assert.True(sw.ElapsedMilliseconds < 5000,
                $"10000 duplicate checks took {sw.ElapsedMilliseconds}ms (should be < 5000ms)");

            double throughput = 10000.0 / (sw.ElapsedMilliseconds / 1000.0);
            Assert.True(throughput > 2000,
                $"Throughput {throughput:F0} checks/sec (expected > 2000)");
        }

        [Fact]
        public void EventBusPublishing_LoadTest_5000Events()
        {
            // Arrange
            var eventBus = new FakeEventBus();
            int receivedCount = 0;

            eventBus.Subscribe<TestLoadEvent>(e => receivedCount++);

            var sw = Stopwatch.StartNew();

            // Act
            for (int i = 0; i < 5000; i++)
            {
                var evt = new TestLoadEvent { Id = i };
                eventBus.Publish(evt);
            }
            sw.Stop();

            // Assert
            Assert.Equal(5000, receivedCount);
            Assert.True(sw.ElapsedMilliseconds < 5000,
                $"Publishing 5000 events took {sw.ElapsedMilliseconds}ms (should be < 5000ms)");

            double throughput = 5000.0 / (sw.ElapsedMilliseconds / 1000.0);
            Assert.True(throughput > 1000,
                $"Throughput {throughput:F0} events/sec (expected > 1000)");
        }

        [Fact]
        public void ConcurrentPlateProcessing_LoadTest_ParallelLoad()
        {
            // Arrange
            var service = new PlateEventService(
                new StubPlateRepository(),
                new Mock<ILogger>().Object,
                new FakeEventBus());

            int successCount = 0;
            int errorCount = 0;
            object lockObj = new object();

            var sw = Stopwatch.StartNew();

            // Act - Process 500 plates in parallel
            Parallel.For(0, 500, new ParallelOptions { MaxDegreeOfParallelism = 10 }, i =>
            {
                try
                {
                    var evt = TestData.CreateTestPlateEvent($"PLT{i:D4}", "Entry", 1);
                    service.ProcessPlateEvent(evt);
                    
                    lock (lockObj)
                    {
                        successCount++;
                    }
                }
                catch
                {
                    lock (lockObj)
                    {
                        errorCount++;
                    }
                }
            });
            sw.Stop();

            // Assert
            Assert.Equal(0, errorCount);
            Assert.Equal(500, successCount);
            Assert.True(sw.ElapsedMilliseconds < 3000,
                $"Parallel processing 500 plates took {sw.ElapsedMilliseconds}ms (should be < 3000ms)");
        }

        [Fact]
        public void PeakLoad_Simulation_500PlatesPerSecond()
        {
            // Arrange
            var service = new PlateEventService(
                new StubPlateRepository(),
                new Mock<ILogger>().Object,
                new FakeEventBus());

            int processedCount = 0;
            var errors = new List<string>();
            object lockObj = new object();

            var sw = Stopwatch.StartNew();

            // Act - Simulate peak load: 500 plates over 1 second
            Parallel.For(0, 500, new ParallelOptions { MaxDegreeOfParallelism = 20 }, i =>
            {
                try
                {
                    var evt = TestData.CreateTestPlateEvent($"PLT{i:D4}", "Entry", (i % 4) + 1);
                    var result = service.ProcessPlateEvent(evt);

                    lock (lockObj)
                    {
                        processedCount++;
                    }
                }
                catch (Exception ex)
                {
                    lock (lockObj)
                    {
                        errors.Add(ex.Message);
                    }
                }
            });
            sw.Stop();

            // Assert
            Assert.Empty(errors);
            Assert.Equal(500, processedCount);
            Assert.True(sw.ElapsedMilliseconds < 2000,
                $"Peak load test took {sw.ElapsedMilliseconds}ms (should be < 2000ms)");
        }

        [Fact]
        public async Task SustainedLoad_Test_ContinuousProcessing()
        {
            // Arrange
            var service = new PlateEventService(
                new StubPlateRepository(),
                new Mock<ILogger>().Object,
                new FakeEventBus());

            int totalProcessed = 0;
            int errorCount = 0;
            object lockObj = new object();

            var sw = Stopwatch.StartNew();

            // Act - Process continuously for specified duration
            await Task.Run(() =>
            {
                for (int i = 0; i < 2000; i++)
                {
                    try
                    {
                        var evt = TestData.CreateTestPlateEvent($"PLT{i % 100:D3}", "Entry", 1);
                        service.ProcessPlateEvent(evt);

                        lock (lockObj)
                        {
                            totalProcessed++;
                        }
                    }
                    catch
                    {
                        lock (lockObj)
                        {
                            errorCount++;
                        }
                    }
                }
            });

            sw.Stop();

            // Assert
            Assert.Equal(0, errorCount);
            Assert.Equal(2000, totalProcessed);
            Assert.True(sw.ElapsedMilliseconds < 10000);

            double avgTimePerPlate = (double)sw.ElapsedMilliseconds / totalProcessed;
            Assert.True(avgTimePerPlate < 5, // Less than 5ms per plate
                $"Average {avgTimePerPlate:F2}ms per plate (expected < 5ms)");
        }

        [Fact]
        public void CacheGrowth_StressTest_LargeCacheOperations()
        {
            // Arrange
            var service = new PlateEventService(
                new StubPlateRepository(),
                new Mock<ILogger>().Object,
                new FakeEventBus());

            var sw = Stopwatch.StartNew();

            // Act - Build large cache
            for (int i = 0; i < 5000; i++)
            {
                service.IsDuplicatePlate($"PLT{i:D5}", "Entry", 5, 10);
            }

            int cacheSize = service.GetCacheSize();
            sw.Stop();

            // Assert
            Assert.Equal(5000, cacheSize);
            Assert.True(sw.ElapsedMilliseconds < 2000,
                $"Cache operations took {sw.ElapsedMilliseconds}ms (should be < 2000ms)");

            // Clear cache
            var clearSw = Stopwatch.StartNew();
            service.ClearPlateCache();
            clearSw.Stop();

            Assert.Equal(0, service.GetCacheSize());
            Assert.True(clearSw.ElapsedMilliseconds < 100,
                $"Cache clear took {clearSw.ElapsedMilliseconds}ms (should be < 100ms)");
        }

        // Test helpers
        private class StubPlateRepository : AlphaPTS.Data.PlateRepository
        {
            public StubPlateRepository() : base(null) { }
        }

        private class TestLoadEvent : AlphaPTS.Core.Interfaces.IEvent
        {
            public int Id { get; set; }
            public Guid EventId { get; } = Guid.NewGuid();
            public DateTime Timestamp { get; } = DateTime.Now;
            public string Source { get; set; } = "Load Test";
        }
    }
}
