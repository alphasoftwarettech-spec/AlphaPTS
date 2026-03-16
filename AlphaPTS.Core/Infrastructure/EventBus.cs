using System;
using System.Collections.Generic;
using System.Reflection;
using System.Threading.Tasks;
using AlphaPTS.Core.Interfaces;

namespace AlphaPTS.Core.Infrastructure
{
    /// <summary>
    /// Simple in-memory event bus implementation
    /// Thread-safe publish-subscribe pattern
    /// </summary>
    public class EventBus : IEventBus
    {
        private readonly Dictionary<Type, List<Delegate>> _handlers = new Dictionary<Type, List<Delegate>>();
        private readonly object _lock = new object();
        private readonly ILogger _logger;
        
        public EventBus(ILogger logger = null)
        {
            _logger = logger;
        }
        
        public void Subscribe<T>(Action<T> handler) where T : IEvent
        {
            if (handler == null) throw new ArgumentNullException(nameof(handler));
            
            lock (_lock)
            {
                var eventType = typeof(T);
                if (!_handlers.ContainsKey(eventType))
                {
                    _handlers[eventType] = new List<Delegate>();
                }
                _handlers[eventType].Add(handler);
                
                _logger?.Debug($"[EventBus] Subscribed to {eventType.Name}. Total handlers: {_handlers[eventType].Count}");
            }
        }
        
        public void Unsubscribe<T>(Action<T> handler) where T : IEvent
        {
            if (handler == null) return;
            
            lock (_lock)
            {
                var eventType = typeof(T);
                if (_handlers.ContainsKey(eventType))
                {
                    _handlers[eventType].Remove(handler);
                    _logger?.Debug($"[EventBus] Unsubscribed from {eventType.Name}");
                }
            }
        }
        
        public void Publish<T>(T @event) where T : IEvent
        {
            if (@event == null) throw new ArgumentNullException(nameof(@event));
            
            List<Delegate> handlers;
            
            lock (_lock)
            {
                var eventType = typeof(T);
                if (!_handlers.ContainsKey(eventType))
                {
                    _logger?.Debug($"[EventBus] No handlers for {eventType.Name}");
                    return;
                }
                handlers = new List<Delegate>(_handlers[eventType]);
            }
            
            _logger?.Debug($"[EventBus] Publishing {typeof(T).Name} to {handlers.Count} handlers");
            
            foreach (var handler in handlers)
            {
                try
                {
                    ((Action<T>)handler)(@event);
                }
                catch (InvalidOperationException ex)
                {
                    _logger?.Error($"[EventBus] Handler invalid operation for {typeof(T).Name}", ex);
                }
                catch (TargetInvocationException ex)
                {
                    _logger?.Error($"[EventBus] Handler invocation error for {typeof(T).Name}", ex);
                }
                catch (Exception ex)
                {
                    _logger?.Error($"[EventBus] Handler unexpected error for {typeof(T).Name}", ex);
                }
            }
        }
        
        public void PublishAsync<T>(T @event) where T : IEvent
        {
            if (@event == null) throw new ArgumentNullException(nameof(@event));
            
            Task.Run(() => Publish(@event));
        }
        
        /// <summary>
        /// Get count of handlers for an event type
        /// </summary>
        public int GetHandlerCount<T>() where T : IEvent
        {
            lock (_lock)
            {
                var eventType = typeof(T);
                return _handlers.ContainsKey(eventType) ? _handlers[eventType].Count : 0;
            }
        }
        
        /// <summary>
        /// Clear all handlers
        /// </summary>
        public void ClearAll()
        {
            lock (_lock)
            {
                _handlers.Clear();
                _logger?.Info("[EventBus] All handlers cleared");
            }
        }
    }
}
