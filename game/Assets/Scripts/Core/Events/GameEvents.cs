using System;
using System.Collections.Generic;
using Golden.Core.Services;

namespace Golden.Core.Events
{
    /// <summary>Handlers kept per event type in subscription order; a throwing handler is logged and the rest still run.</summary>
    public sealed class GameEvents : IGameEvents
    {
        private readonly Dictionary<Type, List<Delegate>> _handlers = new Dictionary<Type, List<Delegate>>();
        private readonly IGameLog _log;

        /// <summary>Creates an empty bus that reports throwing handlers to <paramref name="log"/>.</summary>
        public GameEvents(IGameLog log)
        {
            _log = log;
        }

        /// <inheritdoc/>
        public IDisposable Subscribe<T>(Action<T> handler) where T : class
        {
            if (!_handlers.TryGetValue(typeof(T), out var list))
            {
                list = new List<Delegate>();
                _handlers.Add(typeof(T), list);
            }

            list.Add(handler);
            return new Subscription(list, handler);
        }

        /// <inheritdoc/>
        public void Publish<T>(T gameEvent) where T : class
        {
            if (!_handlers.TryGetValue(typeof(T), out var list) || list.Count == 0)
            {
                return;
            }

            foreach (var handler in list.ToArray())
            {
                try
                {
                    ((Action<T>)handler)(gameEvent);
                }
                catch (Exception exception)
                {
                    _log.Error("Events", $"{typeof(T).Name} handler threw: {exception.Message}");
                }
            }
        }

        private sealed class Subscription : IDisposable
        {
            private List<Delegate>? _list;
            private readonly Delegate _handler;

            public Subscription(List<Delegate> list, Delegate handler)
            {
                _list = list;
                _handler = handler;
            }

            public void Dispose()
            {
                _list?.Remove(_handler);
                _list = null;
            }
        }
    }
}
