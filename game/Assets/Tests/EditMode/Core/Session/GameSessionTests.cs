using System;
using Golden.Core.Services.Fakes;
using Golden.Core.Session;
using Golden.Core.State;
using Golden.Core.Testing;
using NUnit.Framework;

namespace Golden.Core.Tests.Session
{
    public sealed class GameSessionTests
    {
        [Test]
        public void ExposesWhatWasGiven()
        {
            var definition = TestDefinitions.Game();
            var services = TestDefinitions.Services();
            var state = GameState.CreateNew(definition, services.Clock, services.Random);
            var session = new GameSession(definition, state, services);
            Assert.AreSame(definition, session.Definition);
            Assert.AreSame(state, session.State);
            Assert.AreSame(services, session.Services);
            Assert.IsNotNull(session.Events);
            Assert.AreEqual(4.5, session.Stats.MoveSpeedMetersPerSecond);
            Assert.IsFalse(session.Paused);
        }

        [Test]
        public void TickAddsPlaytime()
        {
            var session = TestDefinitions.Session();
            session.Tick(0.5);
            session.Tick(0.25);
            session.Tick(0);
            Assert.AreEqual(0.75, session.State.ActivePlaytimeSeconds, 1e-12);
        }

        [Test]
        public void TickWhilePausedChangesNothing()
        {
            var session = TestDefinitions.Session();
            session.Paused = true;
            session.Tick(10);
            Assert.AreEqual(0, session.State.ActivePlaytimeSeconds);
        }

        [Test]
        public void TickRejectsBadDeltas([Values(-0.01, double.NaN, double.PositiveInfinity, double.NegativeInfinity)] double delta)
        {
            var session = TestDefinitions.Session();
            Assert.Throws<ArgumentOutOfRangeException>(() => session.Tick(delta));
        }

        [Test]
        public void TestDefinitionsUseGivenParts()
        {
            var log = new RecordingGameLog();
            var services = TestDefinitions.Services(log);
            Assert.AreSame(log, services.Log);
            Assert.AreEqual(TestDefinitions.Epoch, services.Clock.UtcNow);
            var definition = TestDefinitions.Game() with { Player = TestDefinitions.Player() with { WalkSpeedMetersPerSecond = 2 } };
            var session = TestDefinitions.Session(definition, services);
            Assert.AreSame(definition, session.Definition);
            Assert.AreEqual(2, session.Stats.MoveSpeedMetersPerSecond);
        }
    }
}
