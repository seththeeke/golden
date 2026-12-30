using Golden.Core.Economy;
using Golden.Core.Session;
using Golden.Core.Testing;
using Golden.Core.Tests.Support;
using NUnit.Framework;

namespace Golden.Core.Tests.Economy
{
    public sealed class DepositTests
    {
        private GameSession _session = null!;
        private EventRecorder _events = null!;

        [SetUp]
        public void Create()
        {
            _session = TestDefinitions.Session();
            _events = new EventRecorder(_session.Events).Track<HairDeposited>().Track<BalanceChanged>().Track<DepositRejected>();
        }

        private DepositResult Deposit(double hair)
        {
            _session.Container.Add(hair);
            return _session.Economy.Deposit();
        }

        [Test]
        public void HundredHairPaysTenAndEmptiesTheContainer()
        {
            var result = Deposit(100);
            Assert.AreEqual(DepositOutcome.DEPOSITED, result.Outcome);
            Assert.AreEqual(100, result.HairDeposited);
            Assert.AreEqual(10.00m, result.CoinsEarned);
            Assert.AreEqual(10.00m, _session.Economy.BalanceCoins);
            Assert.AreEqual(0, _session.Container.ContentsHair);
        }

        [Test]
        public void NinetyFivePaysNineFifty()
        {
            Assert.AreEqual(9.50m, Deposit(95).CoinsEarned);
        }

        [Test]
        public void CarryCompletesTheNextDeposit()
        {
            _session.State.Wallet.CarryHair = 0.04;
            Assert.AreEqual(10.00m, Deposit(99.99).CoinsEarned);
            Assert.AreEqual(0.03, _session.State.Wallet.CarryHair, 1e-9);
        }

        [Test]
        public void TinyDepositsKeepEveryHair()
        {
            Assert.AreEqual(0.00m, Deposit(0.05).CoinsEarned);
            Assert.AreEqual(0.01m, Deposit(0.05).CoinsEarned);
            Assert.AreEqual(0.00m, Deposit(0.05).CoinsEarned);
            Assert.AreEqual(0.01m, _session.Economy.BalanceCoins);
            Assert.AreEqual(0.05, _session.State.Wallet.CarryHair, 1e-9);
        }

        [Test]
        public void EmptyContainerIsRejected()
        {
            var result = _session.Economy.Deposit();
            Assert.AreEqual(DepositOutcome.NOTHING_TO_DEPOSIT, result.Outcome);
            Assert.AreEqual(0m, result.CoinsEarned);
            CollectionAssert.AreEqual(new object[] { new DepositRejected(DepositOutcome.NOTHING_TO_DEPOSIT) }, _events.Recorded);
            Assert.AreEqual(0, _session.State.Lifetime.Deposits);
        }

        [Test]
        public void LifetimeTotalsUpdate()
        {
            Deposit(100);
            Deposit(50);
            var lifetime = _session.State.Lifetime;
            Assert.AreEqual(150, lifetime.HairDeposited);
            Assert.AreEqual(15m, lifetime.CoinsEarned);
            Assert.AreEqual(2, lifetime.Deposits);
        }

        [Test]
        public void HairDepositedThenBalanceChanged()
        {
            Deposit(100);
            CollectionAssert.AreEqual(new object[] { new HairDeposited(100, 10m, 10m), new BalanceChanged(10m) }, _events.Recorded);
        }
    }
}
