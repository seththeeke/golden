using System.Collections.Generic;
using System.Linq;
using Golden.Core.Definitions;
using Golden.Core.Ids;
using Golden.Core.Market;
using Golden.Core.Market.Offers;
using Golden.Core.Stats;
using Golden.Core.Testing;
using NUnit.Framework;
using UnityEngine;

namespace Golden.Config.Tests
{
    public sealed class MarketConfigTests
    {
        private readonly List<Object> _created = new List<Object>();
        private BalanceProfile _balance = null!;
        private LevelConfig _level = null!;

        [SetUp]
        public void Create()
        {
            var player = ConfigFixture.Create<PlayerConfig>(_created, "PlaygroundPlayer");
            player.Configure(TestDefinitions.Player());
            _balance = ConfigFixture.Create<BalanceProfile>(_created, "PlaygroundBalance");
            _balance.Configure(player);
            _level = ConfigFixture.Create<LevelConfig>(_created, "PlaygroundLevel");
            _level.Configure("playground", "Playground", "playground", _balance);
            ConfigFixture.Complete(_balance, _level, _created);
        }

        [TearDown]
        public void Destroy() => ConfigFixture.DestroyAll(_created);

        private string[] Problems() =>
            Assert.Throws<ConfigException>(() => DefinitionBuilder.Build(_level)).Problems.Select(p => p.Path + ": " + p.Message).ToArray();

        private T Offer<T>(string name, string id) where T : MarketOfferConfig
        {
            var offer = ConfigFixture.Create<T>(_created, name);
            offer.ConfigureCommon(id, name, "Text.", "Tests", 9, new[] { 1 });
            return offer;
        }

        private void Add(params MarketOfferConfig[] extra) => _balance.ConfigureMarket(_balance.Market.Concat(extra).ToArray());

        private static void AssertCommon(OfferCommon expected, OfferCommon actual)
        {
            Assert.AreEqual(expected.Id, actual.Id);
            Assert.AreEqual(expected.DisplayName, actual.DisplayName);
            Assert.AreEqual(expected.Description, actual.Description);
            Assert.AreEqual(expected.Category, actual.Category);
            Assert.AreEqual(expected.DisplayOrder, actual.DisplayOrder);
            CollectionAssert.AreEqual(expected.CostsCoins, actual.CostsCoins);
            CollectionAssert.AreEqual(expected.Prerequisites, actual.Prerequisites);
        }

        [Test]
        public void EachConfigTypeConvertsToItsPlugIn()
        {
            var definition = DefinitionBuilder.Build(_level);
            CollectionAssert.IsEmpty(ConfigValidator.Validate(definition));
            var offers = definition.Market.Items;
            Assert.AreEqual(5, offers.Count);

            var roller = (EquipmentOffer)offers[0];
            AssertCommon(TestDefinitions.BuyLintRoller().Common, roller.Common);
            Assert.AreEqual(new EquipmentId("lint-roller"), roller.Equipment);

            var sack = (ContainerOffer)offers[1];
            AssertCommon(TestDefinitions.BuyLaundrySack().Common, sack.Common);
            Assert.AreEqual(new ContainerId("laundry-sack"), sack.Container);

            var expected = new[] { TestDefinitions.ComfySlippers(), TestDefinitions.LongReach(), TestDefinitions.WideSweep() };
            for (var i = 0; i < expected.Length; i++)
            {
                var upgrade = (StatUpgradeOffer)offers[2 + i];
                AssertCommon(expected[i].Common, upgrade.Common);
                Assert.AreEqual(expected[i].EffectLabel, upgrade.EffectLabel);
                CollectionAssert.AreEqual(expected[i].Modifiers, upgrade.Modifiers);
                Assert.IsNull(upgrade.Scope);
            }
        }

        [Test]
        public void ScopeAndPrerequisitesConvert()
        {
            var tweezers = _balance.Equipment[0];
            var slippers = _balance.Market[2];
            var bigger = Offer<StatUpgradeOfferConfig>("BiggerTweezers", "bigger-tweezers");
            bigger.ConfigureCommon("bigger-tweezers", "Bigger Tweezers", "Each pinch takes more hair.", "Upgrades", 6, new[] { 1 }, new PrerequisiteEntry(slippers, 2));
            bigger.Configure("Hair per pinch", tweezers, new StatModifierEntry(StatId.COLLECTION_RATE, ModifierKind.FLAT, 2));
            Add(bigger);

            var definition = DefinitionBuilder.Build(_level);
            CollectionAssert.IsEmpty(ConfigValidator.Validate(definition));
            var offer = (StatUpgradeOffer)definition.Market[new CatalogItemId("bigger-tweezers")];
            Assert.AreEqual(new EquipmentId("tweezers"), offer.Scope);
            CollectionAssert.AreEqual(new[] { new Prerequisite(new CatalogItemId("comfy-slippers"), 2) }, offer.Common.Prerequisites);
            CollectionAssert.AreEqual(TestDefinitions.BiggerTweezers().Modifiers, offer.Modifiers);
            Assert.AreEqual(2, bigger.Prerequisites[0].MinLevel);
            Assert.AreSame(slippers, bigger.Prerequisites[0].Offer);
            CollectionAssert.AreEqual(new[] { 1 }, bigger.Costs);
        }

        [Test]
        public void AMissingEntryIsReported()
        {
            Add(new MarketOfferConfig[] { null! });
            CollectionAssert.AreEqual(new[] { "PlaygroundBalance.market[5]: is not set" }, Problems());
        }

