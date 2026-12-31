using System.Collections.Generic;
using System.Linq;
using Golden.Core.Definitions;
using Golden.Core.Ids;
using Golden.Core.Market;
using Golden.Core.Session;
using Golden.Core.Testing;
using Golden.Core.Tests.Support;
using NUnit.Framework;
using static Golden.Core.Tests.Market.MarketFixture;

namespace Golden.Core.Tests.Market
{
    /// <summary>docs/specs/08-pantry-and-upgrades.md rule 3.4: the development market lists dev-only offers at their own costs and prices every other level at the development price.</summary>
    public sealed class DevMarketPriceTests
    {
        private static CatalogItemId Mjolnir => IdOf("mjolnir");

        /// <summary><see cref="TestDefinitions.DevGame"/> with the five playground offers replaced by <paramref name="offers"/> next to Mjolnir.</summary>
        private static GameSession DevSessionWith(decimal devPrice, params IMarketOffer[] offers)
        {
            var all = new List<IMarketOffer> { TestDefinitions.BuyMjolnir() };
            all.AddRange(offers);
            var game = TestDefinitions.DevGame() with { Market = TestDefinitions.Market(all.ToArray()), DevMarketPriceCoins = devPrice };
            return TestDefinitions.Session(game);
        }

        private static ProbeOffer DevProbe(string id, string category) =>
            new ProbeOffer(CommonOf(id, 1, Costs(4)) with { Category = category, DevOnly = true });

        [Test]
        public void OffDevOnlyOffersAreAbsentAndPricesAreUnchanged()
        {
            var session = DevSessionWith(1m, Probe("probe", 5, 7), DevProbe("dev-probe", "Dev"));
            Assert.IsFalse(session.Market.DevMarketEnabled);
            CollectionAssert.AreEqual(new[] { "probe" }, session.Market.DescribeAll().Select(d => d.Id.Value));
            CollectionAssert.AreEqual(new[] { "Tests" }, session.Market.Categories());
            Assert.AreEqual(5m, session.Market.Describe(IdOf("probe")).NextCostCoins);
            Assert.Throws<KeyNotFoundException>(() => session.Market.Describe(Mjolnir));
            Assert.Throws<KeyNotFoundException>(() => session.Market.Purchase(Mjolnir));
            Assert.Throws<KeyNotFoundException>(() => session.Market.Level(Mjolnir));
            Assert.Throws<KeyNotFoundException>(() => session.Market.DevGrantFree(Mjolnir));
            Assert.Throws<KeyNotFoundException>(() => session.Market.Level(IdOf("ghost")));
        }

        [Test]
        public void OnMjolnirIsListedFreeFirstAndEveryOtherLevelCostsTheDevPrice()
        {
            var session = DevSessionWith(1m, Probe("probe", 5, 7), DevProbe("dev-probe", "Dev"));
            session.Market.DevMarketEnabled = true;
            CollectionAssert.AreEqual(new[] { "mjolnir", "probe", "dev-probe" }, session.Market.DescribeAll().Select(d => d.Id.Value));
            CollectionAssert.AreEqual(new[] { "Utensils", "Tests", "Dev" }, session.Market.Categories());

            var hammer = session.Market.Describe(Mjolnir);
            Assert.AreEqual(0m, hammer.NextCostCoins);
            Assert.AreEqual(OfferStatus.AVAILABLE, hammer.Status);
            Assert.AreEqual(1m, session.Market.Describe(IdOf("probe")).NextCostCoins);
            Assert.AreEqual(4m, session.Market.Describe(IdOf("dev-probe")).NextCostCoins, "a dev-only offer keeps its own cost");

            session.Economy.DevAddCoins(2m);
            Assert.AreEqual(PurchaseOutcome.PURCHASED, session.Market.Purchase(IdOf("probe")).Outcome);
            var second = session.Market.Purchase(IdOf("probe"));
            Assert.AreEqual(PurchaseOutcome.PURCHASED, second.Outcome);
            Assert.AreEqual(1m, second.CostCoins);
            Assert.AreEqual(0m, session.Economy.BalanceCoins);
            Assert.AreEqual(2, session.Market.Level(IdOf("probe")));
        }

        [Test]
        public void BuyingMjolnirWithNoCoinsOwnsAndEquipsIt()
        {
            var session = DevSessionWith(1m);
            session.Market.DevMarketEnabled = true;
            var events = new EventRecorder(session.Events).Track<ItemPurchased>();
            var result = session.Market.Purchase(Mjolnir);
            Assert.AreEqual(PurchaseOutcome.PURCHASED, result.Outcome);
            Assert.AreEqual(0m, result.CostCoins);
            Assert.AreEqual(new EquipmentId("mjolnir"), session.Loadout.Equipped.Id);
            Assert.AreEqual(OfferStatus.MAXED, session.Market.Describe(Mjolnir).Status);
            CollectionAssert.AreEqual(new object[] { new ItemPurchased(Mjolnir, 1, 0m, 0m) }, events.Recorded);
        }

        [Test]
        public void TheDevPriceComesFromTheDefinition()
        {
            var session = DevSessionWith(3m, Probe("probe", 5));
            session.Market.DevMarketEnabled = true;
            session.Economy.DevAddCoins(2m);
            var result = session.Market.Purchase(IdOf("probe"));
            Assert.AreEqual(PurchaseOutcome.INSUFFICIENT_FUNDS, result.Outcome);
            Assert.AreEqual(1m, result.ShortfallCoins);
            Assert.AreEqual(OfferStatus.TOO_EXPENSIVE, session.Market.Describe(IdOf("probe")).Status);
        }

        [Test]
        public void TurningItOffAgainHidesMjolnirAndKeepsLevels()
        {
            var session = DevSessionWith(1m, Probe("probe", 5));
            session.Market.DevMarketEnabled = true;
            session.Market.DevGrantFree(Mjolnir);
            session.Market.DevMarketEnabled = false;
            Assert.AreEqual(1, session.State.OfferLevels[Mjolnir]);
            Assert.IsTrue(session.Loadout.Owns(new EquipmentId("mjolnir")));
            CollectionAssert.AreEqual(new[] { "probe" }, session.Market.DescribeAll().Select(d => d.Id.Value));
            Assert.AreEqual(5m, session.Market.Describe(IdOf("probe")).NextCostCoins);
        }

        [Test]
        public void ThePlaygroundOffersCostTheDevPriceWhileOn()
        {
            var session = TestDefinitions.Session(TestDefinitions.DevGame() with { DevMarketPriceCoins = 2m });
            session.Market.DevMarketEnabled = true;
            foreach (var offer in session.Market.DescribeAll())
            {
                Assert.AreEqual(offer.Id == Mjolnir ? 0m : 2m, offer.NextCostCoins, offer.Id.Value);
            }

            CollectionAssert.IsEmpty(ConfigValidator.Validate(session.Definition));
        }
    }
}
