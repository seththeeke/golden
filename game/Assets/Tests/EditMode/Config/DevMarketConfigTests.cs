using System.Collections.Generic;
using System.Linq;
using Golden.Core.Definitions;
using Golden.Core.Ids;
using Golden.Core.Market.Offers;
using Golden.Core.Testing;
using NUnit.Framework;
using UnityEngine;

namespace Golden.Config.Tests
{
    /// <summary>The Mjolnir equipment asset (docs/specs/05-collection-and-equipment.md section 5) and the development market's configuration (docs/specs/08-pantry-and-upgrades.md section 5).</summary>
    public sealed class DevMarketConfigTests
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

        private EquipmentConfig AddMjolnir()
        {
            var tool = ConfigFixture.Create<EquipmentConfig>(_created, "Mjolnir");
            tool.Configure(TestDefinitions.Mjolnir());
            _balance.ConfigureEquipment(_balance.Equipment.Append(tool).ToArray());
            var offer = ConfigFixture.Create<EquipmentOfferConfig>(_created, "BuyMjolnir");
            offer.ConfigureCommon("mjolnir", "Mjolnir", "Dev only. One strike clears a whole pile.", "Utensils", 0, new[] { 0 });
            offer.ConfigureDevOnly(true);
            offer.Configure(tool);
            _balance.ConfigureMarket(_balance.Market.Append(offer).ToArray());
            return tool;
        }

        [Test]
        public void TheZoneClearingFlagConvertsExactly()
        {
            var tool = ConfigFixture.Create<EquipmentConfig>(_created, "Mjolnir");
            tool.Configure(TestDefinitions.Mjolnir());
            Assert.AreEqual(TestDefinitions.Mjolnir(), tool.ToDefinition());
            Assert.IsTrue(tool.ToDefinition().ClearsZone);
            tool.Configure(TestDefinitions.Tweezers());
            Assert.IsFalse(tool.ToDefinition().ClearsZone);
        }

        [Test]
        public void TheDevOnlyOfferConvertsAndValidates()
        {
            AddMjolnir();
            var definition = DefinitionBuilder.Build(_level);
            CollectionAssert.IsEmpty(ConfigValidator.Validate(definition));
            var offer = (EquipmentOffer)definition.Market[new CatalogItemId("mjolnir")];
            Assert.IsTrue(offer.Common.DevOnly);
            CollectionAssert.AreEqual(new[] { 0m }, offer.Common.CostsCoins);
            Assert.AreEqual(new EquipmentId("mjolnir"), offer.Equipment);
            Assert.IsTrue(_balance.Market.Last().DevOnly);
            Assert.IsFalse(definition.Market[new CatalogItemId("lint-roller")].Common.DevOnly);
        }

        [Test]
        public void TheDevPriceIsOneCoinUnlessConfigured()
        {
            Assert.AreEqual(1, _balance.DevMarketPriceCoins);
            Assert.AreEqual(1m, DefinitionBuilder.Build(_level).DevMarketPriceCoins);
            _balance.ConfigureDevMarketPrice(2);
            Assert.AreEqual(2m, DefinitionBuilder.Build(_level).DevMarketPriceCoins);
        }

        [Test]
        public void AFreeOfferThatIsNotDevOnlyFailsValidation()
        {
            var tool = AddMjolnir();
            var free = ConfigFixture.Create<EquipmentOfferConfig>(_created, "FreeHammer");
            free.ConfigureCommon("free-hammer", "Free Hammer", "Text.", "Utensils", 9, new[] { 0 });
            free.Configure(tool);
            _balance.ConfigureMarket(_balance.Market.Append(free).ToArray());
            var problems = ConfigValidator.Validate(DefinitionBuilder.Build(_level)).Select(p => p.Path + ": " + p.Message);
            CollectionAssert.AreEqual(new[] { "Market[free-hammer]: cost 0 must be a whole number above 0" }, problems);
        }
    }
}
