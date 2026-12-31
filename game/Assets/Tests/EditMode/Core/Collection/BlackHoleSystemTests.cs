using System;
using System.Linq;
using System.Numerics;
using Golden.Core.Collection;
using Golden.Core.Economy;
using Golden.Core.Ids;
using Golden.Core.Session;
using Golden.Core.Stats;
using Golden.Core.Testing;
using Golden.Core.Tests.Support;
using NUnit.Framework;
using static Golden.Core.Tests.Collection.TierFixture;

namespace Golden.Core.Tests.Collection
{
    /// <summary>docs/specs/16-equipment-tiers.md rule 3.3: thrown black holes fly, land, pull hair into the wallet and collapse.</summary>
    public sealed class BlackHoleSystemTests
    {
        private static readonly Vector3 Hand = new Vector3(0, 1.5f, -3);
        private GameSession _session = null!;
        private EventRecorder _events = null!;

        private BlackHoleSystem BlackHoleSystem => _session.BlackHoles;

        private static ZoneId Big => new ZoneId("big");

        private static ZoneId Small => new ZoneId("small");

        private static ZoneId Far => new ZoneId("far");

        [SetUp]
        public void Create()
        {
            _session = NewSession(TestDefinitions.Zone("big", 30000), TestDefinitions.Zone("small", 10000, 1.5), TestDefinitions.Zone("far", 500, 20));
            _session.Loadout.Grant(BlackHoles);
            _events = new EventRecorder(_session.Events)
                .Track<ToolActivated>().Track<BlackHoleThrown>().Track<BlackHoleLanded>().Track<BlackHoleCollapsed>().Track<HairBanked>().Track<BalanceChanged>().Track<HairDeposited>();
        }

        private int Throw()
        {
            Assert.AreEqual(ThrowOutcome.THROWN, BlackHoleSystem.TryThrow(Hand, out var id));
            return id;
        }

        private int ThrowAndLand(Vector3 at)
        {
            var id = Throw();
            BlackHoleSystem.Land(id, at);
            return id;
        }

        private BlackHole Body(int id) => BlackHoleSystem.Bodies.Single(body => body.Id == id);

        [Test]
        public void ANewSessionHasNoBodies()
        {
            var session = NewSession();
            CollectionAssert.IsEmpty(session.BlackHoles.Bodies);
            Assert.AreEqual(0, session.BlackHoles.ActiveCount);
            Assert.AreEqual(0, session.BlackHoles.CooldownRemainingSeconds);
        }

        [Test]
        public void AThrowAddsAFlyingBodyStartsTheCooldownAndPublishes()
        {
            var id = Throw();
            Assert.AreEqual(1, id);
            var body = Body(id);
            Assert.AreEqual(BlackHoleState.FLYING, body.State);
            Assert.AreEqual(Hand, body.Position);
            Assert.AreEqual(0, body.AgeSeconds);
            Assert.AreEqual(0, body.LifeRemainingSeconds);
            CollectionAssert.IsEmpty(body.TouchedZones);
            Assert.AreEqual(1, BlackHoleSystem.ActiveCount);
            Assert.AreEqual(0.5, BlackHoleSystem.CooldownRemainingSeconds, 1e-9);
            CollectionAssert.AreEqual(new object[] { new ToolActivated(BlackHoles), new BlackHoleThrown(1) }, _events.Recorded);
        }

        [Test]
        public void PausedComesFirst()
        {
            Throw();
            _session.Paused = true;
            Assert.AreEqual(ThrowOutcome.PAUSED, BlackHoleSystem.TryThrow(Hand, out var id));
            Assert.AreEqual(0, id);
            _session.Loadout.Equip(Tweezers);
            Assert.AreEqual(ThrowOutcome.PAUSED, BlackHoleSystem.TryThrow(Hand, out _));
        }

        [Test]
        public void TheCooldownRefusesUntilItRunsOut()
        {
            Throw();
            Assert.AreEqual(ThrowOutcome.COOLING_DOWN, BlackHoleSystem.TryThrow(Hand, out var id));
            Assert.AreEqual(0, id);
            BlackHoleSystem.Tick(0.3);
            Assert.AreEqual(0.2, BlackHoleSystem.CooldownRemainingSeconds, 1e-9);
            Assert.AreEqual(ThrowOutcome.COOLING_DOWN, BlackHoleSystem.TryThrow(Hand, out _));
            BlackHoleSystem.Tick(0.3);
            Assert.AreEqual(0, BlackHoleSystem.CooldownRemainingSeconds);
            Assert.AreEqual(2, Throw());
        }

