using System.Collections.Generic;
using System.Linq;
using Golden.Core.Definitions;
using Golden.Core.Equipment;
using Golden.Core.Ids;
using Golden.Core.Market.Offers;
using Golden.Core.Testing;
using NUnit.Framework;
using UnityEngine;

namespace Golden.Config.Tests
{
    /// <summary>The configuration fields of docs/specs/16-equipment-tiers.md section 4.2.</summary>
    public sealed class EquipmentTierConfigTests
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

        private EquipmentConfig AddTool(EquipmentDefinition values)
        {
            var tool = ConfigFixture.Create<EquipmentConfig>(_created, values.DisplayName);
            tool.Configure(values);
            _balance.ConfigureEquipment(_balance.Equipment.Append(tool).ToArray());
            return tool;
        }

        private EquipmentOfferConfig AddOffer(EquipmentConfig tool, string id, bool retires)
        {
            var offer = ConfigFixture.Create<EquipmentOfferConfig>(_created, "Buy " + id);
            offer.ConfigureCommon(id, id, "Text.", "Utensils", 9, new[] { 1 });
            offer.Configure(tool, retires);
            _balance.ConfigureMarket(_balance.Market.Append(offer).ToArray());
            return offer;
        }

        [Test]
        public void EveryUtensilAndMjolnirConvertExactly()
        {
            foreach (var values in TestDefinitions.Utensils().Append(TestDefinitions.Mjolnir()))
            {
                var tool = ConfigFixture.Create<EquipmentConfig>(_created, values.DisplayName);
                tool.Configure(values);
                Assert.AreEqual(values, tool.ToDefinition(), values.DisplayName);
            }
        }

        [Test]
        public void TheThrownAndBankingFieldsConvert()
        {
            var tool = ConfigFixture.Create<EquipmentConfig>(_created, "PocketBlackHoles");
            tool.Configure(TestDefinitions.PocketBlackHoles());
            var definition = tool.ToDefinition();
            Assert.AreEqual(Activation.THROW, definition.Activation);
            Assert.IsTrue(definition.BanksHair);
            Assert.AreEqual(5, definition.MaxActive);
            Assert.AreEqual(10, definition.LifetimeSeconds);
            tool.Configure(TestDefinitions.Tweezers());
            definition = tool.ToDefinition();
            Assert.IsFalse(definition.BanksHair);
            Assert.AreEqual(0, definition.MaxActive);
            Assert.AreEqual(0, definition.LifetimeSeconds);
        }

        [Test]
        public void TheRetiresFlagConvertsAndValidates()
        {
            AddOffer(AddTool(TestDefinitions.Broom()), "broom", true);
            var definition = DefinitionBuilder.Build(_level);
            CollectionAssert.IsEmpty(ConfigValidator.Validate(definition));
            var broom = (EquipmentOffer)definition.Market[new CatalogItemId("broom")];
            Assert.IsTrue(broom.Retires);
            Assert.AreEqual(new EquipmentId("broom"), broom.Equipment);
            Assert.IsFalse(((EquipmentOffer)definition.Market[new CatalogItemId("lint-roller")]).Retires);
        }

        [Test]
        public void ARetiringOfferForAZoneClearingToolFailsValidation()
        {
            AddOffer(AddTool(TestDefinitions.Mjolnir()), "hammer", true);
            var problems = ConfigValidator.Validate(DefinitionBuilder.Build(_level)).Select(p => p.Path + ": " + p.Message);
            CollectionAssert.AreEqual(new[] { "Market[hammer]: a retiring offer may not grant zone-clearing mjolnir" }, problems);
        }
    }
}
