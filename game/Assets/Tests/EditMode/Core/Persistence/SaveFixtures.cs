using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using Golden.Core.Containers;
using Golden.Core.Definitions;
using Golden.Core.Economy;
using Golden.Core.Equipment;
using Golden.Core.Hair;
using Golden.Core.Ids;
using Golden.Core.State;
using Golden.Core.Testing;
using NUnit.Framework;

namespace Golden.Core.Tests.Persistence
{
    /// <summary>The played state of the committed v1 fixture and helpers shared by the save tests.</summary>
    public static class SaveFixtures
    {
        public const string CampaignId = "0b7c6d0e-3f0a-4b8e-9d55-0b3f8c2f6a11";

        public static DateTimeOffset CreatedAt => new DateTimeOffset(2026, 12, 30, 18, 0, 0, TimeSpan.Zero);

        public static DateTimeOffset SavedAt => new DateTimeOffset(2026, 12, 30, 18, 12, 30, TimeSpan.Zero);

        /// <summary><see cref="TestDefinitions.DoorGame"/>: zones zone-a, zone-b and pg-pile-06, both doors, the five playground offers.</summary>
        public static GameDefinition Definition() => TestDefinitions.DoorGame();

        /// <summary>The path of a committed fixture, relative to the Unity project folder (the test working directory).</summary>
        public static string FixturePath(string name) => Path.Combine("Assets", "Tests", "EditMode", "Fixtures", "Saves", name);

        /// <summary>The committed fixture's text with "\n" line endings and no final line break.</summary>
        public static string ReadFixture(string name) => File.ReadAllText(FixturePath(name)).Replace("\r\n", "\n").TrimEnd('\n');

        /// <summary>Hair removed, the lint roller bought and equipped, coins 42.35, carry 0.04, contents 18.25, offer levels, a door open and 750 s of play.</summary>
        public static GameState PlayedState()
        {
            var definition = Definition();
            var zones = new Dictionary<ZoneId, ZoneState>
            {
                [new ZoneId("zone-a")] = new ZoneState(0),
                [new ZoneId("zone-b")] = new ZoneState(87.5),
                [new ZoneId("pg-pile-06")] = new ZoneState(150),
            };
            var offers = definition.Market.Items.ToDictionary(offer => offer.Common.Id, offer => 0);
            offers[new CatalogItemId("lint-roller")] = 1;
            offers[new CatalogItemId("long-reach")] = 2;
            var state = new GameState(
                CampaignId, new LevelId("test-level"), CreatedAt, zones,
                new LoadoutState(new[] { new EquipmentId("tweezers"), new EquipmentId("lint-roller") }, new EquipmentId("lint-roller")),
                new ContainerState(new ContainerId("small-bag"), 18.25),
                new WalletState(42.35m, 0.04),
                offers,
                new SortedSet<DoorId> { new DoorId("pg-door-west") })
            {
                ActivePlaytimeSeconds = 750,
            };
            state.Lifetime.HairCollected = 512;
            state.Lifetime.HairDeposited = 494;
            state.Lifetime.CoinsEarned = 49.4m;
            state.Lifetime.CoinsSpent = 15m;
            state.Lifetime.Deposits = 6;
            return state;
        }

        /// <summary>Asserts every field of the two states is equal.</summary>
        public static void AssertEqual(GameState expected, GameState actual)
        {
            Assert.AreEqual(expected.CampaignId, actual.CampaignId);
            Assert.AreEqual(expected.LevelId, actual.LevelId);
            Assert.AreEqual(expected.CreatedAtUtc, actual.CreatedAtUtc);
            Assert.AreEqual(expected.ActivePlaytimeSeconds, actual.ActivePlaytimeSeconds);
            CollectionAssert.AreEquivalent(expected.Zones.Keys, actual.Zones.Keys);
            foreach (var pair in expected.Zones)
            {
                Assert.AreEqual(pair.Value.RemainingHair, actual.Zones[pair.Key].RemainingHair, pair.Key.Value);
            }

            CollectionAssert.AreEquivalent(expected.Loadout.Owned, actual.Loadout.Owned);
            Assert.AreEqual(expected.Loadout.Equipped, actual.Loadout.Equipped);
            Assert.AreEqual(expected.Container.ContainerId, actual.Container.ContainerId);
            Assert.AreEqual(expected.Container.ContentsHair, actual.Container.ContentsHair);
            Assert.AreEqual(expected.Wallet.BalanceCoins, actual.Wallet.BalanceCoins);
            Assert.AreEqual(expected.Wallet.CarryHair, actual.Wallet.CarryHair);
            CollectionAssert.AreEquivalent(expected.OfferLevels, actual.OfferLevels);
            CollectionAssert.AreEqual(expected.OpenDoors, actual.OpenDoors);
            Assert.AreEqual(expected.Lifetime.HairCollected, actual.Lifetime.HairCollected);
            Assert.AreEqual(expected.Lifetime.HairDeposited, actual.Lifetime.HairDeposited);
            Assert.AreEqual(expected.Lifetime.CoinsEarned, actual.Lifetime.CoinsEarned);
            Assert.AreEqual(expected.Lifetime.CoinsSpent, actual.Lifetime.CoinsSpent);
            Assert.AreEqual(expected.Lifetime.Deposits, actual.Lifetime.Deposits);
        }
    }
}
