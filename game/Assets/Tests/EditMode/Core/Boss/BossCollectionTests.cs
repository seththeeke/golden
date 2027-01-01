using System.Numerics;
using Golden.Core.Boss;
using Golden.Core.Collection;
using Golden.Core.Economy;
using Golden.Core.Ids;
using Golden.Core.Session;
using Golden.Core.Tests.Support;
using NUnit.Framework;
using static Golden.Core.Tests.Boss.BossFixture;

namespace Golden.Core.Tests.Boss
{
    /// <summary>docs/specs/27-final-boss.md rules 3.3.3 and 3.3.4: the player's tools take boss hair, which never enters the container.</summary>
    public sealed class BossCollectionTests
    {
        private GameSession _session = null!;
        private EventRecorder _events = null!;

        private static ZoneId ZoneA => new ZoneId("zone-a");

        /// <summary>zone-a's center, where a boss pile shares an area tool's sphere with it.</summary>
        private static Vector3 AtZoneA => new Vector3(0, 0, 5);

        private static Vector3 InArena => new Vector3(0, -200, 45);

        [SetUp]
        public void Create()
        {
            _session = NewSession();
            _events = new EventRecorder(_session.Events).Track<HairBanked>().Track<CollectionDenied>().Track<ToolUsed>();
        }

        private BossPile Pile(Vector3 at, double hair = 6, BossPileKind kind = BossPileKind.CLUMP) => _session.BossHair.Add(kind, at, 0.4, hair);

        private void AssertNothingButBossHair(double bossHair)
        {
            Assert.AreEqual(0, _session.Container.ContentsHair);
            Assert.AreEqual(0, _session.Economy.BalanceCoins);
            Assert.AreEqual(0, _session.State.Lifetime.HairCollected);
            Assert.AreEqual(bossHair, _session.State.Lifetime.BossHairCollected, 1e-9);
        }

        [Test]
        public void ATargetedToolTakesFromTheTargetedPile()
        {
            var pile = Pile(InArena);
            var result = _session.Collection.Collect(Use(pile.Id));
            Assert.AreEqual(CollectionOutcome.COLLECTED, result.Outcome);
            Assert.AreEqual(2, result.CollectedHair);
            Assert.AreEqual(4, pile.RemainingHair);
            CollectionAssert.AreEqual(new[] { pile.Id }, _session.Collection.LastTouchedZones);
            AssertNothingButBossHair(2);
            CollectionAssert.AreEqual(new object[] { new ToolUsed(Tweezers, 2) }, _events.Recorded);
        }

        [Test]
        public void ATargetedPileThatIsGoneIsNoTarget()
        {
            var pile = Pile(InArena, 2);
            _session.Collection.Collect(Use(pile.Id));
            _session.Collection.Tick(1);
            Assert.IsFalse(_session.BossHair.Contains(pile.Id));
            Assert.AreEqual(CollectionOutcome.NO_TARGET, _session.Collection.Collect(Use(pile.Id)).Outcome);
        }

        [Test]
        public void ATargetedHoldToolTakesFromTheTargetedPile()
        {
            _session.Loadout.Grant(new EquipmentId("hand-vacuum"));
            var pile = Pile(InArena, 100);
            var result = _session.Collection.Collect(TargetHold(pile.Id, 0.25));
            Assert.AreEqual(36, result.CollectedHair, 1e-9);
            Assert.AreEqual(64, pile.RemainingHair, 1e-9);
            AssertNothingButBossHair(36);
        }

        [Test]
        public void AnAreaToolSharesItsAmountOverLevelZonesAndBossPiles()
        {
            _session.Loadout.Grant(LintRoller);
            var pile = Pile(AtZoneA, 10);
            var result = _session.Collection.Collect(AreaUse(AtZoneA));
            Assert.AreEqual(CollectionOutcome.COLLECTED, result.Outcome);
            Assert.AreEqual(6, result.CollectedHair, 1e-9);
            Assert.AreEqual(100 - (600.0 / 110), _session.Hair.Remaining(ZoneA), 1e-9);
            Assert.AreEqual(10 - (60.0 / 110), pile.RemainingHair, 1e-9);
            Assert.AreEqual(600.0 / 110, _session.Container.ContentsHair, 1e-9);
            Assert.AreEqual(600.0 / 110, _session.State.Lifetime.HairCollected, 1e-9);
            Assert.AreEqual(60.0 / 110, _session.State.Lifetime.BossHairCollected, 1e-9);
            CollectionAssert.AreEqual(new[] { ZoneA, pile.Id }, _session.Collection.LastTouchedZones);
        }

        [Test]
        public void AnAreaToolOnBossPilesAloneFillsNothing()
        {
            _session.Loadout.Grant(LintRoller);
            var first = Pile(InArena, 3);
            var second = Pile(InArena + new Vector3(0.3f, 0, 0), 9);
            Assert.AreEqual(6, _session.Collection.Collect(AreaUse(InArena)).CollectedHair, 1e-9);
            Assert.AreEqual(1.5, first.RemainingHair, 1e-9);
            Assert.AreEqual(4.5, second.RemainingHair, 1e-9);
            AssertNothingButBossHair(6);
        }

