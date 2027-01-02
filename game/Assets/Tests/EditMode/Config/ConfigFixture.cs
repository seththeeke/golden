using System.Collections.Generic;
using Golden.Core.Market.Offers;
using Golden.Core.Stats;
using Golden.Core.Testing;
using UnityEngine;

namespace Golden.Config.Tests
{
    /// <summary>Fills a balance profile and level with valid values for every system except the player.</summary>
    public static class ConfigFixture
    {
        public static T Create<T>(List<Object> created, string name) where T : ScriptableObject
        {
            var asset = ScriptableObject.CreateInstance<T>();
            asset.name = name;
            created.Add(asset);
            return asset;
        }

        public static void Complete(BalanceProfile balance, LevelConfig level, List<Object> created)
        {
            var hair = Create<HairWorldConfig>(created, "PlaygroundHairWorld");
            hair.Configure(0.1f, 0.01f);
            balance.ConfigureHair(hair);
            level.ConfigureRooms(new[] { new RoomEntry("playground", "Playground") });
            var tweezers = Create<EquipmentConfig>(created, "Tweezers");
            tweezers.Configure(TestDefinitions.Tweezers());
            var roller = Create<EquipmentConfig>(created, "LintRoller");
            roller.Configure(TestDefinitions.LintRoller());
            balance.ConfigureEquipment(new[] { tweezers, roller });
            level.ConfigureStartingEquipment(tweezers);
            var bag = Create<ContainerConfig>(created, "SmallBag");
            bag.Configure("small-bag", "Phanny Pack", 1, 100);
            var sack = Create<ContainerConfig>(created, "LaundrySack");
            sack.Configure("laundry-sack", "Backpack", 2, 500);
            balance.ConfigureContainers(new[] { bag, sack }, new[] { 0.75f, 0.90f, 1.00f });
            level.ConfigureStartingContainer(bag);
            var economy = Create<EconomyConfig>(created, "PlaygroundEconomy");
            economy.Configure(10, "coins");
            balance.ConfigureEconomy(economy);
            var persistence = Create<PersistenceConfig>(created, "PlaygroundPersistence");
            persistence.Configure(60);
            balance.ConfigurePersistence(persistence);
            var finds = Create<FindsConfig>(created, "PlaygroundFinds");
            balance.ConfigureFinds(finds);
            balance.ConfigureMarket(PlaygroundOffers(roller, sack, created));
        }

        /// <summary>The five playground offers of docs/specs/08-pantry-and-upgrades.md section 5.</summary>
        public static MarketOfferConfig[] PlaygroundOffers(EquipmentConfig roller, ContainerConfig sack, List<Object> created)
        {
            var buyRoller = Create<EquipmentOfferConfig>(created, "BuyLintRoller");
            buyRoller.ConfigureCommon("lint-roller", "Lint Roller", "Rolls up hair from every pile under it.", "Utensils", 1, new[] { 1 });
            buyRoller.Configure(roller);
            var buySack = Create<ContainerOfferConfig>(created, "BuyLaundrySack");
            buySack.ConfigureCommon("laundry-sack", "Backpack", "A bigger bag: holds 500 hair.", "Bags", 2, new[] { 1 });
            buySack.Configure(sack);
            var slippers = Create<StatUpgradeOfferConfig>(created, "ComfySlippers");
            slippers.ConfigureCommon("comfy-slippers", "Comfy Slippers", "Walk faster.", "Upgrades", 3, new[] { 1, 1, 1 });
            slippers.Configure("Move speed", null, new StatModifierEntry(StatId.MOVE_SPEED, ModifierKind.PERCENT, 0.10f));
            var reach = Create<StatUpgradeOfferConfig>(created, "LongReach");
            reach.ConfigureCommon("long-reach", "Long Reach", "Collect from farther away.", "Upgrades", 4, new[] { 1, 1, 1 });
            reach.Configure("Reach", null, new StatModifierEntry(StatId.COLLECTION_RANGE, ModifierKind.PERCENT, 0.20f));
            var sweep = Create<StatUpgradeOfferConfig>(created, "WideSweep");
            sweep.ConfigureCommon("wide-sweep", "Wide Sweep", "Area tools such as the lint roller cover more ground.", "Upgrades", 5, new[] { 1, 1, 1 });
            sweep.Configure("Area", null, new StatModifierEntry(StatId.COLLECTION_RADIUS, ModifierKind.PERCENT, 0.25f));
            return new MarketOfferConfig[] { buyRoller, buySack, slippers, reach, sweep };
        }

        public static void DestroyAll(List<Object> created)
        {
            foreach (var asset in created)
            {
                Object.DestroyImmediate(asset);
            }

            created.Clear();
        }
    }
}
