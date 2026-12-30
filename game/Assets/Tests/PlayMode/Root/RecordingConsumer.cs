using System.Collections.Generic;
using Golden.Core.Session;
using UnityEngine;

namespace Golden.Runtime.Tests.Root
{
    /// <summary>A consumer that records every session it is bound to.</summary>
    public sealed class RecordingConsumer : MonoBehaviour, IGameRootConsumer
    {
        private readonly List<GameSession> _bound = new List<GameSession>();

        public IReadOnlyList<GameSession> Bound => _bound;

        public void Bind(GameSession session) => _bound.Add(session);
    }
}
