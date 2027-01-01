using System;
using System.Collections.Generic;
using System.Linq;
using System.Numerics;
using Golden.Core.Boss;
using Golden.Core.Ids;
using Golden.Core.Session;
using Golden.Core.Tests.Support;
using NUnit.Framework;

namespace Golden.Core.Tests.Boss
{
    /// <summary>docs/specs/27-final-boss.md rule 3.3: boss hair lives apart from the level's hair.</summary>
    public sealed class BossHairTests
    {
        private GameSession _session = null!;
        private EventRecorder _events = null!;

        private BossHair Hair => _session.BossHair;

        private static Vector3 At(float x, float z) => new Vector3(x, -200, z);

        [SetUp]
        public void Create()
        {
            _session = BossFixture.NewSession();
            _events = new EventRecorder(_session.Events).Track<BossPileAdded>().Track<BossPileChanged>().Track<BossPileCleared>().Track<BossHairCleared>();
        }

        [Test]
        public void IdsCountUpFromBossOneAcrossTheSession()
        {
            var first = Hair.Add(BossPileKind.CLUMP, At(0, 0), 0.4, 6);
            var second = Hair.Add(BossPileKind.HOLE, At(1, 0), 0.8, 10);
            Assert.AreEqual(new ZoneId("boss-1"), first.Id);
            Assert.AreEqual(new ZoneId("boss-2"), second.Id);
            Hair.ClearAll();
            Assert.AreEqual(new ZoneId("boss-3"), Hair.Add(BossPileKind.MOUND, At(2, 0), 0.9, 14).Id);
        }

        [Test]
        public void AddingAPileKeepsItsValuesAndPublishes()
        {
            var pile = Hair.Add(BossPileKind.HOLE, At(3, 4), 0.8, 10);
            Assert.AreEqual(BossPileKind.HOLE, pile.Kind);
            Assert.AreEqual(At(3, 4), pile.Center);
            Assert.AreEqual(0.8, pile.RadiusMeters);
            Assert.AreEqual(10, pile.InitialHair);
            Assert.AreEqual(10, pile.RemainingHair);
            Assert.AreEqual(1, pile.RemainingFraction);
            CollectionAssert.AreEqual(new[] { pile }, Hair.Piles);
            Assert.IsTrue(Hair.Contains(pile.Id));
            Assert.AreEqual(10, Hair.Remaining(pile.Id));
            CollectionAssert.AreEqual(new object[] { new BossPileAdded(pile.Id, BossPileKind.HOLE, At(3, 4), 0.8, 10) }, _events.Recorded);
        }

        [Test]
        public void RemovalClampsCountsBossHairAndClearsThePile()
        {
            var pile = Hair.Add(BossPileKind.CLUMP, At(0, 0), 0.4, 10);
            _events.Clear();
            Assert.AreEqual(4, Hair.Remove(pile.Id, 4));
            Assert.AreEqual(6, Hair.Remaining(pile.Id));
            Assert.AreEqual(4, _session.State.Lifetime.BossHairCollected);
            Assert.AreEqual(0, _session.State.Lifetime.HairCollected);

            Assert.AreEqual(6, Hair.Remove(pile.Id, 100));
            Assert.AreEqual(10, _session.State.Lifetime.BossHairCollected);
            Assert.IsFalse(Hair.Contains(pile.Id));
            Assert.AreEqual(0, Hair.Remaining(pile.Id));
            CollectionAssert.IsEmpty(Hair.Piles);
            CollectionAssert.AreEqual(
                new object[] { new BossPileChanged(pile.Id, 0.6), new BossPileChanged(pile.Id, 0), new BossPileCleared(pile.Id) },
                _events.Recorded);
        }

        [Test]
        public void HairLeftBelowTheCleanEpsilonBecomesZero()
        {
            var pile = Hair.Add(BossPileKind.CLUMP, At(0, 0), 0.4, 10);
            Assert.AreEqual(9.995, Hair.Remove(pile.Id, 9.995), 1e-12);
            Assert.AreEqual(0, pile.RemainingHair);
            Assert.IsFalse(Hair.Contains(pile.Id));
            Assert.AreEqual(1, _events.Of<BossPileCleared>().Count);
        }