        [Test]
        public void AFullContainerNeverDeniesBossHair()
        {
            _session.Container.Add(100);
            var pile = Pile(InArena);
            Assert.AreEqual(CollectionOutcome.COLLECTED, _session.Collection.Collect(Use(pile.Id)).Outcome);
            Assert.AreEqual(4, pile.RemainingHair);

            _session.Loadout.Grant(LintRoller);
            var shared = Pile(AtZoneA, 10);
            var result = _session.Collection.Collect(AreaUse(AtZoneA));
            Assert.AreEqual(CollectionOutcome.COLLECTED, result.Outcome);
            Assert.AreEqual(60.0 / 110, result.CollectedHair, 1e-9);
            Assert.AreEqual(100, _session.Hair.Remaining(ZoneA), "the level's share waits for space");
            Assert.AreEqual(10 - (60.0 / 110), shared.RemainingHair, 1e-9);
            CollectionAssert.AreEqual(new[] { shared.Id }, _session.Collection.LastTouchedZones);
            CollectionAssert.IsEmpty(_events.Of<CollectionDenied>());

            _session.Collection.Tick(1);
            Assert.AreEqual(CollectionOutcome.CONTAINER_FULL, _session.Collection.Collect(AreaUse(new Vector3(4, 0, 5))).Outcome);
        }

        [Test]
        public void ANearlyFullContainerTakesOnlyItsSpaceOfTheLevelShare()
        {
            _session.Loadout.Grant(LintRoller);
            _session.Container.Add(99);
            var pile = Pile(AtZoneA, 10);
            var result = _session.Collection.Collect(AreaUse(AtZoneA));
            Assert.AreEqual(1 + (60.0 / 110), result.CollectedHair, 1e-9);
            Assert.AreEqual(99, _session.Hair.Remaining(ZoneA), 1e-9);
            Assert.AreEqual(100, _session.Container.ContentsHair, 1e-9);
            Assert.AreEqual(10 - (60.0 / 110), pile.RemainingHair, 1e-9);
        }

        [Test]
        public void AZoneClearingToolEmptiesBossPiles()
        {
            _session.Loadout.Grant(Mjolnir);
            var pile = Pile(InArena, 14, BossPileKind.MOUND);
            var result = _session.Collection.Collect(Use(pile.Id));
            Assert.AreEqual(CollectionOutcome.COLLECTED, result.Outcome);
            Assert.AreEqual(14, result.CollectedHair);
            Assert.IsFalse(_session.BossHair.Contains(pile.Id));
            AssertNothingButBossHair(14);
        }

        [Test]
        public void ABankingToolBanksNoCoinsForBossHair()
        {
            _session.Loadout.Grant(Obliterator);
            var pile = Pile(InArena, 100);
            var result = _session.Collection.Collect(AreaHold(InArena, 0.001));
            Assert.AreEqual(11.664, result.CollectedHair, 1e-9);
            Assert.AreEqual(100 - 11.664, pile.RemainingHair, 1e-9);
            AssertNothingButBossHair(11.664);
            CollectionAssert.IsEmpty(_events.Of<HairBanked>());

            Pile(AtZoneA, 10);
            _session.Collection.Collect(AreaHold(AtZoneA, 0.001));
            Assert.AreEqual(1, _events.Of<HairBanked>().Count, "the level's share banks");
            Assert.AreEqual(11.664 * 100 / 110, _events.Of<HairBanked>()[0].Hair, 1e-9);
        }

        [Test]
        public void ABlackHoleTakesBossHairAndBanksOnlyLevelHair()
        {
            _session.Loadout.Grant(BlackHoles);
            var pile = Pile(InArena, 100);
            Assert.AreEqual(ThrowOutcome.THROWN, _session.BlackHoles.TryThrow(InArena, out var id));
            _session.BlackHoles.Land(id, InArena);
            _session.BlackHoles.Tick(0.001);
            Assert.AreEqual(100 - 34.992, pile.RemainingHair, 1e-9);
            CollectionAssert.AreEqual(new[] { pile.Id }, _session.BlackHoles.Bodies[0].TouchedZones);
            AssertNothingButBossHair(34.992);

            var session = NewSession();
            session.Loadout.Grant(BlackHoles);
            session.BossHair.Add(BossPileKind.CLUMP, AtZoneA, 0.4, 10);
            session.BlackHoles.TryThrow(AtZoneA, out var second);
            session.BlackHoles.Land(second, AtZoneA);
            session.BlackHoles.Tick(0.001);
            Assert.AreEqual(34.992 * 100 / 110, session.State.Lifetime.HairCollected, 1e-9);
            Assert.AreEqual(34.992 * 10 / 110, session.State.Lifetime.BossHairCollected, 1e-9);
            Assert.AreEqual(3.4992 * 100 / 110, (double)session.Economy.BalanceCoins, 0.01);
        }

        [Test]
        public void ASystemWithNoBossHairStillCollectsLevelHair()
        {
            var collection = new CollectionSystem(_session.State, _session.Hair, _session.Container, _session.Loadout, _session.Stats, _session.Events, () => false);
            Assert.AreEqual(2, collection.Collect(Use(ZoneA)).CollectedHair);
            var holes = new BlackHoleSystem(_session.State, _session.Hair, _session.Loadout, _session.Stats, _session.Economy, _session.Events, () => false);
            CollectionAssert.IsEmpty(holes.Bodies);
        }
    }
}
