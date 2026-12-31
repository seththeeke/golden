using System.Collections.Generic;
using System.Linq;
using Golden.Core.Definitions;
using Golden.Core.Ids;
using Golden.Core.Market;
using Golden.Core.Market.Offers;
using Golden.Core.Testing;
using NUnit.Framework;
using static Golden.Core.Tests.Market.MarketFixture;

namespace Golden.Core.Tests.Market
{
    public sealed class EquipmentOfferTests
    {
        private readonly EquipmentId _roller = new EquipmentId("lint-roller");

        [Test]
        public void BuyingTheLintRollerOwnsAndEquipsIt()
        {
            var session = TestDefinitions.Session();
            session.Economy.DevAddCoins(1);
            Assert.AreEqual(OfferStatus.AVAILABLE, session.Market.Describe(IdOf("lint-roller")).Status);
            Assert.AreEqual(OfferEffect.None, session.Market.Describe(IdOf("lint-roller")).Effect);
            Assert.AreEqual(PurchaseOutcome.PURCHASED, session.Market.Purchase(IdOf("lint-roller")).Outcome);
            Assert.IsTrue(session.Loadout.Owns(_roller));
            Assert.AreEqual(_roller, session.Loadout.Equipped.Id);
            Assert.AreEqual(OfferStatus.MAXED, session.Market.Describe(IdOf("lint-roller")).Status);
        }

        [Test]
        public void ASecondPurchaseIsMaxLevel()
        {
            var session = TestDefinitions.Session();
            session.Economy.DevAddCoins(2);
            session.Market.Purchase(IdOf("lint-roller"));
            Assert.AreEqual(PurchaseOutcome.MAX_LEVEL, session.Market.Purchase(IdOf("lint-roller")).Outcome);
            Assert.AreEqual(1m, session.Economy.BalanceCoins);
        }

        [Test]
        public void OwningTheToolAnotherWayMakesItUnavailable()
        {
            var session = TestDefinitions.Session();
            session.Economy.DevAddCoins(1);
            session.Loadout.Grant(_roller);
            var description = session.Market.Describe(IdOf("lint-roller"));
            Assert.AreEqual(OfferStatus.UNAVAILABLE, description.Status);
            Assert.AreEqual(OfferRefusal.ALREADY_OWNED, description.Refusal);
            var result = session.Market.Purchase(IdOf("lint-roller"));
            Assert.AreEqual(PurchaseOutcome.NOT_APPLICABLE, result.Outcome);
            Assert.AreEqual(OfferRefusal.ALREADY_OWNED, result.Refusal);
            Assert.AreEqual(1m, session.Economy.BalanceCoins);
        }

        [Test]
        public void ValidateNeedsOneCostAndAKnownTool()
        {
            var offer = new EquipmentOffer(CommonOf("rake", 0, Costs(1, 1)), new EquipmentId("rake"));
            Assert.AreEqual(new EquipmentId("rake"), offer.Equipment);
            var problems = new List<ConfigProblem>();
            offer.Validate(TestDefinitions.Game(), "Market[rake]", problems);
            TestDefinitions.BuyLintRoller().Validate(TestDefinitions.Game(), "Market[lint-roller]", problems);
            CollectionAssert.AreEqual(
                new[] { "Market[rake]: must have exactly one cost", "Market[rake]: unknown equipment rake" },
                problems.Select(p => p.Path + ": " + p.Message));
        }
    }
}
