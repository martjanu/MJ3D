using System;
using System.Collections.Generic;
using UnityEngine;

namespace Ashvale.Core
{
    /// <summary>
    /// Small registry for infrastructure services (save, audio, game clock, scene loading).
    /// Register by interface so tests can swap in fakes. Not for gameplay dependencies.
    /// </summary>
    public static class Services
    {
        static readonly Dictionary<Type, object> services = new Dictionary<Type, object>();

        public static void Register<T>(T service) where T : class => services[typeof(T)] = service;

        public static void Unregister<T>(T service) where T : class
        {
            if (services.TryGetValue(typeof(T), out var current) && ReferenceEquals(current, service))
                services.Remove(typeof(T));
        }

        public static T Get<T>() where T : class
        {
            if (services.TryGetValue(typeof(T), out var s)) return (T)s;
            throw new InvalidOperationException($"Service {typeof(T).Name} is not registered.");
        }

        public static bool TryGet<T>(out T service) where T : class
        {
            if (services.TryGetValue(typeof(T), out var s)) { service = (T)s; return true; }
            service = null;
            return false;
        }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void ResetStatics() => services.Clear();
    }
}
