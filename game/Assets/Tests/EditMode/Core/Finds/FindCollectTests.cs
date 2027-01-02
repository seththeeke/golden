using System.Collections.Generic;
using System.Numerics;
using Golden.Core.Economy;
using Golden.Core.Finds;
using Golden.Core.Ids;
using Golden.Core.Tests.Support;
using NUnit.Framework;
using static Golden.Core.Tests.Finds.FindFixture;

namespace Golden.Core.Tests.Finds
{
    /// <summary>docs/specs/32-hair-finds.md rule 3.3.</summary>
    public sealed class FindCollectTests
    {
        private static ZoneId ZoneA => new ZoneId("zone-a");

        [TestCase(FindKind.COIN, 1)]
        [TestCase(FindKind.BUNDLE, 10)]
        public void PickingUpAFindAddsItsValue(FindKind kind, int value)
        {
            var session = RollsOnly(new ScriptedRandom());
            var events = new EventRecorder(session.Events).Track<FindCollected>().Track<BalanceChanged>();
            var find = session.Finds.DevSpawn(kind, ZoneA);
            Assert.IsTrue(session.Finds.Collect(find.Id));
            Assert.AreEqual((decimal)value, session.Economy.BalanceCoins);
            Assert.AreEqual((decimal)value, session.State.Lifetime.CoinsEarned);
            Assert.AreEqual((decimal)value, session.State.Lifetime.CoinsFound);
            Assert.AreEqual(1, session.State.Lifetime.FindsCollected);
            CollectionAssert.IsEmpty(session.Finds.Pending);
            Assert.AreEqual(2, events.Recorded.Count);
            Assert.AreEqual(new FindCollected(find.Id, kind, value, value), events.Recorded[0]);
            Assert.AreEqual(new BalanceChanged(value), events.Recorded[1]);
        }

        [Test]
        public void ASecondPickupOfTheSameFindReturnsFalse()
        {
            var session = RollsOnly(new ScriptedRandom());
            var find = session.Finds.DevSpawn(FindKind.COIN, ZoneA);
            session.Finds.Collect(find.Id);
            Assert.IsFalse(session.Finds.Collect(find.Id));
            Assert.IsFalse(session.Finds.Collect(99));
            Assert.AreEqual(1m, session.Economy.BalanceCoins);
        }

        [Test]
        public void NothingIsPickedUpWhilePaused()
        {
            var session = RollsOnly(new ScriptedRandom());
            var find = session.Finds.DevSpawn(FindKind.COIN, ZoneA);
            session.Paused = true;
            Assert.IsFalse(session.Finds.Collect(find.Id));
            Assert.AreEqual(1, session.Finds.Pending.Count);
            Assert.AreEqual(0m, session.Economy.BalanceCoins);
        }

        [Test]
        public void IdsCountUpFromOne()
        {
            var session = RollsOnly(new ScriptedRandom());
            var ids = new List<int>();
            for (var i = 0; i < 3; i++)
            {
                ids.Add(session.Finds.DevSpawn(FindKind.COIN, ZoneA).Id);
            }

            CollectionAssert.AreEqual(new[] { 1, 2, 3 }, ids);
        }

        [Test]
        public void LandingMovesAPendingFindAndIgnoresAnUnknownId()
        {
            var session = RollsOnly(new ScriptedRandom());
            var find = session.Finds.DevSpawn(FindKind.BUNDLE, ZoneA);
            session.Finds.Land(find.Id, new Vector3(1, 0.5f, 2));
            session.Finds.Land(42, new Vector3(9, 9, 9));
            Assert.AreEqual(new Vector3(1, 0.5f, 2), session.Finds.Pending[0].Position);
        }

        [Test]
        public void SpawningAtAnUnknownZoneThrows()
        {
            var session = RollsOnly(new ScriptedRandom());
            Assert.Throws<KeyNotFoundException>(() => session.Finds.DevSpawn(FindKind.COIN, new ZoneId("no-such-zone")));
        }
    }
}
