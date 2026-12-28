using System;
using System.Collections.Generic;

namespace SquirrelStash.Core.Events
{
    public sealed class EventAggregator
    {
        private readonly Dictionary<Type, Delegate> _handlers = new Dictionary<Type, Delegate>();

        public void Subscribe<T>(Action<T> handler) where T : struct
        {
            _handlers.TryGetValue(typeof(T), out var current);
            _handlers[typeof(T)] = Delegate.Combine(current, handler);
        }

        public void Unsubscribe<T>(Action<T> handler) where T : struct
        {
            if (!_handlers.TryGetValue(typeof(T), out var current)) return;
            var remaining = Delegate.Remove(current, handler);
            if (remaining == null) _handlers.Remove(typeof(T));
            else _handlers[typeof(T)] = remaining;
        }

        public void Publish<T>(T message) where T : struct
        {
            if (_handlers.TryGetValue(typeof(T), out var current))
                ((Action<T>)current).Invoke(message);
        }
    }
}
