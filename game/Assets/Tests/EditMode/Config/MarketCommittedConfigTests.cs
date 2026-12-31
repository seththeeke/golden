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
        public void ThePlaygroundBalanceBuildsTheFiveOffersAtOneCoinEach()
        {
            var balance = AssetDatabase.LoadAssetAtPath<BalanceProfile>("Assets/Config/Playground/PlaygroundBalance.asset");
            Assert.IsNotNull(balance);
            var problems = new List<ConfigProblem>();
            var offers = balance.Market.Select((config, i) => config.ToOffer($"PlaygroundBalance.market[{i}]", problems)).ToArray();
            CollectionAssert.IsEmpty(problems);
            CollectionAssert.AreEqual(
                new[] { "lint-roller", "laundry-sack", "comfy-slippers", "long-reach", "wide-sweep" },
                offers.Select(offer => offer!.Common.Id.Value));
            foreach (var offer in offers)
            {
                CollectionAssert.IsNotEmpty(offer!.Common.CostsCoins);
                CollectionAssert.AreEqual(Enumerable.Repeat(1m, offer.Common.CostsCoins.Count), offer.Common.CostsCoins, offer.Common.Id.Value);
            }
        }

        [Test]
        public void ThePlaygroundLevelValidatesWithItsMarket()
        {
            var level = AssetDatabase.LoadAssetAtPath<LevelConfig>("Assets/Config/Playground/PlaygroundLevel.asset");
            var definition = DefinitionBuilder.Build(level);
            Assert.AreEqual(5, definition.Market.Count);
            CollectionAssert.IsEmpty(ConfigValidator.Validate(definition));
        }
    }
}