        [Test]
        public void RemovingNothingOrFromAGonePileReturnsZero()
        {
            var pile = Hair.Add(BossPileKind.CLUMP, At(0, 0), 0.4, 10);
            _events.Clear();
            Assert.AreEqual(0, Hair.Remove(pile.Id, 0));
            Assert.AreEqual(0, Hair.Remove(new ZoneId("boss-99"), 5));
            CollectionAssert.IsEmpty(_events.Recorded);
            Assert.AreEqual(0, _session.State.Lifetime.BossHairCollected);
        }

        [TestCase(-1.0)]
        [TestCase(double.NaN)]
        [TestCase(double.PositiveInfinity)]
        public void ABadAmountThrows(double amount)
        {
            var pile = Hair.Add(BossPileKind.CLUMP, At(0, 0), 0.4, 10);
            Assert.Throws<ArgumentOutOfRangeException>(() => Hair.Remove(pile.Id, amount));
        }

        [Test]
        public void OnlyAMoundAtOrAboveTheThresholdBlocks()
        {
            var clump = Hair.Add(BossPileKind.CLUMP, At(0, 0), 0.4, 10);
            var hole = Hair.Add(BossPileKind.HOLE, At(2, 0), 0.8, 10);
            var mound = Hair.Add(BossPileKind.MOUND, At(4, 0), 0.9, 10);
            Assert.IsFalse(clump.IsBlocking);
            Assert.IsFalse(hole.IsBlocking);
            Assert.IsTrue(mound.IsBlocking);
            Hair.Remove(mound.Id, 9);
            Assert.IsTrue(mound.IsBlocking, "1 of 10 is the 0.10 threshold");
            Hair.Remove(mound.Id, 0.5);
            Assert.IsFalse(mound.IsBlocking);
        }

        [Test]
        public void PilesIntersectingListsPilesWithHairInIdOrder()
        {
            for (var i = 0; i < 11; i++)
            {
                Hair.Add(BossPileKind.CLUMP, At(i * 0.1f, 0), 0.4, 6);
            }

            Hair.Add(BossPileKind.CLUMP, At(50, 0), 0.4, 6);
            var results = new List<ZoneId> { new ZoneId("stale") };
            Hair.PilesIntersecting(At(0, 0), 1, results);
            CollectionAssert.AreEqual(
                new[] { "boss-1", "boss-10", "boss-11", "boss-2", "boss-3", "boss-4", "boss-5", "boss-6", "boss-7", "boss-8", "boss-9" },
                results.Select(id => id.Value).ToArray());

            Hair.Remove(new ZoneId("boss-10"), 6);
            Hair.PilesIntersecting(At(0, 0), 1, results);
            CollectionAssert.DoesNotContain(results, new ZoneId("boss-10"));
            Hair.PilesIntersecting(At(50, 0), 0.1, results);
            CollectionAssert.AreEqual(new[] { new ZoneId("boss-12") }, results);
        }

        [Test]
        public void GrowAddsHairToAStandingPile()
        {
            var hole = Hair.Add(BossPileKind.HOLE, At(0, 0), 0.8, 10);
            _events.Clear();
            Hair.Grow(hole.Id, 5);
            Assert.AreEqual(15, hole.RemainingHair);
            Assert.AreEqual(1.5, hole.RemainingFraction);
            Hair.Grow(hole.Id, 0);
            Hair.Grow(new ZoneId("boss-99"), 5);
            CollectionAssert.AreEqual(new object[] { new BossPileChanged(hole.Id, 1.5) }, _events.Recorded);
        }

        [Test]
        public void DiscardRemovesAPileWhateverItsHair()
        {
            var hole = Hair.Add(BossPileKind.HOLE, At(0, 0), 0.8, 10);
            _events.Clear();
            Hair.Discard(hole.Id);
            Hair.Discard(hole.Id);
            Assert.IsFalse(Hair.Contains(hole.Id));
            CollectionAssert.AreEqual(new object[] { new BossPileCleared(hole.Id) }, _events.Recorded);
            Assert.AreEqual(0, _session.State.Lifetime.BossHairCollected);
        }

        [Test]
        public void ClearAllRemovesEveryPile()
        {
            Hair.Add(BossPileKind.CLUMP, At(0, 0), 0.4, 6);
            Hair.Add(BossPileKind.MOUND, At(3, 0), 0.9, 14);
            _events.Clear();
            Hair.ClearAll();
            CollectionAssert.IsEmpty(Hair.Piles);
            CollectionAssert.AreEqual(new object[] { new BossHairCleared() }, _events.Recorded);
        }
    }
}
