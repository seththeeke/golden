using System;
using System.Collections.Generic;
using Golden.Core.Definitions;
using Golden.Core.Services;
using Golden.Core.Session;
using Golden.Core.State;
using Golden.Core.Testing;

namespace Golden.Core.Tests.Finds
{
    /// <summary>A random source that returns the doubles it is given, then 0.99 (no find).</summary>
    public sealed class ScriptedRandom : IRandom
    {
        private readonly Queue<double> _doubles;

        public ScriptedRandom(params double[] doubles)
        {
            _doubles = new Queue<double>(doubles);
        }

        public ServiceStatus Status { get; } = ServiceStatus.Available(nameof(ScriptedRandom));

        public int Rolls { get; private set; }

        public int Next(int minInclusive, int maxExclusive) => minInclusive;

        public double NextDouble()
        {
            Rolls++;
            return _doubles.Count > 0 ? _doubles.Dequeue() : 0.99;
        }

        public Guid NextGuid() => new Guid("00000000-0000-0000-0000-000000000001");
    }

    /// <summary>Sessions for the find tests.</summary>
    public static class FindFixture
    {
        /// <summary>A session for <paramref name="definition"/> (default <see cref="TestDefinitions.Game"/>) whose rolls come from <paramref name="random"/>.</summary>
        public static GameSession NewSession(ScriptedRandom random, GameDefinition? definition = null)
        {
            var def = definition ?? TestDefinitions.Game();
            var baseServices = TestDefinitions.Services();
            var services = baseServices with { Random = random };
            return new GameSession(def, GameState.CreateNew(def, services.Clock, services.Random), services);
        }

        /// <summary>A session whose first coin has already popped, so only rolls spawn finds.</summary>
        public static GameSession RollsOnly(ScriptedRandom random, GameDefinition? definition = null)
        {
            var session = NewSession(random, definition);
            session.State.Finds.FirstCoinGiven = true;
            return session;
        }
    }
}
