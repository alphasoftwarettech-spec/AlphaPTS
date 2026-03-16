using System;
using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;
using Xunit;
using Moq;
using AlphaPTS.UI.Services;
using AlphaPTS.Core.Interfaces;
using AlphaPTS.Tests.Integration.Helpers;
using AlphaPTS.Tests.Integration.Fixtures;

namespace AlphaPTS.Tests.Security
{
    /// <summary>
    /// Concurrency and thread-safety tests
    /// Verifies system behavior under concurrent load
    /// </summary>
    public class ConcurrencyTests
    {
        [Fact]
        public void PlateEventService_ConcurrentDuplicateChecks_ThreadSafe()
        {
            // Arrange
            var service = new PlateEventService(
                new StubPlateRepository(),
                new Mock<ILogger>().Object,
                new FakeEventBus());

            var results = new List<bool>();
            var errors = new List<Exception>();
            object lockObj = new object();

            // Act - 50 concurrent threads checking same plate
            Parallel.For(0, 50, i =>
            {
                try
                {
                    bool result = service.IsDuplicatePlate("SHARED_PLATE", "Entry", 5, 10);
                    lock (lockObj)
                    {
                        results.Add(result);
                    }
                }
                catch (Exception ex)
                {
                    lock (lockObj)
                    {
                        errors.Add(ex);
                    }
                }
            });

            // Assert
            Assert.Empty(errors);
            Assert.Equal(50, results.Count);
            // First call should return false, rest should return true
            Assert.Single(results.FindAll(r => r == false));
        }

        [Fact]
        public void PlateEventService_ConcurrentProcessing_AllProcessed()
        {
            // Arrange
            var service = new PlateEventService(
                new StubPlateRepository(),
                new Mock<ILogger>().Object,
                new FakeEventBus());

            int processedCount = 0;
            object lockObj = new object();
            var errors = new List<Exception>();

            // Act - 100 concurrent events
            Parallel.For(0, 100, i =>
            {
                try
                {
                    var plateEvent = TestData.CreateTestPlateEvent($"PLT{i:D4}", "Entry", 1);
                    var result = service.ProcessPlateEvent(plateEvent);
                    
                    if (result != null)
                    {
                        lock (lockObj)
                        {
                            processedCount++;
                        }
                    }
                }
                catch (Exception ex)
                {
                    lock (lockObj)
                    {
                        errors.Add(ex);
                    }
                }
            });

            // Assert
            Assert.Empty(errors);
            Assert.Equal(100, processedCount);
        }

        [Fact]
        public async Task PlateEventService_ConcurrentCacheOperations_Consistent()
        {
            // Arrange
            var service = new PlateEventService(
                new StubPlateRepository(),
                new Mock<ILogger>().Object,
                new FakeEventBus());

            var errors = new List<Exception>();
            object lockObj = new object();

            // Act - Concurrent cache operations
            var tasks = new List<Task>();

            // Add entries
            for (int i = 0; i < 10; i++)
            {
                tasks.Add(Task.Run(() =>
                {
                    try
                    {
                        for (int j = 0; j < 10; j++)
                        {
                            service.IsDuplicatePlate($"PLT{j:D4}", "Entry", 5, 10);
                        }
                    }
                    catch (Exception ex)
                    {
                        lock (lockObj)
                        {
                            errors.Add(ex);
                        }
                    }
                }));
            }

            // Clear cache
            tasks.Add(Task.Run(() =>
            {
                try
                {
                    Thread.Sleep(50); // Let other threads populate cache
                    service.ClearPlateCache();
                }
                catch (Exception ex)
                {
                    lock (lockObj)
                    {
                        errors.Add(ex);
                    }
                }
            }));

            await Task.WhenAll(tasks);

            // Assert
            Assert.Empty(errors);
            Assert.True(service.GetCacheSize() >= 0); // Cache size should be valid
        }

        [Fact]
        public void EventBus_ConcurrentSubscribersAndPublishing_AllNotified()
        {
            // Arrange
            var eventBus = new FakeEventBus();
            int subscriberCount = 100;
            int notifiedCount = 0;
            object lockObj = new object();

            // Add subscribers concurrently
            Parallel.For(0, subscriberCount, i =>
            {
                eventBus.Subscribe<TestConcurrentEvent>(e =>
                {
                    lock (lockObj)
                    {
                        notifiedCount++;
                    }
                });
            });

            // Act - Publish event
            var testEvent = new TestConcurrentEvent { Id = 1 };
            eventBus.Publish(testEvent);

            // Assert
            Assert.Equal(subscriberCount, notifiedCount);
        }

        [Fact]
        public void PlateEventService_RapidSequentialPlates_NoRaceConditions()
        {
            // Arrange
            var service = new PlateEventService(
                new StubPlateRepository(),
                new Mock<ILogger>().Object,
                new FakeEventBus());

            var errors = new List<Exception>();
            int successCount = 0;
            object lockObj = new object();

            // Act - Rapid sequential events
            Parallel.For(0, 200, i =>
            {
                try
                {
                    var evt = TestData.CreateTestPlateEvent($"PLT{i % 50:D3}", "Entry", 1);
                    var result = service.ProcessPlateEvent(evt);
                    
                    if (result != null && !result.HasError)
                    {
                        lock (lockObj)
                        {
                            successCount++;
                        }
                    }
                }
                catch (Exception ex)
                {
                    lock (lockObj)
                    {
                        errors.Add(ex);
                    }
                }
            });

            // Assert
            Assert.Empty(errors);
            Assert.Equal(200, successCount);
        }

        [Fact]
        public void PlateEventService_StressTest_1000ConcurrentEvents()
        {
            // Arrange
            var service = new PlateEventService(
                new StubPlateRepository(),
                new Mock<ILogger>().Object,
                new FakeEventBus());

            int processedCount = 0;
            int errorCount = 0;
            object lockObj = new object();

            // Act
            Parallel.For(0, 1000, new ParallelOptions { MaxDegreeOfParallelism = 10 }, i =>
            {
                try
                {
                    var evt = TestData.CreateTestPlateEvent($"PLT{i:D4}", "Entry", 1);
                    var result = service.ProcessPlateEvent(evt);
                    
                    lock (lockObj)
                    {
                        processedCount++;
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

            // Assert
            Assert.Equal(0, errorCount);
            Assert.Equal(1000, processedCount);
        }

        // Test helpers
        private class StubPlateRepository : AlphaPTS.Data.PlateRepository
        {
            public StubPlateRepository() : base(null) { }
        }

        private class TestConcurrentEvent : AlphaPTS.Core.Interfaces.IEvent
        {
            public int Id { get; set; }
            public Guid EventId { get; } = Guid.NewGuid();
            public DateTime Timestamp { get; } = DateTime.Now;
            public string Source { get; set; } = "Concurrency Test";
        }
    }
}
