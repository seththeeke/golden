using System.Collections.Generic;
using Golden.Core.Economy;
using Golden.Core.Market;
using Golden.Core.Testing;
using Golden.Core.Tests.Support;
using NUnit.Framework;
using static Golden.Core.Tests.Market.MarketFixture;

namespace Golden.Core.Tests.Market
{
    public sealed class MarketTests
    {
        [Test]
        public void PurchaseSpendsRaisesTheLevelAppliesAndPublishes()
        {
            var probe = Probe("probe", 1, 2);
            var session = SessionWith(probe);
            session.Economy.DevAddCoins(5);
            var events = new EventRecorder(session.Events).Track<BalanceChanged>().Track<ItemPurchased>().Track<PurchaseRejected>();

            var first = session.Market.Purchase(IdOf("probe"));
            Assert.AreEqual(PurchaseOutcome.PURCHASED, first.Outcome);
            Assert.AreEqual(1m, first.CostCoins);
            Assert.AreEqual(OfferRefusal.NONE, first.Refusal);
            Assert.IsNull(first.MissingPrerequisite);
            Assert.AreEqual(0m, first.ShortfallCoins);
            Assert.AreEqual(1, session.Market.Level(IdOf("probe")));
            Assert.AreEqual(1, session.State.OfferLevels[IdOf("probe")]);
            Assert.AreEqual(4m, session.Economy.BalanceCoins);
            CollectionAssert.AreEqual(new[] { 1 }, probe.Applied);
            CollectionAssert.AreEqual(new object[] { new BalanceChanged(4m), new ItemPurchased(IdOf("probe"), 1, 1m, 4m) }, events.Recorded);

            events.Clear();
            var second = session.Market.Purchase(IdOf("probe"));
            Assert.AreEqual(2m, second.CostCoins);
            Assert.AreEqual(2, session.Market.Level(IdOf("probe")));
            CollectionAssert.AreEqual(new[] { 1, 2 }, probe.Applied);
            CollectionAssert.AreEqual(new object[] { new BalanceChanged(2m), new ItemPurchased(IdOf("probe"), 2, 2m, 2m) }, events.Recorded);
        }

        [Test]
        public void FailuresComeInRuleOrder()
        {
            var other = Probe("other", 1);
            var probe = new ProbeOffer(CommonOf("probe", 0, Costs(5), Needs("other")));
            probe.Refusal = OfferRefusal.ALREADY_OWNED;
            var session = SessionWith(other, probe);
            var market = session.Market;

            session.Market.DevGrantFree(IdOf("probe"));
            Assert.AreEqual(PurchaseOutcome.MAX_LEVEL, market.Purchase(IdOf("probe")).Outcome);
            Assert.AreEqual(0m, market.Purchase(IdOf("probe")).CostCoins);

            var refusing = new ProbeOffer(CommonOf("probe", 0, Costs(5), Needs("other")));
            refusing.Refusal = OfferRefusal.NOT_AN_UPGRADE;
            session = SessionWith(Probe("other", 1), refusing);
            var refused = session.Market.Purchase(IdOf("probe"));
            Assert.AreEqual(PurchaseOutcome.NOT_APPLICABLE, refused.Outcome);
            Assert.AreEqual(OfferRefusal.NOT_AN_UPGRADE, refused.Refusal);
            Assert.AreEqual(5m, refused.CostCoins);

            refusing.Refusal = OfferRefusal.NONE;
            var locked = session.Market.Purchase(IdOf("probe"));
            Assert.AreEqual(PurchaseOutcome.PREREQUISITE_MISSING, locked.Outcome);
            Assert.AreEqual(IdOf("other"), locked.MissingPrerequisite);

            session.Market.DevGrantFree(IdOf("other"));
            var poor = session.Market.Purchase(IdOf("probe"));
            Assert.AreEqual(PurchaseOutcome.INSUFFICIENT_FUNDS, poor.Outcome);
            Assert.AreEqual(5m, poor.ShortfallCoins);
        }

