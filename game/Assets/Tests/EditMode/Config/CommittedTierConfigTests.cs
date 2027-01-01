using System.Linq;
using Golden.Core.Ids;
using Golden.Core.Market;
using Golden.Core.Market.Offers;
using Golden.Core.Testing;
using NUnit.Framework;
using UnityEditor;

namespace Golden.Config.Tests
{
    /// <summary>docs/specs/16-equipment-tiers.md section 8, EquipmentTierConfigTests: the committed catalog and the house market.</summary>
    public sealed class CommittedTierConfigTests
    {
        private static Golden.Core.Definitions.GameDefinition Level(string path) => DefinitionBuilder.Build(AssetDatabase.LoadAssetAtPath<LevelConfig>(path));

        [Test]
        public void BothLevelsHoldTheNineUtensilsWithTheirValues()
        {
            foreach (var path in new[] { "Assets/Config/Playground/PlaygroundLevel.asset", "Assets/Config/House/HouseLevel.asset" })
            {
                var definition = Level(path);
                foreach (var tool in TestDefinitions.Utensils())
                {
                    Assert.AreEqual(tool, definition.Equipment[tool.Id], $"{path} {tool.Id}");
                }

                Assert.AreEqual(10, definition.Equipment[new EquipmentId("mjolnir")].Tier, path);
            }
        }

        [Test]
        public void TheBagsAreTheFiveOfRule341InBothLevels()
        {
            var bags = new[]
            {
                ("small-bag", "Phanny Pack", 1, 100.0), ("laundry-sack", "Backpack", 2, 500.0), ("portable-bin", "Portable Bin", 3, 2500.0),
                ("wheelie-bin", "Wheelie Bin", 4, 12500.0), ("pocket-dimension", "Pocket Dimension", 5, 62500.0),
            };
            foreach (var path in new[] { "Assets/Config/Playground/PlaygroundLevel.asset", "Assets/Config/House/HouseLevel.asset" })
            {
                var definition = Level(path);
                Assert.AreEqual(bags.Length, definition.Containers.Count, path);
                foreach (var (id, name, tier, capacity) in bags)
                {
                    var bag = definition.Containers[new ContainerId(id)];
                    Assert.AreEqual(name, bag.DisplayName, path);
                    Assert.AreEqual(tier, bag.Tier, path);
                    Assert.AreEqual(capacity, bag.CapacityHair, path);
                }
            }
        }

        [Test]
        public void TheHouseMarketHasTheRule343OffersAtOneCoinPerLevel()
        {
            var market = Level("Assets/Config/House/HouseLevel.asset").Market;
            var expected = new (string Id, decimal[] Costs, string? Requires)[]
            {
                ("lint-roller", new[] { 15m }, null),
                ("broom", new[] { 60m }, "lint-roller"),
                ("hand-vacuum", new[] { 250m }, "broom"),
                ("shop-vacuum", new[] { 900m }, "hand-vacuum"),
                ("experiment-g1", new[] { 3000m }, "shop-vacuum"),
                ("furiminator", new[] { 9000m }, "experiment-g1"),
                ("particle-obliterator", new[] { 30000m }, "furiminator"),
                ("pocket-black-holes", new[] { 150000m }, "particle-obliterator"),
                ("laundry-sack", new[] { 40m }, null),
                ("portable-bin", new[] { 300m }, "laundry-sack"),
                ("wheelie-bin", new[] { 1200m }, "portable-bin"),
                ("pocket-dimension", new[] { 5000m }, "wheelie-bin"),
                ("movement-speed", new[] { 20m, 50m, 120m, 300m, 700m }, null),
                ("collection-volume", new[] { 20m, 50m, 120m, 300m, 700m }, null),
                ("collection-range", new[] { 20m, 50m, 120m, 300m, 700m }, null),
            };
            Assert.AreEqual(expected.Length + 1, market.Count);
            Assert.IsTrue(market[new CatalogItemId("mjolnir")].Common.DevOnly);
            foreach (var (id, costs, requires) in expected)
            {
                var offer = market[new CatalogItemId(id)];
                // While EquipmentTierAssets.TestPrices is on, every level costs 1 coin (docs/production-prices.md).
                CollectionAssert.AreEqual(costs.Select(_ => 1m).ToArray(), offer.Common.CostsCoins, id);
                CollectionAssert.AreEqual(requires == null ? new CatalogItemId[0] : new[] { new CatalogItemId(requires) }, offer.Common.Prerequisites.Select(p => p.OfferId).ToArray(), id);
                if (offer is EquipmentOffer utensil)
                {
                    Assert.IsTrue(utensil.Retires, id);
                }
            }
        }

        [Test]
        public void EveryPlaygroundUtensilOfferRetiresAndCostsOneCoin()
        {
            var market = Level("Assets/Config/Playground/PlaygroundLevel.asset").Market;
            foreach (var tool in TestDefinitions.Utensils().Skip(1))
            {
                var offer = (EquipmentOffer)market[new CatalogItemId(tool.Id.Value)];
                Assert.IsTrue(offer.Retires, tool.Id.Value);
                CollectionAssert.AreEqual(new[] { 1m }, offer.Common.CostsCoins);
            }

            Assert.IsFalse(((EquipmentOffer)market[new CatalogItemId("mjolnir")]).Retires);
        }
    }
}
