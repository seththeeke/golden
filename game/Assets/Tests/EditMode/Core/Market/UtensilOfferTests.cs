using System.Collections.Generic;
using System.Linq;
using Golden.Core.Definitions;
using Golden.Core.Ids;
using Golden.Core.Market;
using Golden.Core.Market.Offers;
using Golden.Core.Session;
using Golden.Core.Testing;
using NUnit.Framework;
using static Golden.Core.Tests.Market.MarketFixture;

namespace Golden.Core.Tests.Market
{
    /// <summary>docs/specs/16-equipment-tiers.md rules 3.1.4 to 3.1.6: retiring utensil offers climb a one-way line.</summary>
    public sealed class UtensilOfferTests
    {
        private readonly EquipmentId _tweezers = new EquipmentId("tweezers");
        private readonly EquipmentId _lintRoller = new EquipmentId("lint-roller");
        private readonly EquipmentId _broom = new EquipmentId("broom");
        private readonly EquipmentId _mjolnir = new EquipmentId("mjolnir");
        private GameSession _session = null!;

        [SetUp]
        public void Create()
        {
            _session = TestDefinitions.Session(TestDefinitions.TierGame());
            _session.Economy.DevAddCoins(100);
        }

        [Test]
        public void TheTierGameIsValid()
        {
            CollectionAssert.IsEmpty(ConfigValidator.Validate(TestDefinitions.TierGame()));
        }

        [Test]
        public void UtensilOffersRetireAndMjolnirDoesNot()
        {
            Assert.IsTrue(TestDefinitions.Utensil(TestDefinitions.Broom(), TestDefinitions.LintRoller()).Retires);
            Assert.IsFalse(TestDefinitions.BuyMjolnir().Retires);
            Assert.IsFalse(TestDefinitions.BuyLintRoller().Retires);
        }

        [Test]
        public void ARetiringOfferUpgrades()
        {
            _session.Loadout.Grant(_mjolnir);
            Assert.AreEqual(PurchaseOutcome.PURCHASED, _session.Market.Purchase(IdOf("lint-roller")).Outcome);
            CollectionAssert.AreEquivalent(new[] { _lintRoller, _mjolnir }, _session.State.Loadout.Owned);
            Assert.AreEqual(_lintRoller, _session.Loadout.Equipped.Id);
            Assert.AreEqual(99m, _session.Economy.BalanceCoins);
        }

        [Test]
        public void ANonRetiringOfferKeepsTheOldTools()
        {
            _session.Market.DevMarketEnabled = true;
            Assert.AreEqual(PurchaseOutcome.PURCHASED, _session.Market.Purchase(IdOf("mjolnir")).Outcome);
            CollectionAssert.AreEquivalent(new[] { _tweezers, _mjolnir }, _session.State.Loadout.Owned);
            Assert.AreEqual(_mjolnir, _session.Loadout.Equipped.Id);
        }

        [Test]
        public void ALowerUtensilHasABetterToolOnceAHigherOneIsOwned()
        {
            _session.Loadout.Grant(new EquipmentId("furiminator"));
            var description = _session.Market.Describe(IdOf("broom"));
            Assert.AreEqual(OfferStatus.UNAVAILABLE, description.Status);
            Assert.AreEqual(OfferRefusal.HAS_BETTER_TOOL, description.Refusal);
            var result = _session.Market.Purchase(IdOf("broom"));
            Assert.AreEqual(PurchaseOutcome.NOT_APPLICABLE, result.Outcome);
            Assert.AreEqual(OfferRefusal.HAS_BETTER_TOOL, result.Refusal);
            Assert.AreEqual(100m, _session.Economy.BalanceCoins);
            Assert.IsFalse(_session.Loadout.Owns(_broom));
        }

        [Test]
        public void AZoneClearingToolIsNotABetterUtensil()
        {
            _session.Loadout.Grant(_mjolnir);
            Assert.AreEqual(OfferStatus.AVAILABLE, _session.Market.Describe(IdOf("lint-roller")).Status);
            Assert.AreEqual(OfferRefusal.NONE, _session.Market.Describe(IdOf("lint-roller")).Refusal);
        }

        [Test]
        public void ARetiringOfferForAnOwnedToolIsAlreadyOwned()
        {
            _session.Loadout.Grant(_lintRoller);
            var description = _session.Market.Describe(IdOf("lint-roller"));
            Assert.AreEqual(OfferStatus.UNAVAILABLE, description.Status);
            Assert.AreEqual(OfferRefusal.ALREADY_OWNED, description.Refusal);
            Assert.AreEqual(OfferRefusal.ALREADY_OWNED, _session.Market.Purchase(IdOf("lint-roller")).Refusal);
        }

