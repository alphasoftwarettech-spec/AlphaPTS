using System;
using System.Collections.Generic;
using System.Linq;
using AlphaPTS.Core.Interfaces;

namespace AlphaPTS.Tests.Integration.Helpers
{
    /// <summary>
    /// Fake event bus for testing event flow
    /// Captures all published events for verification
    /// </summary>
    public class FakeEventBus : IEventBus
    {
        private readonly Dictionary<Type, List<object>> _publishedEvents = new Dictionary<Type, List<object>>();
        private readonly Dictionary<Type, List<Delegate>> _subscribers = new Dictionary<Type, List<Delegate>>();

        public int PublishedCount { get; private set; }

        public void Publish<T>(T @event) where T : IEvent
        {
            if (@event == null) return;

            // Track published event
            var eventType = typeof(T);
            if (!_publishedEvents.ContainsKey(eventType))
            {
                _publishedEvents[eventType] = new List<object>();
            }
            _publishedEvents[eventType].Add(@event);
            PublishedCount++;

            // Notify subscribers
            if (_subscribers.ContainsKey(eventType))
            {
                foreach (var subscriber in _subscribers[eventType])
                {
                    var action = subscriber as Action<T>;
                    action?.Invoke(@event);
                }
            }
        }

        public void PublishAsync<T>(T @event) where T : IEvent
        {
            // For testing, just call sync version
            Publish(@event);
        }

        public void Subscribe<T>(Action<T> handler) where T : IEvent
        {
            if (handler == null) return;

            var eventType = typeof(T);
            if (!_subscribers.ContainsKey(eventType))
            {
                _subscribers[eventType] = new List<Delegate>();
            }
            _subscribers[eventType].Add(handler);
        }

        public void Unsubscribe<T>(Action<T> handler) where T : IEvent
        {
            if (handler == null) return;

            var eventType = typeof(T);
            if (_subscribers.ContainsKey(eventType))
            {
                _subscribers[eventType].Remove(handler);
            }
        }

        /// <summary>
        /// Get all published events of a specific type
        /// </summary>
        public List<T> GetPublishedEvents<T>() where T : IEvent
        {
            var eventType = typeof(T);
            if (_publishedEvents.TryGetValue(eventType, out var events))
            {
                return events.Cast<T>().ToList();
            }
            return new List<T>();
        }

        /// <summary>
        /// Get the last published event of a specific type
        /// </summary>
        public T GetLastPublishedEvent<T>() where T : IEvent
        {
            var events = GetPublishedEvents<T>();
            return events.LastOrDefault();
        }

        /// <summary>
        /// Get total count of published events of a specific type
        /// </summary>
        public int GetEventCount<T>() where T : IEvent
        {
            return GetPublishedEvents<T>().Count;
        }

        /// <summary>
        /// Clear all published events
        /// </summary>
        public void ClearEvents()
        {
            _publishedEvents.Clear();
            PublishedCount = 0;
        }

        /// <summary>
        /// Check if specific event type was published
        /// </summary>
        public bool WasEventPublished<T>() where T : IEvent
        {
            return GetEventCount<T>() > 0;
        }

        /// <summary>
        /// Get event publishing timeline (for debugging)
        /// </summary>
        public List<(Type EventType, int PublishedAt)> GetEventTimeline()
        {
            var timeline = new List<(Type, int)>();
            int count = 0;
            
            foreach (var kvp in _publishedEvents)
            {
                foreach (var @event in kvp.Value)
                {
                    timeline.Add((kvp.Key, count++));
                }
            }
            
            return timeline;
        }
    }
}
