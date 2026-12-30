using System;
using Golden.Core.Services;
using Golden.Core.Services.Fakes;
using Golden.Core.State;
using Golden.Core.Testing;
using NUnit.Framework;

namespace Golden.Core.Tests.State
{
    public sealed class GameStateTests
    {
        [Test]
        public void CreateNewSetsStartingValues()
        {
            var clock = new FixedClock(TestDefinitions.Epoch);
            var expectedId = new SeededRandom(7).NextGuid().ToString("D");
            var state = GameState.CreateNew(TestDefinitions.Game(), clock, new SeededRandom(7));

            Assert.AreEqual(expectedId, state.CampaignId);
            Assert.IsTrue(Guid.TryParseExact(state.CampaignId, "D", out _));
            Assert.AreEqual("test-level", state.LevelId.Value);
            Assert.AreEqual(TestDefinitions.Epoch, state.CreatedAtUtc);
            Assert.AreEqual(0, state.ActivePlaytimeSeconds);
            Assert.AreEqual(0, state.Lifetime.HairCollected);
            Assert.AreEqual(0, state.Lifetime.HairDeposited);
            Assert.AreEqual(0m, state.Lifetime.CoinsEarned);
            Assert.AreEqual(0m, state.Lifetime.CoinsSpent);
            Assert.AreEqual(0, state.Lifetime.Deposits);
        }

        [Test]
        public void LifetimeTotalsAreSettableInsideCore()
        {
            var lifetime = GameState.CreateNew(TestDefinitions.Game(), new FixedClock(TestDefinitions.Epoch), new SeededRandom(1)).Lifetime;
            lifetime.HairCollected = 1;
            lifetime.HairDeposited = 2;
            lifetime.CoinsEarned = 3m;
            lifetime.CoinsSpent = 4m;
            lifetime.Deposits = 5;
            Assert.AreEqual((1.0, 2.0, 3m, 4m, 5), (lifetime.HairCollected, lifetime.HairDeposited, lifetime.CoinsEarned, lifetime.CoinsSpent, lifetime.Deposits));
        }
    }
}
