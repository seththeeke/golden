using Golden.Config;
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
            balance.ConfigureEquipment(new[] { tweezers });
            level.ConfigureStartingEquipment(tweezers);
            var bag = ScriptableObject.CreateInstance<ContainerConfig>();
            bag.Configure("small-bag", "Small Bag", 1, 100);
            balance.ConfigureContainers(new[] { bag }, new[] { 0.75f, 0.90f, 1.00f });
            level.ConfigureStartingContainer(bag);
            var economy = ScriptableObject.CreateInstance<EconomyConfig>();
            economy.Configure(10, "coins");
            balance.ConfigureEconomy(economy);
        }
    }
}
