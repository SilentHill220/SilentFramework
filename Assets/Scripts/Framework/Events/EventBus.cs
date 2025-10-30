using System;
using System.Collections.Generic;

namespace SilentHill.Framework.Events
{
    /// <summary>
    /// Lightweight generic event bus. Thread-affinity: main thread (Unity).
    /// </summary>
    public sealed class EventBus
    {
        private readonly Dictionary<Type, List<Delegate>> _handlers = new Dictionary<Type, List<Delegate>>();

        public void Subscribe<T>(Action<T> handler)
        {
            if (handler == null) return;
            var key = typeof(T);
            if (!_handlers.TryGetValue(key, out var list))
            {
                list = new List<Delegate>();
                _handlers.Add(key, list);
            }
            if (!list.Contains(handler))
            {
                list.Add(handler);
            }
        }

        public void Unsubscribe<T>(Action<T> handler)
        {
            if (handler == null) return;
            var key = typeof(T);
            if (_handlers.TryGetValue(key, out var list))
            {
                list.Remove(handler);
                if (list.Count == 0)
                {
                    _handlers.Remove(key);
                }
            }
        }

        public void Publish<T>(T evt)
        {
            var key = typeof(T);
            if (_handlers.TryGetValue(key, out var list))
            {
                // Iterate on snapshot to avoid mutation issues
                var copy = list.ToArray();
                for (int i = 0; i < copy.Length; i++)
                {
                    if (copy[i] is Action<T> action)
                    {
                        action.Invoke(evt);
                    }
                }
            }
        }

        public void Clear()
        {
            _handlers.Clear();
        }
    }
}


