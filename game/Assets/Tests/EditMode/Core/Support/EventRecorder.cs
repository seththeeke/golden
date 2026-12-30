using System.Collections.Generic;
using Golden.Core.Events;

namespace Golden.Core.Tests.Support
{
    /// <summary>Records the events of the tracked types in publish order.</summary>
    public sealed class EventRecorder
    {
        private readonly IGameEvents _events;
        private readonly List<object> _recorded = new List<object>();

        public EventRecorder(IGameEvents events)
        {
            _events = events;
        }

        public IReadOnlyList<object> Recorded => _recorded;

        public EventRecorder Track<T>() where T : class
        {
            _events.Subscribe<T>(e => _recorded.Add(e));
            return this;
        }

        public List<T> Of<T>() where T : class
        {
            var result = new List<T>();
            foreach (var e in _recorded)
            {
                if (e is T typed)
                {
                    result.Add(typed);
                }
            }

            return result;
        }

        public void Clear() => _recorded.Clear();
    }
}
