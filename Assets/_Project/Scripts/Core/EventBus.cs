using System;
using System.Collections.Generic;

namespace Afterfall.Core
{
    /// <summary>
    /// Lightweight typed publish/subscribe bus to decouple modules without circular dependencies.
    /// </summary>
    public static class EventBus
    {
        private static readonly Dictionary<Type, List<Delegate>> Subscribers = new Dictionary<Type, List<Delegate>>();

        public static void Subscribe<TEvent>(Action<TEvent> handler)
        {
            if (handler == null) return;
            var type = typeof(TEvent);
            if (!Subscribers.TryGetValue(type, out var list))
            {
                list = new List<Delegate>(8);
                Subscribers[type] = list;
            }

            if (!list.Contains(handler))
            {
                list.Add(handler);
            }
        }

        public static void Unsubscribe<TEvent>(Action<TEvent> handler)
        {
            if (handler == null) return;
            var type = typeof(TEvent);
            if (Subscribers.TryGetValue(type, out var list))
            {
                list.Remove(handler);
            }
        }

        public static void Publish<TEvent>(TEvent evt)
        {
            var type = typeof(TEvent);
            if (!Subscribers.TryGetValue(type, out var list) || list.Count == 0)
            {
                return;
            }

            // Snapshot count to remain safe if a listener unsubscribes during dispatch.
            for (int i = list.Count - 1; i >= 0; i--)
            {
                if (i < list.Count && list[i] is Action<TEvent> callback)
                {
                    callback.Invoke(evt);
                }
            }
        }

        public static void ClearAll()
        {
            Subscribers.Clear();
        }
    }
}