        [Test]
        public void PrerequisiteMissingNamesTheFirstMissingInListOrder()
        {
            var probe = new ProbeOffer(CommonOf("probe", 0, Costs(1), Needs("x"), Needs("y", 2), Needs("z")));
            var session = SessionWith(Probe("x", 1), Probe("y", 1, 1), Probe("z", 1), probe);
            session.Market.DevGrantFree(IdOf("x"));
            session.Market.DevGrantFree(IdOf("y"));
            var result = session.Market.Purchase(IdOf("probe"));
            Assert.AreEqual(PurchaseOutcome.PREREQUISITE_MISSING, result.Outcome);
            Assert.AreEqual(IdOf("y"), result.MissingPrerequisite);
        }

        [Test]
        public void InsufficientFundsCarriesTheShortfall()
        {
            var session = SessionWith(Probe("probe", 3));
            session.Economy.DevAddCoins(1.25m);
            var result = session.Market.Purchase(IdOf("probe"));
            Assert.AreEqual(PurchaseOutcome.INSUFFICIENT_FUNDS, result.Outcome);
            Assert.AreEqual(3m, result.CostCoins);
            Assert.AreEqual(1.75m, result.ShortfallCoins);
        }

        [Test]
        public void FailuresChangeNothingAndPublishPurchaseRejected()
        {
            var probe = Probe("probe", 3);
            var session = SessionWith(probe);
            session.Economy.DevAddCoins(1);
            var events = new EventRecorder(session.Events).Track<BalanceChanged>().Track<ItemPurchased>().Track<PurchaseRejected>();

            session.Market.Purchase(IdOf("probe"));
            probe.Refusal = OfferRefusal.ALREADY_OWNED;
            session.Market.Purchase(IdOf("probe"));

            Assert.AreEqual(0, session.Market.Level(IdOf("probe")));
            Assert.AreEqual(1m, session.Economy.BalanceCoins);
            CollectionAssert.IsEmpty(probe.Applied);
            CollectionAssert.AreEqual(
                new object[]
                {
                    new PurchaseRejected(IdOf("probe"), PurchaseOutcome.INSUFFICIENT_FUNDS),
                    new PurchaseRejected(IdOf("probe"), PurchaseOutcome.NOT_APPLICABLE),
                },
                events.Recorded);
        }

        [Test]
        public void UnknownIdThrows()
        {
            var market = SessionWith(Probe("probe", 1)).Market;
            var unknown = IdOf("unknown");
            Assert.Throws<KeyNotFoundException>(() => market.Purchase(unknown));
            Assert.Throws<KeyNotFoundException>(() => market.Describe(unknown));
            Assert.Throws<KeyNotFoundException>(() => market.Level(unknown));
            Assert.Throws<KeyNotFoundException>(() => market.DevGrantFree(unknown));
            Assert.Throws<KeyNotFoundException>(() => market.Context.LevelOf(unknown));
        }

        [Test]
        public void AttachRunsOncePerOfferInDisplayOrder()
        {
            var log = new List<string>();
            var c = new ProbeOffer(CommonOf("c", 2, Costs(1)), log);
            var b = new ProbeOffer(CommonOf("b", 1, Costs(1)), log);
            var a = new ProbeOffer(CommonOf("a", 2, Costs(1)), log);
            var session = SessionWith(c, b, a);
            CollectionAssert.AreEqual(new[] { "b", "a", "c" }, log);
            Assert.AreEqual(1, c.Attached.Count);
            Assert.AreSame(session.Market.Context, c.Attached[0]);
        }

        [Test]
        public void ContextExposesTheSessionSystems()
        {
            var session = TestDefinitions.Session();
            var context = session.Market.Context;
            Assert.AreSame(session.Definition, context.Definition);
            Assert.AreSame(session.Loadout, context.Loadout);
            Assert.AreSame(session.Container, context.Container);
            Assert.AreSame(session.Stats, context.Stats);
        }

        [Test]
        public void ANewGameHasEveryOfferAtLevelZero()
        {
            var session = TestDefinitions.Session();
            Assert.AreEqual(5, session.State.OfferLevels.Count);
            foreach (var offer in session.Definition.Market.Items)
            {
                Assert.AreEqual(0, session.State.OfferLevels[offer.Common.Id]);
                Assert.AreEqual(0, session.Market.Level(offer.Common.Id));
            }
        }
    }
}
