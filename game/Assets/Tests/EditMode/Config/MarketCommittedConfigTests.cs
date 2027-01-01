using System.Collections.Generic;
using System.Linq;
using Golden.Core.Definitions;
using NUnit.Framework;
using UnityEditor;

namespace Golden.Config.Tests
{
    public sealed class MarketCommittedConfigTests
    {
        [Test]
        public void ThePlaygroundBalanceBuildsItsOffersAtOneCoinEachAndAFreeDevOnlyMjolnir()
        {
            var balance = AssetDatabase.LoadAssetAtPath<BalanceProfile>("Assets/Config/Playground/PlaygroundBalance.asset");
            Assert.IsNotNull(balance);
            var problems = new List<ConfigProblem>();
            var offers = balance.Market.Select((config, i) => config.ToOffer($"PlaygroundBalance.market[{i}]", problems)).ToArray();
            CollectionAssert.IsEmpty(problems);
            CollectionAssert.AreEqual(
                new[]
                {
                    "lint-roller", "laundry-sack", "comfy-slippers", "long-reach", "wide-sweep", "mjolnir",
                    "broom", "hand-vacuum", "shop-vacuum", "experiment-g1", "furiminator", "particle-obliterator", "pocket-black-holes", "portable-bin",
                    "wheelie-bin", "pocket-dimension",
                },
                offers.Select(offer => offer!.Common.Id.Value));
            foreach (var offer in offers.Where(offer => !offer!.Common.DevOnly))
            {
                CollectionAssert.IsNotEmpty(offer!.Common.CostsCoins);
                CollectionAssert.AreEqual(Enumerable.Repeat(1m, offer.Common.CostsCoins.Count), offer.Common.CostsCoins, offer.Common.Id.Value);
            }

            var mjolnir = offers.Single(offer => offer!.Common.Id.Value == "mjolnir")!;
            Assert.IsTrue(mjolnir.Common.DevOnly);
            CollectionAssert.AreEqual(new[] { 0m }, mjolnir.Common.CostsCoins);
            Assert.AreEqual(1, balance.DevMarketPriceCoins);
        }

        [Test]
        public void ThePlaygroundLevelValidatesWithItsMarket()
        {
            var level = AssetDatabase.LoadAssetAtPath<LevelConfig>("Assets/Config/Playground/PlaygroundLevel.asset");
            var definition = DefinitionBuilder.Build(level);
            Assert.AreEqual(16, definition.Market.Count);
            Assert.AreEqual("mjolnir", definition.Equipment.Items.Single(tool => tool.ClearsZone).Id.Value);
            CollectionAssert.IsEmpty(ConfigValidator.Validate(definition));
        }
    }
}
