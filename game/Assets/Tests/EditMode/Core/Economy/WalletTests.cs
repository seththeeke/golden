using System;
using Golden.Core.Economy;
using Golden.Core.Session;
using Golden.Core.Testing;
using Golden.Core.Tests.Support;
using NUnit.Framework;

namespace Golden.Core.Tests.Economy
{
    public sealed class WalletTests
    {
        private GameSession _session = null!;
        private EventRecorder _events = null!;

        [SetUp]
        public void Create()
        {
            _session = TestDefinitions.Session();
            _events = new EventRecorder(_session.Events).Track<BalanceChanged>();
        }

        [Test]
        public void SpendingTheExactBalanceLeavesZero()
        {
            _session.Economy.DevSetCoins(25);
            Assert.IsTrue(_session.Economy.TrySpend(25));
            Assert.AreEqual(0m, _session.Economy.BalanceCoins);
            Assert.AreEqual(25m, _session.State.Lifetime.CoinsSpent);
        }

        [Test]
        public void SpendingAboveTheBalanceFailsAndChangesNothing()
        {
            _session.Economy.DevSetCoins(5);
            _events.Clear();
            Assert.IsFalse(_session.Economy.TrySpend(5.01m));
            Assert.AreEqual(5m, _session.Economy.BalanceCoins);
            CollectionAssert.IsEmpty(_events.Recorded);
        }

        [Test]
        public void NegativeAmountsThrow()
        {
            Assert.Throws<ArgumentOutOfRangeException>(() => _session.Economy.TrySpend(-1));
            Assert.Throws<ArgumentOutOfRangeException>(() => _session.Economy.DevAddCoins(-1));
            Assert.Throws<ArgumentOutOfRangeException>(() => _session.Economy.DevSetCoins(-1));
        }

        [Test]
        public void DevCommandsRoundDownAndPublish()
        {
            _session.Economy.DevAddCoins(9.579m);
            _session.Economy.DevAddCoins(0.019m);
            Assert.AreEqual(9.58m, _session.Economy.BalanceCoins);
            _session.Economy.DevSetCoins(1.999m);
            Assert.AreEqual(1.99m, _session.Economy.BalanceCoins);
            CollectionAssert.AreEqual(new object[] { new BalanceChanged(9.57m), new BalanceChanged(9.58m), new BalanceChanged(1.99m) }, _events.Recorded);
        }
    }
}
