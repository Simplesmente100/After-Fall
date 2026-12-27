using System;
using System.Collections.Generic;

namespace Afterfall.Core
{
    /// <summary>
    /// Minimal service registry for cross-module interfaces without static singleton sprawl.
    /// </summary>
    public static class ServiceLocator
    {
        private static readonly Dictionary<Type, object> Services = new Dictionary<Type, object>();

        public static void Register<TService>(TService instance) where TService : class
        {
            if (instance == null) throw new ArgumentNullException(nameof(instance));
            Services[typeof(TService)] = instance;
        }

        public static void Unregister<TService>() where TService : class
        {
            Services.Remove(typeof(TService));
        }

        public static bool TryGet<TService>(out TService service) where TService : class
        {
            if (Services.TryGetValue(typeof(TService), out var obj) && obj is TService typed)
            {
                service = typed;
                return true;
            }

            service = null;
            return false;
        }

        public static TService Get<TService>() where TService : class
        {
            if (TryGet<TService>(out var service))
            {
                return service;
            }

            throw new InvalidOperationException($"Service {typeof(TService).Name} is not registered.");
        }

        public static void Clear()
        {
            Services.Clear();
        }
    }
}
