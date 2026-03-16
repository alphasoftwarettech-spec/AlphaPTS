using System;
using System.Collections.Generic;
using AlphaPTS.Core.Interfaces;

namespace AlphaPTS.Core.Infrastructure
{
    /// <summary>
    /// Simple Dependency Injection container
    /// Lightweight alternative to full DI frameworks for WinForms
    /// </summary>
    public class ServiceContainer : IDisposable
    {
        private static ServiceContainer _instance;
        private static readonly object _lock = new object();
        
        private readonly Dictionary<Type, object> _singletons = new Dictionary<Type, object>();
        private readonly Dictionary<Type, Func<object>> _factories = new Dictionary<Type, Func<object>>();
        private readonly Dictionary<Type, Type> _typeBindings = new Dictionary<Type, Type>();
        
        /// <summary>
        /// Singleton instance of the container
        /// </summary>
        public static ServiceContainer Instance
        {
            get
            {
                if (_instance == null)
                {
                    lock (_lock)
                    {
                        if (_instance == null)
                        {
                            _instance = new ServiceContainer();
                        }
                    }
                }
                return _instance;
            }
        }
        
        private ServiceContainer() { }
        
        /// <summary>
        /// Register a singleton instance
        /// </summary>
        public ServiceContainer RegisterSingleton<TInterface, TImplementation>(TImplementation instance) 
            where TImplementation : class, TInterface
        {
            lock (_lock)
            {
                _singletons[typeof(TInterface)] = instance;
            }
            return this;
        }
        
        /// <summary>
        /// Register a singleton instance by interface type
        /// </summary>
        public ServiceContainer RegisterSingleton<TInterface>(TInterface instance)
        {
            lock (_lock)
            {
                _singletons[typeof(TInterface)] = instance;
            }
            return this;
        }
        
        /// <summary>
        /// Register a factory function for transient instances
        /// </summary>
        public ServiceContainer RegisterTransient<TInterface>(Func<TInterface> factory)
        {
            lock (_lock)
            {
                _factories[typeof(TInterface)] = () => factory();
            }
            return this;
        }
        
        /// <summary>
        /// Register a type binding (interface → implementation)
        /// </summary>
        public ServiceContainer Register<TInterface, TImplementation>() 
            where TImplementation : class, TInterface, new()
        {
            lock (_lock)
            {
                _typeBindings[typeof(TInterface)] = typeof(TImplementation);
            }
            return this;
        }
        
        /// <summary>
        /// Resolve a service by interface type
        /// </summary>
        public TInterface Resolve<TInterface>()
        {
            return (TInterface)Resolve(typeof(TInterface));
        }
        
        /// <summary>
        /// Resolve a service by type
        /// </summary>
        public object Resolve(Type serviceType)
        {
            lock (_lock)
            {
                // Check singletons first
                if (_singletons.TryGetValue(serviceType, out var singleton))
                {
                    return singleton;
                }
                
                // Check factories
                if (_factories.TryGetValue(serviceType, out var factory))
                {
                    return factory();
                }
                
                // Check type bindings
                if (_typeBindings.TryGetValue(serviceType, out var implementationType))
                {
                    return Activator.CreateInstance(implementationType);
                }
                
                throw new InvalidOperationException($"Service {serviceType.Name} is not registered");
            }
        }
        
        /// <summary>
        /// Try to resolve a service, returns null if not found
        /// </summary>
        public TInterface TryResolve<TInterface>() where TInterface : class
        {
            try
            {
                return Resolve<TInterface>();
            }
            catch
            {
                return null;
            }
        }
        
        /// <summary>
        /// Check if a service is registered
        /// </summary>
        public bool IsRegistered<TInterface>()
        {
            var type = typeof(TInterface);
            lock (_lock)
            {
                return _singletons.ContainsKey(type) || 
                       _factories.ContainsKey(type) || 
                       _typeBindings.ContainsKey(type);
            }
        }
        
        /// <summary>
        /// Clear all registrations
        /// </summary>
        public void Clear()
        {
            lock (_lock)
            {
                // Dispose singletons that implement IDisposable
                foreach (var singleton in _singletons.Values)
                {
                    (singleton as IDisposable)?.Dispose();
                }
                
                _singletons.Clear();
                _factories.Clear();
                _typeBindings.Clear();
            }
        }
        
        public void Dispose()
        {
            Clear();
        }
    }
    
    /// <summary>
    /// Extension methods for easier service container usage
    /// </summary>
    public static class ServiceContainerExtensions
    {
        /// <summary>
        /// Configure core services (Logger, EventBus)
        /// </summary>
        public static ServiceContainer ConfigureCoreServices(this ServiceContainer container)
        {
            // Logger
            var logger = new FileLogger();
            container.RegisterSingleton<ILogger>(logger);
            
            // Event Bus
            var eventBus = new EventBus(logger);
            container.RegisterSingleton<IEventBus>(eventBus);
            
            logger.Info("[DI] Core services configured");
            
            return container;
        }
    }
}
