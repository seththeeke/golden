using System;
using System.Numerics;
using Golden.Core.Collection;
using Golden.Core.Economy;
using Golden.Core.Ids;
using Golden.Core.Session;
using Golden.Core.Testing;
using Golden.Core.Tests.Support;
using NUnit.Framework;
using static Golden.Core.Tests.Collection.TierFixture;

namespace Golden.Core.Tests.Collection
{
    /// <summary>docs/specs/16-equipment-tiers.md rule 3.2: a banking tool sends its hair straight to the wallet.</summary>
    public sealed class BankedCollectionTests
    {
        private GameSession _session = null!;
        private EventRecorder _events = null!;

        private static ZoneId Pile => new ZoneId("pile");

        [SetUp]
        public void Create()
        {
            _session = NewSession(TestDefinitions.Zone("pile", 5000));
            _session.Loadout.Grant(Obliterator);
            _events = new EventRecorder(_session.Events).Track<HairBanked>().Track<BalanceChanged>().Track<HairDeposited>().Track<CollectionDenied>();
        }

        [Test]
        public void AQuarterSecondHoldBanks2916HairAs291Point6Coins()
        {
            var result = _session.Collection.Collect(AreaHold(Vector3.Zero, 0.25));
            Assert.AreEqual(CollectionOutcome.COLLECTED, result.Outcome);
            Assert.AreEqual(2916, result.CollectedHair, 1e-9);
            Assert.AreEqual(5000 - 2916, _session.Hair.Remaining(Pile), 1e-9);
            Assert.AreEqual(291.6m, _session.Economy.BalanceCoins);
            Assert.AreEqual(0, _session.Container.ContentsHair);
            CollectionAssert.AreEqual(new[] { Pile }, _session.Collection.LastTouchedZones);
            var lifetime = _session.State.Lifetime;
            Assert.AreEqual(2916, lifetime.HairCollected, 1e-9);
            Assert.AreEqual(2916, lifetime.HairDeposited, 1e-9);
            Assert.AreEqual(291.6m, lifetime.CoinsEarned);
            Assert.AreEqual(0, lifetime.Deposits);
            CollectionAssert.AreEqual(new object[] { new HairBanked(2916, 291.6m, 291.6m), new BalanceChanged(291.6m) }, _events.Recorded);
        }

        [Test]
        public void TheCarryJoinsTheBankedHair()
        {
            _session.State.Wallet.CarryHair = 5;
            _session.Collection.Collect(AreaHold(Vector3.Zero, 0.25));
            Assert.AreEqual(292.1m, _session.Economy.BalanceCoins);
            Assert.AreEqual(0, _session.State.Wallet.CarryHair, 1e-9);
        }

        [Test]
        public void AFullContainerDoesNotStopABankingTool()
        {
            _session.Container.DevFill();
            var full = _session.Container.ContentsHair;
            for (var frame = 0; frame < 3; frame++)
            {
                Assert.AreEqual(CollectionOutcome.COLLECTED, _session.Collection.Collect(AreaHold(Vector3.Zero, 0.1)).Outcome);
            }

            Assert.AreEqual(full, _session.Container.ContentsHair);
            Assert.AreEqual(349.92m, _session.Economy.BalanceCoins);
            CollectionAssert.IsEmpty(_events.Of<CollectionDenied>());
            CollectionAssert.IsEmpty(_events.Of<HairDeposited>());
        }

        [Test]
        public void ABankingToolTakesNoMoreThanThePileHolds()
        {
            var session = NewSession(TestDefinitions.Zone("pile", 100));
            session.Loadout.Grant(Obliterator);
            var result = session.Collection.Collect(AreaHold(Vector3.Zero, 0.25));
            Assert.AreEqual(100, result.CollectedHair, 1e-9);
            Assert.AreEqual(10m, session.Economy.BalanceCoins);
            Assert.AreEqual(CollectionOutcome.NO_TARGET, session.Collection.Collect(AreaHold(Vector3.Zero, 0.25)).Outcome);
        }

        [Test]
        public void ABankingToolWithNoEconomyThrows()
        {
            var collection = new CollectionSystem(_session.State, _session.Hair, _session.Container, _session.Loadout, _session.Stats, _session.Events, () => false);
            Assert.Throws<InvalidOperationException>(() => collection.Collect(AreaHold(Vector3.Zero, 0.25)));
            Assert.AreEqual(5000, _session.Hair.Remaining(Pile));
        }

        [Test]
        public void ABaggingToolWithNoEconomyStillWorks()
        {
            var collection = new CollectionSystem(_session.State, _session.Hair, _session.Container, _session.Loadout, _session.Stats, _session.Events, () => false);
            _session.Loadout.Equip(Tweezers);
            Assert.AreEqual(2, collection.Collect(new CollectionRequest(RequestKind.USE, 0, Pile, 1, Vector3.Zero)).CollectedHair);
            Assert.AreEqual(2, _session.Container.ContentsHair);
        }

        [Test]
        public void BankPaysWithTheCarryAndKeepsTheRemainder()
        {
            _session.State.Wallet.CarryHair = 0.04;
            Assert.AreEqual(10.00m, _session.Economy.Bank(99.99));
            Assert.AreEqual(0.03, _session.State.Wallet.CarryHair, 1e-9);
            Assert.AreEqual(10.00m, _session.Economy.BalanceCoins);
            Assert.AreEqual(99.99, _session.State.Lifetime.HairDeposited, 1e-9);
            Assert.AreEqual(10.00m, _session.State.Lifetime.CoinsEarned);
            Assert.AreEqual(0, _session.State.Lifetime.Deposits);
            Assert.AreEqual(0, _session.State.Lifetime.HairCollected);
            CollectionAssert.AreEqual(new object[] { new HairBanked(99.99, 10.00m, 10.00m), new BalanceChanged(10.00m) }, _events.Recorded);
        }

        [Test]
        public void BankingNothingDoesNothing()
        {
            Assert.AreEqual(0m, _session.Economy.Bank(0));
            Assert.AreEqual(0m, _session.Economy.BalanceCoins);
            Assert.AreEqual(0, _session.State.Lifetime.HairDeposited);
            CollectionAssert.IsEmpty(_events.Recorded);
        }

        [TestCase(-1.0)]
        [TestCase(double.NaN)]
        [TestCase(double.PositiveInfinity)]
        [TestCase(double.NegativeInfinity)]
        public void BankRejectsANegativeOrNonFiniteAmount(double hair)
        {
            Assert.Throws<ArgumentOutOfRangeException>(() => _session.Economy.Bank(hair));
            Assert.AreEqual(0m, _session.Economy.BalanceCoins);
            CollectionAssert.IsEmpty(_events.Recorded);
        }

        [Test]
        public void BankLeavesTheContainerAlone()
        {
            _session.Container.Add(40);
            _session.Economy.Bank(50);
            Assert.AreEqual(40, _session.Container.ContentsHair);
            Assert.AreEqual(5m, _session.Economy.BalanceCoins);
        }
    }
}
