using System.Collections.Generic;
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
            balance.ConfigureEquipment(new[] { tweezers });
            level.ConfigureStartingEquipment(tweezers);
            var bag = Create<ContainerConfig>(created, "SmallBag");
            bag.Configure("small-bag", "Small Bag", 1, 100);
            balance.ConfigureContainers(new[] { bag }, new[] { 0.75f, 0.90f, 1.00f });
            level.ConfigureStartingContainer(bag);
            var economy = Create<EconomyConfig>(created, "PlaygroundEconomy");
            economy.Configure(10, "coins");
            balance.ConfigureEconomy(economy);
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
