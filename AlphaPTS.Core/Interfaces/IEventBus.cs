using System;

namespace AlphaPTS.Core.Interfaces
{
    /// <summary>
    /// Event bus interface for publish-subscribe pattern
    /// Decouples event producers from consumers
    /// </summary>
    public interface IEventBus
    {
        /// <summary>
        /// Subscribe to events of type T
        /// </summary>
        void Subscribe<T>(Action<T> handler) where T : IEvent;
        
        /// <summary>
        /// Unsubscribe from events of type T
        /// </summary>
        void Unsubscribe<T>(Action<T> handler) where T : IEvent;
        
        /// <summary>
        /// Publish an event to all subscribers
        /// </summary>
        void Publish<T>(T @event) where T : IEvent;
        
        /// <summary>
        /// Publish an event asynchronously
        /// </summary>
        void PublishAsync<T>(T @event) where T : IEvent;
    }
    
    /// <summary>
    /// Base interface for all events
    /// </summary>
    public interface IEvent
    {
        /// <summary>
        /// Unique event ID
        /// </summary>
        Guid EventId { get; }
        
        /// <summary>
        /// When the event occurred
        /// </summary>
        DateTime Timestamp { get; }
        
        /// <summary>
        /// Source of the event (camera ID, service name, etc.)
        /// </summary>
        string Source { get; }
    }
    
    /// <summary>
    /// Base class for events with common properties
    /// </summary>
    public abstract class EventBase : IEvent
    {
        public Guid EventId { get; } = Guid.NewGuid();
        public DateTime Timestamp { get; } = DateTime.Now;
        public string Source { get; set; }
        
        protected EventBase(string source = null)
        {
            Source = source ?? "Unknown";
        }
    }
}
