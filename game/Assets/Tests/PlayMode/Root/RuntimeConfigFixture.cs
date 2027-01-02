using Golden.Config;
using Golden.Core.Market.Offers;
using Golden.Core.Stats;
using Golden.Core.Testing;
using UnityEngine;

namespace Golden.Runtime.Tests.Root
{
    /// <summary>Fills a balance profile and level with valid values for every system except the player.</summary>
    public static class RuntimeConfigFixture
    {
        public static void Complete(BalanceProfile balance, LevelConfig level)
        {
            var hair = ScriptableObject.CreateInstance<HairWorldConfig>();
            hair.Configure(0.1f, 0.01f);
            balance.ConfigureHair(hair);
            level.ConfigureRooms(new[] { new RoomEntry("room-a", "Room A") });
            var tweezers = ScriptableObject.CreateInstance<EquipmentConfig>();
            tweezers.Configure(TestDefinitions.Tweezers());
            var roller = ScriptableObject.CreateInstance<EquipmentConfig>();
            roller.Configure(TestDefinitions.LintRoller());
            balance.ConfigureEquipment(new[] { tweezers, roller });
            level.ConfigureStartingEquipment(tweezers);
            var bag = ScriptableObject.CreateInstance<ContainerConfig>();
            bag.Configure("small-bag", "Phanny Pack", 1, 100);
            var sack = ScriptableObject.CreateInstance<ContainerConfig>();
            sack.Configure("laundry-sack", "Backpack", 2, 500);
            balance.ConfigureContainers(new[] { bag, sack }, new[] { 0.75f, 0.90f, 1.00f });
            level.ConfigureStartingContainer(bag);
            var economy = ScriptableObject.CreateInstance<EconomyConfig>();
            economy.Configure(10, "coins");
            balance.ConfigureEconomy(economy);
            var persistence = ScriptableObject.CreateInstance<PersistenceConfig>();
            persistence.Configure(60);
            balance.ConfigurePersistence(persistence);
            balance.ConfigureFinds(ScriptableObject.CreateInstance<FindsConfig>());

            var buyRoller = ScriptableObject.CreateInstance<EquipmentOfferConfig>();
            buyRoller.ConfigureCommon("lint-roller", "Lint Roller", "Rolls up hair from every pile under it.", "Utensils", 1, new[] { 1 });
            buyRoller.Configure(roller);
            var buySack = ScriptableObject.CreateInstance<ContainerOfferConfig>();
            buySack.ConfigureCommon("laundry-sack", "Backpack", "A bigger bag: holds 500 hair.", "Bags", 2, new[] { 1 });
            buySack.Configure(sack);
            var slippers = ScriptableObject.CreateInstance<StatUpgradeOfferConfig>();
            slippers.ConfigureCommon("comfy-slippers", "Comfy Slippers", "Walk faster.", "Upgrades", 3, new[] { 1, 1, 1 });
            slippers.Configure("Move speed", null, new StatModifierEntry(StatId.MOVE_SPEED, ModifierKind.PERCENT, 0.10f));
            var reach = ScriptableObject.CreateInstance<StatUpgradeOfferConfig>();
            reach.ConfigureCommon("long-reach", "Long Reach", "Collect from farther away.", "Upgrades", 4, new[] { 1, 1, 1 });
            reach.Configure("Reach", null, new StatModifierEntry(StatId.COLLECTION_RANGE, ModifierKind.PERCENT, 0.20f));
            var sweep = ScriptableObject.CreateInstance<StatUpgradeOfferConfig>();
            sweep.ConfigureCommon("wide-sweep", "Wide Sweep", "Area tools such as the lint roller cover more ground.", "Upgrades", 5, new[] { 1, 1, 1 });
            sweep.Configure("Area", null, new StatModifierEntry(StatId.COLLECTION_RADIUS, ModifierKind.PERCENT, 0.25f));
            balance.ConfigureMarket(buyRoller, buySack, slippers, reach, sweep);
        }
    }
}