        [Test]
        public void AtMostFiveBodiesLiveAtOnce()
        {
            for (var i = 0; i < 5; i++)
            {
                ThrowAndLand(new Vector3(40 + (i * 3), 0, 40));
                BlackHoleSystem.Tick(0.5);
            }

            Assert.AreEqual(5, BlackHoleSystem.ActiveCount);
            Assert.AreEqual(ThrowOutcome.LIMIT_REACHED, BlackHoleSystem.TryThrow(Hand, out var id));
            Assert.AreEqual(0, id);
            Assert.AreEqual(5, BlackHoleSystem.ActiveCount);
            Assert.AreEqual(5, _events.Of<BlackHoleThrown>().Count);
        }

        [Test]
        public void TheCooldownComesBeforeTheLimitAndTheLimitBeforeTheTool()
        {
            for (var i = 0; i < 5; i++)
            {
                Throw();
                if (i < 4)
                {
                    BlackHoleSystem.Tick(0.5);
                }
            }

            Assert.AreEqual(ThrowOutcome.COOLING_DOWN, BlackHoleSystem.TryThrow(Hand, out _));
            BlackHoleSystem.Tick(0.5);
            Assert.AreEqual(ThrowOutcome.LIMIT_REACHED, BlackHoleSystem.TryThrow(Hand, out _));
            _session.Loadout.Equip(Tweezers);
            Assert.AreEqual(ThrowOutcome.NOT_A_THROWER, BlackHoleSystem.TryThrow(Hand, out _));
        }

        [Test]
        public void AToolThatIsNotThrownCannotThrow()
        {
            var session = NewSession();
            Assert.AreEqual(ThrowOutcome.NOT_A_THROWER, session.BlackHoles.TryThrow(Hand, out var id));
            Assert.AreEqual(0, id);
            CollectionAssert.IsEmpty(session.BlackHoles.Bodies);
            Assert.AreEqual(0, session.BlackHoles.EffectiveRatePerSecond);
            Assert.AreEqual(0, session.BlackHoles.EffectiveRangeMeters);
            Assert.AreEqual(0, session.BlackHoles.EffectiveRadiusMeters);
        }

        [Test]
        public void MoveFlyingMovesOnlyAFlyingBody()
        {
            var id = Throw();
            var moved = new Vector3(1, 2, 3);
            BlackHoleSystem.MoveFlying(id, moved);
            Assert.AreEqual(moved, Body(id).Position);
            BlackHoleSystem.MoveFlying(99, Vector3.Zero);
            BlackHoleSystem.Land(id, Vector3.Zero);
            BlackHoleSystem.MoveFlying(id, moved);
            Assert.AreEqual(Vector3.Zero, Body(id).Position);
        }

        [Test]
        public void LandingMakesTheBodyActiveWithItsFullLife()
        {
            var id = Throw();
            _events.Clear();
            var ground = new Vector3(0, 0.6f, 0);
            BlackHoleSystem.Land(id, ground);
            var body = Body(id);
            Assert.AreEqual(BlackHoleState.ACTIVE, body.State);
            Assert.AreEqual(ground, body.Position);
            Assert.AreEqual(10, body.LifeRemainingSeconds);
            CollectionAssert.AreEqual(new object[] { new BlackHoleLanded(id, ground) }, _events.Recorded);
        }

        [Test]
        public void LandIgnoresUnknownAndLandedBodies()
        {
            var id = ThrowAndLand(Vector3.Zero);
            _events.Clear();
            BlackHoleSystem.Land(id, Vector3.One);
            BlackHoleSystem.Land(99, Vector3.One);
            Assert.AreEqual(Vector3.Zero, Body(id).Position);
            CollectionAssert.IsEmpty(_events.Recorded);
        }

        [Test]
        public void ABodyStillFlyingThreeSecondsAfterItsThrowLandsWhereItIs()
        {
            var id = Throw();
            var air = new Vector3(5, 4, 5);
            BlackHoleSystem.MoveFlying(id, air);
            BlackHoleSystem.Tick(2.5);
            Assert.AreEqual(BlackHoleState.FLYING, Body(id).State);
            Assert.AreEqual(2.5, Body(id).AgeSeconds, 1e-9);
            BlackHoleSystem.Tick(0.5);
            Assert.AreEqual(BlackHoleSystem.MaxFlightSeconds, Body(id).AgeSeconds, 1e-9);
            Assert.AreEqual(BlackHoleState.ACTIVE, Body(id).State);
            Assert.AreEqual(10, Body(id).LifeRemainingSeconds);
            Assert.AreEqual(new BlackHoleLanded(id, air), _events.Of<BlackHoleLanded>().Single());
        }

