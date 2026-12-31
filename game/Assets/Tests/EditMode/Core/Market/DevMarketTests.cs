using Golden.Core.Economy;
using Golden.Core.Market;
using Golden.Core.Tests.Support;
using NUnit.Framework;
using static Golden.Core.Tests.Market.MarketFixture;

namespace Golden.Core.Tests.Market
{
    public sealed class DevMarketTests
    {
        [Test]
        public void DevGrantFreeAppliesWithoutSpending()
        {
            var probe = Probe("probe", 5, 5);
            var session = SessionWith(probe);
            session.Economy.DevAddCoins(1);
            var events = new EventRecorder(session.Events).Track<BalanceChanged>().Track<ItemPurchased>();
            session.Market.DevGrantFree(IdOf("probe"));
            Assert.AreEqual(1, session.Market.Level(IdOf("probe")));
            Assert.AreEqual(1m, session.Economy.BalanceCoins);
            CollectionAssert.AreEqual(new[] { 1 }, probe.Applied);
            CollectionAssert.AreEqual(new object[] { new ItemPurchased(IdOf("probe"), 1, 0m, 1m) }, events.Recorded);
        }

        [Test]
        public void DevGrantFreeStopsAtMax()
        {
            var probe = Probe("probe", 5, 5);
            var session = SessionWith(probe);
            session.Market.DevGrantFree(IdOf("probe"));
            session.Market.DevGrantFree(IdOf("probe"));
            var events = new EventRecorder(session.Events).Track<ItemPurchased>();
            session.Market.DevGrantFree(IdOf("probe"));
            Assert.AreEqual(2, session.Market.Level(IdOf("probe")));
            CollectionAssert.AreEqual(new[] { 1, 2 }, probe.Applied);
            CollectionAssert.IsEmpty(events.Recorded);
        }
    }
}
