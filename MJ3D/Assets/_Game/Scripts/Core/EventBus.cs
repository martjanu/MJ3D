using System;
using System.Collections.Generic;
using UnityEngine;

namespace Ashvale.Core
{
    /// <summary>
    /// Project-wide typed events for cross-system communication (enemy killed, item picked up,
    /// quest updated, day passed...). Events are structs so publishing does not allocate.
    /// Subscribe in OnEnable, unsubscribe in OnDisable.
    /// </summary>
    public static class EventBus
    {
        static readonly Dictionary<Type, Delegate> handlers = new Dictionary<Type, Delegate>();

        public static void Subscribe<T>(Action<T> handler) where T : struct
        {
            var type = typeof(T);
            handlers[type] = handlers.TryGetValue(type, out var existing) ? Delegate.Combine(existing, handler) : handler;
        }

        public static void Unsubscribe<T>(Action<T> handler) where T : struct
        {
            var type = typeof(T);
            if (!handlers.TryGetValue(type, out var existing)) return;
            var result = Delegate.Remove(existing, handler);
            if (result == null) handlers.Remove(type);
            else handlers[type] = result;
        }

        public static void Publish<T>(T evt) where T : struct
        {
            if (handlers.TryGetValue(typeof(T), out var handler))
                ((Action<T>)handler).Invoke(evt);
        }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void ResetStatics() => handlers.Clear();
    }
}