        [Test]
        public void AFlyingBodyPullsNothing()
        {
            var id = Throw();
            BlackHoleSystem.MoveFlying(id, Vector3.Zero);
            BlackHoleSystem.Tick(1);
            Assert.AreEqual(30000, _session.Hair.Remaining(Big));
            CollectionAssert.IsEmpty(_events.Of<HairBanked>());
        }

        [Test]
        public void AnActiveBodyPullsRateTimesDeltaSplitByRemainingHairAndBanksIt()
        {
            var id = ThrowAndLand(Vector3.Zero);
            _events.Clear();
            BlackHoleSystem.Tick(0.25);
            Assert.AreEqual(30000 - 6561, _session.Hair.Remaining(Big), 1e-6);
            Assert.AreEqual(10000 - 2187, _session.Hair.Remaining(Small), 1e-6);
            Assert.AreEqual(500, _session.Hair.Remaining(Far));
            Assert.AreEqual(874.8m, _session.Economy.BalanceCoins);
            Assert.AreEqual(8748, _session.State.Lifetime.HairCollected, 1e-6);
            Assert.AreEqual(0, _session.Container.ContentsHair);
            CollectionAssert.AreEqual(new[] { Big, Small }, Body(id).TouchedZones);
            Assert.AreEqual(9.75, Body(id).LifeRemainingSeconds, 1e-9);
            Assert.AreEqual(0.25, Body(id).AgeSeconds, 1e-9);
            CollectionAssert.AreEqual(new object[] { new HairBanked(8748, 874.8m, 874.8m), new BalanceChanged(874.8m) }, _events.Recorded);
        }

        [Test]
        public void TwoBodiesBankTogetherOncePerTick()
        {
            ThrowAndLand(Vector3.Zero);
            BlackHoleSystem.Tick(0.5);
            _events.Clear();
            ThrowAndLand(new Vector3(20, 0, 0));
            BlackHoleSystem.Tick(0.01);
            var banked = _events.Of<HairBanked>().Single();
            Assert.AreEqual(2 * 34992 * 0.01, banked.Hair, 1e-6);
            Assert.AreEqual(500 - (34992 * 0.01), _session.Hair.Remaining(Far), 1e-6);
        }

        [Test]
        public void ABodyTakesNoMoreThanThereIs()
        {
            var id = ThrowAndLand(new Vector3(20, 0, 0));
            BlackHoleSystem.Tick(1);
            Assert.AreEqual(0, _session.Hair.Remaining(Far), 1e-9);
            Assert.AreEqual(50m, _session.Economy.BalanceCoins);
            _events.Clear();
            BlackHoleSystem.Tick(1);
            CollectionAssert.IsEmpty(Body(id).TouchedZones);
            CollectionAssert.IsEmpty(_events.Recorded);
            Assert.AreEqual(8, Body(id).LifeRemainingSeconds, 1e-9);
        }

        [Test]
        public void ABodyWithNoHairInItsRadiusPullsNothingAndStillAges()
        {
            var id = ThrowAndLand(new Vector3(50, 0, 50));
            _events.Clear();
            BlackHoleSystem.Tick(1);
            CollectionAssert.IsEmpty(Body(id).TouchedZones);
            CollectionAssert.IsEmpty(_events.Recorded);
            Assert.AreEqual(0m, _session.Economy.BalanceCoins);
            Assert.AreEqual(9, Body(id).LifeRemainingSeconds, 1e-9);
        }

        [Test]
        public void ABodyCollapsesAfterItsLife()
        {
            var id = ThrowAndLand(new Vector3(50, 0, 50));
            BlackHoleSystem.Tick(9.5);
            Assert.AreEqual(1, BlackHoleSystem.ActiveCount);
            CollectionAssert.IsEmpty(_events.Of<BlackHoleCollapsed>());
            BlackHoleSystem.Tick(0.5);
            Assert.AreEqual(0, BlackHoleSystem.ActiveCount);
            CollectionAssert.IsEmpty(BlackHoleSystem.Bodies);
            CollectionAssert.AreEqual(new[] { new BlackHoleCollapsed(id) }, _events.Of<BlackHoleCollapsed>());
            Assert.AreEqual(2, Throw());
        }

