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
        // per event type, its handlers as an array: rebuilt on (un)subscribe, so publishing allocates nothing and a
        // handler that subscribes or unsubscribes while an event is out doesn't disturb the call in progress
        static readonly Dictionary<Type, Delegate[]> handlers = new Dictionary<Type, Delegate[]>();

        public static void Subscribe<T>(Action<T> handler) where T : struct
        {
            if (handler == null) return;
            var type = typeof(T);
            var old = handlers.TryGetValue(type, out var list) ? list : Array.Empty<Delegate>();
            var grown = new Delegate[old.Length + 1];
            old.CopyTo(grown, 0);
            grown[old.Length] = handler;
            handlers[type] = grown;
        }

        public static void Unsubscribe<T>(Action<T> handler) where T : struct
        {
            var type = typeof(T);
            if (handler == null || !handlers.TryGetValue(type, out var list)) return;
            int at = Array.LastIndexOf(list, handler);   // delegates compare by target + method
            if (at < 0) return;
            if (list.Length == 1) { handlers.Remove(type); return; }
            var shrunk = new Delegate[list.Length - 1];
            Array.Copy(list, 0, shrunk, 0, at);
            Array.Copy(list, at + 1, shrunk, at, list.Length - at - 1);
            handlers[type] = shrunk;
        }

        /// <summary>Every handler gets the event; one that throws is logged and the rest still run (a broken HUD
        /// listener must not stop a kill from counting for a quest).</summary>
        public static void Publish<T>(T evt) where T : struct
        {
            if (!handlers.TryGetValue(typeof(T), out var list)) return;
            for (int i = 0; i < list.Length; i++)
            {
                try { ((Action<T>)list[i]).Invoke(evt); }
                catch (Exception e) { Debug.LogException(e); }
            }
        }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void ResetStatics() => handlers.Clear();
    }
}