        [Test]
        public void TheChainLocksEachOfferBehindTheOneBefore()
        {
            Assert.AreEqual(OfferStatus.AVAILABLE, _session.Market.Describe(IdOf("lint-roller")).Status);
            var broom = _session.Market.Describe(IdOf("broom"));
            Assert.AreEqual(OfferStatus.LOCKED, broom.Status);
            Assert.AreEqual(IdOf("lint-roller"), broom.LockedBy);
            var result = _session.Market.Purchase(IdOf("broom"));
            Assert.AreEqual(PurchaseOutcome.PREREQUISITE_MISSING, result.Outcome);
            Assert.AreEqual(IdOf("lint-roller"), result.MissingPrerequisite);
            Assert.AreEqual(IdOf("broom"), _session.Market.Describe(IdOf("hand-vacuum")).LockedBy);
            _session.Market.Purchase(IdOf("lint-roller"));
            Assert.AreEqual(OfferStatus.AVAILABLE, _session.Market.Describe(IdOf("broom")).Status);
        }

        [Test]
        public void ABoughtOfferReadsMaxedAndCannotBeBoughtBack()
        {
            _session.Market.Purchase(IdOf("lint-roller"));
            _session.Market.Purchase(IdOf("broom"));
            Assert.AreEqual(OfferStatus.MAXED, _session.Market.Describe(IdOf("lint-roller")).Status);
            Assert.AreEqual(OfferStatus.MAXED, _session.Market.Describe(IdOf("broom")).Status);
            Assert.AreEqual(PurchaseOutcome.MAX_LEVEL, _session.Market.Purchase(IdOf("lint-roller")).Outcome);
            Assert.IsFalse(_session.Loadout.Owns(_lintRoller));
        }

        [Test]
        public void BuyingEveryUtensilInOrderEndsWithOnlyThePocketBlackHoles()
        {
            var tools = TestDefinitions.Utensils();
            for (var i = 1; i < tools.Length; i++)
            {
                Assert.AreEqual(PurchaseOutcome.PURCHASED, _session.Market.Purchase(IdOf(tools[i].Id.Value)).Outcome, tools[i].DisplayName);
                CollectionAssert.AreEqual(new[] { tools[i].Id }, _session.Loadout.OwnedInTierOrder.Select(tool => tool.Id));
            }

            Assert.AreEqual(92m, _session.Economy.BalanceCoins);
        }

        [Test]
        public void ARetiringOfferMayNotNameAZoneClearingTool()
        {
            var problems = new List<ConfigProblem>();
            new EquipmentOffer(CommonOf("hammer", 0, Costs(1)), _mjolnir, retires: true).Validate(TestDefinitions.TierGame(), "Market[hammer]", problems);
            new EquipmentOffer(CommonOf("free", 0, Costs(1)), _mjolnir).Validate(TestDefinitions.TierGame(), "Market[free]", problems);
            CollectionAssert.AreEqual(new[] { "Market[hammer]: a retiring offer may not grant zone-clearing mjolnir" }, problems.Select(p => p.Path + ": " + p.Message));
        }

        [Test]
        public void TheValidatorReportsARetiringOfferForAZoneClearingTool()
        {
            var game = TestDefinitions.TierGame();
            var offers = new List<IMarketOffer>(game.Market.Items) { new EquipmentOffer(CommonOf("hammer", 0, Costs(1)), _mjolnir, retires: true) };
            var problems = ConfigValidator.Validate(game with { Market = TestDefinitions.Market(offers.ToArray()) }).Select(p => p.Path + ": " + p.Message);
            CollectionAssert.AreEqual(new[] { "Market[hammer]: a retiring offer may not grant zone-clearing mjolnir" }, problems);
        }

        [Test]
        public void ARetiringOfferForAnUnknownToolReportsOnlyTheUnknownTool()
        {
            var problems = new List<ConfigProblem>();
            new EquipmentOffer(CommonOf("rake", 0, Costs(1)), new EquipmentId("rake"), retires: true).Validate(TestDefinitions.TierGame(), "Market[rake]", problems);
            CollectionAssert.AreEqual(new[] { "Market[rake]: unknown equipment rake" }, problems.Select(p => p.Path + ": " + p.Message));
        }
    }
}