        [Test]
        public void ABodyBanksOnItsLastTickBeforeCollapsing()
        {
            ThrowAndLand(new Vector3(20, 0, 0));
            BlackHoleSystem.Tick(20);
            Assert.AreEqual(50m, _session.Economy.BalanceCoins);
            Assert.AreEqual(1, _events.Of<BlackHoleCollapsed>().Count);
        }

        [Test]
        public void StatsScaleRateRangeAndRadius()
        {
            _session.Stats.AddSource(new Percent(StatId.COLLECTION_RATE, 0.25));
            _session.Stats.AddSource(new Percent(StatId.COLLECTION_RANGE, 0.2));
            _session.Stats.AddSource(new Percent(StatId.COLLECTION_RADIUS, 0.5));
            Assert.AreEqual(43740, BlackHoleSystem.EffectiveRatePerSecond, 1e-6);
            Assert.AreEqual(7.2, BlackHoleSystem.EffectiveRangeMeters, 1e-9);
            Assert.AreEqual(3.0, BlackHoleSystem.EffectiveRadiusMeters, 1e-9);
            var id = ThrowAndLand(new Vector3(-3.5f, 0, 0));
            BlackHoleSystem.Tick(0.1);
            CollectionAssert.AreEqual(new[] { Big }, Body(id).TouchedZones);
            Assert.AreEqual(30000 - 4374, _session.Hair.Remaining(Big), 1e-6);
        }

        [Test]
        public void WithoutStatsTheBaseValuesApply()
        {
            Assert.AreEqual(34992, BlackHoleSystem.EffectiveRatePerSecond);
            Assert.AreEqual(6.0, BlackHoleSystem.EffectiveRangeMeters);
            Assert.AreEqual(2.0, BlackHoleSystem.EffectiveRadiusMeters);
            var id = ThrowAndLand(new Vector3(-3.5f, 0, 0));
            BlackHoleSystem.Tick(0.1);
            CollectionAssert.IsEmpty(Body(id).TouchedZones);
        }

        [Test]
        public void BodiesKeepWorkingAfterTheToolChanges()
        {
            var flying = Throw();
            BlackHoleSystem.Tick(0.5);
            var landed = ThrowAndLand(Vector3.Zero);
            _session.Loadout.Equip(Tweezers);
            Assert.AreEqual(0, BlackHoleSystem.EffectiveRatePerSecond);
            BlackHoleSystem.Land(flying, new Vector3(50, 0, 50));
            Assert.AreEqual(10, Body(flying).LifeRemainingSeconds);
            BlackHoleSystem.Tick(0.25);
            Assert.AreEqual(9.75, Body(landed).LifeRemainingSeconds, 1e-9);
            CollectionAssert.AreEqual(new[] { Big, Small }, Body(landed).TouchedZones);
            Assert.AreEqual(874.8m, _session.Economy.BalanceCoins);
        }

        [Test]
        public void PausedTickChangesNothing()
        {
            var id = ThrowAndLand(Vector3.Zero);
            _session.Paused = true;
            BlackHoleSystem.Tick(1);
            Assert.AreEqual(0.5, BlackHoleSystem.CooldownRemainingSeconds, 1e-9);
            Assert.AreEqual(10, Body(id).LifeRemainingSeconds);
            Assert.AreEqual(30000, _session.Hair.Remaining(Big));
        }

        [Test]
        public void TheSessionTicksTheBodies()
        {
            var id = ThrowAndLand(Vector3.Zero);
            _session.Tick(0.25);
            Assert.AreEqual(9.75, Body(id).LifeRemainingSeconds, 1e-9);
            Assert.AreEqual(874.8m, _session.Economy.BalanceCoins);
        }

        [TestCase(-0.1)]
        [TestCase(double.NaN)]
        [TestCase(double.PositiveInfinity)]
        public void TickRejectsANegativeOrNonFiniteDelta(double delta)
        {
            Assert.Throws<ArgumentOutOfRangeException>(() => BlackHoleSystem.Tick(delta));
        }

        [Test]
        public void CollectThrowsWhileAThrowerIsEquipped()
        {
            Assert.Throws<ArgumentException>(() => _session.Collection.Collect(AreaHold(Vector3.Zero, 0.1)));
            Assert.Throws<ArgumentException>(() => _session.Collection.Collect(new CollectionRequest(RequestKind.USE, 0, null, 0, Vector3.Zero)));
            Assert.AreEqual(30000, _session.Hair.Remaining(Big));
        }
    }
}
