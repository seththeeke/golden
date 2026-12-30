using System.Linq;
using Golden.Core.Market;
using Golden.Core.Testing;
using NUnit.Framework;
using static Golden.Core.Tests.Market.MarketFixture;

namespace Golden.Core.Tests.Market
{
    public sealed class MarketDescribeTests
    {
        [Test]
        public void DescribeCarriesTheOfferValues()
        {
            var probe = new ProbeOffer(CommonOf("probe", 0, Costs(2, 3)) with { Category = "Bags" });
            probe.Effect = new OfferEffect(EffectUnit.FLAT, "Things", 1, 2);
            var description = SessionWith(probe).Market.Describe(IdOf("probe"));
            Assert.AreEqual(IdOf("probe"), description.Id);
            Assert.AreEqual("Name probe", description.DisplayName);
            Assert.AreEqual("Description probe", description.Description);
            Assert.AreEqual("Bags", description.Category);
            Assert.AreEqual(0, description.Level);
            Assert.AreEqual(2, description.MaxLevel);
            Assert.AreEqual(2m, description.NextCostCoins);
            Assert.AreEqual(new OfferEffect(EffectUnit.FLAT, "Things", 1, 2), description.Effect);
        }

        [Test]
        public void EachOfTheFiveStatuses()
        {
            var probe = Probe("probe", 2);
            var locked = new ProbeOffer(CommonOf("locked", 1, Costs(1), Needs("probe")));
            var session = SessionWith(probe, locked);
            var market = session.Market;

            Assert.AreEqual(OfferStatus.TOO_EXPENSIVE, market.Describe(IdOf("probe")).Status);
            session.Economy.DevAddCoins(2);
            Assert.AreEqual(OfferStatus.AVAILABLE, market.Describe(IdOf("probe")).Status);
            probe.Refusal = OfferRefusal.ALREADY_OWNED;
            var unavailable = market.Describe(IdOf("probe"));
            Assert.AreEqual(OfferStatus.UNAVAILABLE, unavailable.Status);
            Assert.AreEqual(OfferRefusal.ALREADY_OWNED, unavailable.Refusal);

            var lockedDescription = market.Describe(IdOf("locked"));
            Assert.AreEqual(OfferStatus.LOCKED, lockedDescription.Status);
            Assert.AreEqual(IdOf("probe"), lockedDescription.LockedBy);

            market.DevGrantFree(IdOf("probe"));
            var maxed = market.Describe(IdOf("probe"));
            Assert.AreEqual(OfferStatus.MAXED, maxed.Status);
            Assert.AreEqual(OfferRefusal.NONE, maxed.Refusal);
            Assert.IsNull(maxed.LockedBy);
            Assert.AreEqual(OfferStatus.AVAILABLE, market.Describe(IdOf("locked")).Status);
            Assert.IsNull(market.Describe(IdOf("locked")).LockedBy);
        }

        [Test]
        public void NextCostFollowsTheLevelAndIsNullAtMax()
        {
            var session = SessionWith(Probe("probe", 1, 2, 3));
            var market = session.Market;
            var id = IdOf("probe");
            Assert.AreEqual(1m, market.Describe(id).NextCostCoins);
            market.DevGrantFree(id);
            Assert.AreEqual(2m, market.Describe(id).NextCostCoins);
            market.DevGrantFree(id);
            Assert.AreEqual(3m, market.Describe(id).NextCostCoins);
            market.DevGrantFree(id);
            var maxed = market.Describe(id);
            Assert.IsNull(maxed.NextCostCoins);
            Assert.AreEqual(3, maxed.Level);
            Assert.AreEqual(3, maxed.MaxLevel);
        }

        [Test]
        public void DescribeAllOrdersByDisplayOrderThenId()
        {
            var session = SessionWith(
                new ProbeOffer(CommonOf("c", 2, Costs(1))),
                new ProbeOffer(CommonOf("b", 1, Costs(1))),
                new ProbeOffer(CommonOf("a", 2, Costs(1))));
            CollectionAssert.AreEqual(new[] { "b", "a", "c" }, session.Market.DescribeAll().Select(d => d.Id.Value));
        }

        [Test]
        public void CategoriesFollowTheirFirstOffer()
        {
            var session = SessionWith(
                new ProbeOffer(CommonOf("x", 1, Costs(1)) with { Category = "Bags" }),
                new ProbeOffer(CommonOf("y", 0, Costs(1)) with { Category = "Utensils" }),
                new ProbeOffer(CommonOf("z", 2, Costs(1)) with { Category = "Utensils" }),
                new ProbeOffer(CommonOf("w", 3, Costs(1)) with { Category = "Upgrades" }));
            CollectionAssert.AreEqual(new[] { "Utensils", "Bags", "Upgrades" }, session.Market.Categories());
        }

        [Test]
        public void ThePlaygroundOffersListInSectionFiveOrder()
        {
            var market = TestDefinitions.Session().Market;
            CollectionAssert.AreEqual(
                new[] { "lint-roller", "laundry-sack", "comfy-slippers", "long-reach", "wide-sweep" },
                market.DescribeAll().Select(d => d.Id.Value));
            CollectionAssert.AreEqual(new[] { "Utensils", "Bags", "Upgrades" }, market.Categories());
        }
    }
}
