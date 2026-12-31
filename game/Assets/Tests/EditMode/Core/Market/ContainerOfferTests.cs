using System.Collections.Generic;
using System.Linq;
using Golden.Core.Containers;
using Golden.Core.Definitions;
using Golden.Core.Ids;
using Golden.Core.Market;
using Golden.Core.Market.Offers;
using Golden.Core.Testing;
using NUnit.Framework;
using static Golden.Core.Tests.Market.MarketFixture;

namespace Golden.Core.Tests.Market
{
    public sealed class ContainerOfferTests
    {
        [Test]
        public void TheLaundrySackKeepsContentsAndHoldsFiveHundred()
        {
            var session = TestDefinitions.Session();
            session.Economy.DevAddCoins(1);
            session.Container.Add(60);
            Assert.AreEqual(PurchaseOutcome.PURCHASED, session.Market.Purchase(IdOf("laundry-sack")).Outcome);
            Assert.AreEqual(new ContainerId("laundry-sack"), session.Container.Current.Id);
            Assert.AreEqual(60, session.Container.ContentsHair);
            Assert.AreEqual(500, session.Container.CapacityHair);
            Assert.AreEqual(OfferStatus.MAXED, session.Market.Describe(IdOf("laundry-sack")).Status);
        }

        [Test]
        public void TheEffectIsCapacityFromOneHundredToFiveHundred()
        {
            var effect = TestDefinitions.Session().Market.Describe(IdOf("laundry-sack")).Effect;
            Assert.AreEqual(new OfferEffect(EffectUnit.COUNT, "Capacity", 100, 500), effect);
        }

        [Test]
        public void CarryingTheSackAlreadyIsAlreadyOwned()
        {
            var session = TestDefinitions.Session();
            session.Container.Replace(new ContainerId("laundry-sack"));
            var description = session.Market.Describe(IdOf("laundry-sack"));
            Assert.AreEqual(OfferStatus.UNAVAILABLE, description.Status);
            Assert.AreEqual(OfferRefusal.ALREADY_OWNED, description.Refusal);
        }

        [Test]
        public void CarryingABiggerContainerIsNotAnUpgrade()
        {
            var game = TestDefinitions.Game();
            var trunk = new ContainerDefinition(new ContainerId("trunk"), "Trunk", 3, 1000);
            var session = TestDefinitions.Session(game with { Containers = TestDefinitions.Containers(TestDefinitions.SmallBag(), TestDefinitions.LaundrySack(), trunk) });
            session.Economy.DevAddCoins(1);
            session.Container.Replace(trunk.Id);
            var result = session.Market.Purchase(IdOf("laundry-sack"));
            Assert.AreEqual(PurchaseOutcome.NOT_APPLICABLE, result.Outcome);
            Assert.AreEqual(OfferRefusal.NOT_AN_UPGRADE, result.Refusal);
            Assert.AreEqual(trunk.Id, session.Container.Current.Id);
        }

        [Test]
        public void ValidateNeedsOneCostAndAKnownContainer()
        {
            var offer = new ContainerOffer(CommonOf("crate", 0, Costs(1, 1)), new ContainerId("crate"));
            Assert.AreEqual(new ContainerId("crate"), offer.Container);
            var problems = new List<ConfigProblem>();
            offer.Validate(TestDefinitions.Game(), "Market[crate]", problems);
            TestDefinitions.BuyLaundrySack().Validate(TestDefinitions.Game(), "Market[laundry-sack]", problems);
            CollectionAssert.AreEqual(
                new[] { "Market[crate]: must have exactly one cost", "Market[crate]: unknown container crate" },
                problems.Select(p => p.Path + ": " + p.Message));
        }
    }
}
