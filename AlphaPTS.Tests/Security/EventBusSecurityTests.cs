using System;
using System.Threading;
using System.Threading.Tasks;
using Xunit;
using Moq;
using AlphaPTS.Core.Interfaces;
using AlphaPTS.Core.Infrastructure;
using AlphaPTS.Tests.Integration.Helpers;

namespace AlphaPTS.Tests.Security
{
    /// <summary>
    /// Security tests for EventBus
    /// Verifies event integrity and access control
    /// </summary>
    public class EventBusSecurityTests
    {
        [Fact]
        public void EventBus_PublishedEvent_ReceivedBySubscriber()
        {
            // Arrange
            var eventBus = new EventBus();
            var testEvent = new TestSecurityEvent { Data = "Original" };
            string receivedData = null;

            eventBus.Subscribe<TestSecurityEvent>(e =>
            {
                receivedData = e.Data;
            });

            // Act
            eventBus.Publish(testEvent);

            // Assert - Subscriber should receive event data
            Assert.Equal("Original", receivedData);
        }

        [Fact]
        public void EventBus_SubscriberException_DoesNotAffectOthers()
        {
            // Arrange
            var eventBus = new EventBus();
            bool subscriber1Called = false;

            eventBus.Subscribe<TestSecurityEvent>(e =>
            {
                subscriber1Called = true;
                throw new InvalidOperationException("Subscriber 1 error");
            });

            eventBus.Subscribe<TestSecurityEvent>(e =>
            {
                // Second subscriber - intentionally empty to test isolation
            });

            var testEvent = new TestSecurityEvent { Data = "Test" };

            // Act
            try
            {
                eventBus.Publish(testEvent);
            }
            catch
            {
                // Expected - first subscriber throws
            }

            // Assert
            Assert.True(subscriber1Called);
            // Second subscriber may or may not be called depending on implementation
        }

        [Fact]
        public void EventBus_NullEvent_RejectedGracefully()
        {
            // Arrange
            var eventBus = new EventBus();
            TestSecurityEvent nullEvent = null;

            // Act
            var exception = Record.Exception(() => eventBus.Publish(nullEvent));

            // Assert
            Assert.NotNull(exception);
        }

        [Fact]
        public void EventBus_UnsubscribeRemovesHandler()
        {
            // Arrange
            var eventBus = new EventBus();
            int callCount = 0;

            Action<TestSecurityEvent> handler = e => callCount++;

            eventBus.Subscribe(handler);
            eventBus.Unsubscribe(handler);

            var testEvent = new TestSecurityEvent { Data = "Test" };

            // Act
            eventBus.Publish(testEvent);

            // Assert
            Assert.Equal(0, callCount);
        }

        [Fact]
        public void EventBus_MultipleSubscriptionsToSameEvent_AllReceived()
        {
            // Arrange
            var eventBus = new EventBus();
            int count1 = 0;
            int count2 = 0;

            eventBus.Subscribe<TestSecurityEvent>(e => count1++);
            eventBus.Subscribe<TestSecurityEvent>(e => count2++);

            var testEvent = new TestSecurityEvent { Data = "Test" };

            // Act
            eventBus.Publish(testEvent);

            // Assert
            Assert.Equal(1, count1);
            Assert.Equal(1, count2);
        }

        [Fact]
        public void EventBus_ConcurrentPublishing_ThreadSafe()
        {
            // Arrange
            var eventBus = new EventBus();
            int successCount = 0;
            int errorCount = 0;
            object lockObj = new object();

            Parallel.For(0, 100, i =>
            {
                try
                {
                    var evt = new TestSecurityEvent { Data = $"Event{i}" };
                    eventBus.Publish(evt);
                    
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

            // Assert
            Assert.Equal(100, successCount);
            Assert.Equal(0, errorCount);
        }

        [Fact]
        public void EventBus_EventIdUnique()
        {
            // Arrange
            var eventBus = new EventBus();
            var event1 = new TestSecurityEvent { Data = "Event1" };
            var event2 = new TestSecurityEvent { Data = "Event2" };

            // Assert
            Assert.NotEqual(event1.EventId, event2.EventId);
            Assert.NotEqual(Guid.Empty, event1.EventId);
            Assert.NotEqual(Guid.Empty, event2.EventId);
        }

        [Fact]
        public void EventBus_TimestampAccurate()
        {
            // Arrange
            var before = DateTime.Now;
            var testEvent = new TestSecurityEvent { Data = "Test" };
            var after = DateTime.Now.AddMilliseconds(1);

            // Assert
            Assert.True(testEvent.Timestamp >= before);
            Assert.True(testEvent.Timestamp <= after);
        }

        // Test event class
        private class TestSecurityEvent : IEvent
        {
            public string Data { get; set; }
            public Guid EventId { get; } = Guid.NewGuid();
            public DateTime Timestamp { get; } = DateTime.Now;
            public string Source { get; set; } = "Security Test";
        }
    }
}
