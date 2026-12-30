using System;

namespace Golden.Core.Events
{
    /// <summary>The session's synchronous event bus.</summary>
    public interface IGameEvents
    {
        /// <summary>Adds <paramref name="handler"/> for events of exactly <typeparamref name="T"/>; dispose the result to remove it.</summary>
        IDisposable Subscribe<T>(Action<T> handler) where T : class;

        /// <summary>Calls every handler for exactly <typeparamref name="T"/>, in subscription order.</summary>
        void Publish<T>(T gameEvent) where T : class;
    }
}