        [Test]
        public void AMissingGrantIsReported()
        {
            ((EquipmentOfferConfig)_balance.Market[0]).Configure(null);
            ((ContainerOfferConfig)_balance.Market[1]).Configure(null);
            CollectionAssert.AreEqual(
                new[] { "PlaygroundBalance.market[0]: equipment is not set", "PlaygroundBalance.market[1]: container is not set" },
                Problems());
        }

        [Test]
        public void InvalidGrantAndScopeIdsAreReported()
        {
            var badTool = ConfigFixture.Create<EquipmentConfig>(_created, "BadTool");
            badTool.Configure("Bad Tool", "Bad", "", 1, default, default, 1, 0, 1, 0, 1);
            var badBag = ConfigFixture.Create<ContainerConfig>(_created, "BadBag");
            badBag.Configure("Bad Bag", "Bad", 1, 10);
            var tool = Offer<EquipmentOfferConfig>("BuyBad", "buy-bad");
            tool.Configure(badTool);
            var bag = Offer<ContainerOfferConfig>("BuyBadBag", "buy-bad-bag");
            bag.Configure(badBag);
            var scoped = Offer<StatUpgradeOfferConfig>("Scoped", "scoped");
            scoped.Configure("Label", badTool, new StatModifierEntry(StatId.MOVE_SPEED, ModifierKind.FLAT, 1));
            Add(tool, bag, scoped);
            CollectionAssert.AreEqual(
                new[]
                {
                    "PlaygroundBalance.market[5]: equipment invalid id Bad Tool",
                    "PlaygroundBalance.market[6]: container invalid id Bad Bag",
                    "PlaygroundBalance.market[7]: scope invalid id Bad Tool",
                },
                Problems());
        }

        [Test]
        public void AScopeOutsideTheCatalogFailsValidation()
        {
            var rake = ConfigFixture.Create<EquipmentConfig>(_created, "Rake");
            rake.Configure(TestDefinitions.Tweezers() with { Id = new EquipmentId("rake") });
            var scoped = Offer<StatUpgradeOfferConfig>("Scoped", "scoped");
            scoped.Configure("Label", rake, new StatModifierEntry(StatId.MOVE_SPEED, ModifierKind.FLAT, 1));
            Add(scoped);
            var problems = ConfigValidator.Validate(DefinitionBuilder.Build(_level)).Select(p => p.Path + ": " + p.Message);
            CollectionAssert.AreEqual(new[] { "Market[scoped]: unknown scope rake" }, problems);
        }

        [Test]
        public void MissingPrerequisitesAndModifiersAreReported()
        {
            var badOffer = Offer<EquipmentOfferConfig>("BadOffer", "Bad Offer");
            var locked = Offer<StatUpgradeOfferConfig>("Locked", "locked");
            locked.ConfigureCommon("locked", "Locked", "Text.", "Tests", 9, new[] { 1 }, new PrerequisiteEntry(null, 1), null!, new PrerequisiteEntry(badOffer, 1));
            locked.Configure("Label", null, new StatModifierEntry(StatId.MOVE_SPEED, ModifierKind.FLAT, 1));
            var empty = Offer<StatUpgradeOfferConfig>("Empty", "empty");
            empty.Configure("Label", null, new StatModifierEntry[] { null! });
            Add(locked, empty);
            CollectionAssert.AreEqual(
                new[]
                {
                    "PlaygroundBalance.market[5]: prerequisites[0] is not set",
                    "PlaygroundBalance.market[5]: prerequisites[1] is not set",
                    "PlaygroundBalance.market[5]: prerequisites[2] invalid id Bad Offer",
                    "PlaygroundBalance.market[6]: modifiers[0] is not set",
                },
                Problems());
        }

        [Test]
        public void InvalidAndDuplicateOfferIdsAreReported()
        {
            var bad = Offer<EquipmentOfferConfig>("Bad", "Bad Id");
            bad.Configure(_balance.Equipment[1]);
            var again = Offer<EquipmentOfferConfig>("Again", "lint-roller");
            again.Configure(_balance.Equipment[1]);
            Add(bad, again);
            CollectionAssert.AreEqual(
                new[] { "PlaygroundBalance.market[5]: invalid id Bad Id", "PlaygroundBalance.market[6]: duplicate id lint-roller" },
                Problems());
        }

        [Test]
        public void ToOfferReportsAtTheGivenPath()
        {
            var problems = new List<ConfigProblem>();
            var offer = Offer<ContainerOfferConfig>("Unset", "unset");
            Assert.IsNull(offer.ToOffer("Somewhere", problems));
            CollectionAssert.AreEqual(new[] { new ConfigProblem("Somewhere", "container is not set") }, problems);
            Assert.AreEqual("unset", offer.OfferId);
        }

        [Test]
        public void EmptyEntriesHaveTheirDefaults()
        {
            var prerequisite = new PrerequisiteEntry();
            Assert.IsNull(prerequisite.Offer);
            Assert.AreEqual(1, prerequisite.MinLevel);
            var modifier = new StatModifierEntry();
            Assert.AreEqual(StatId.COLLECTION_RATE, modifier.Stat);
            Assert.AreEqual(ModifierKind.PERCENT, modifier.Kind);
            Assert.AreEqual(0f, modifier.ValuePerLevel);
        }
    }
}
