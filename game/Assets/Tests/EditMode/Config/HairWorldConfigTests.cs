using System.Collections.Generic;
using System.Linq;
using Golden.Core.Hair;
using Golden.Core.Ids;
using Golden.Core.Testing;
using NUnit.Framework;
using UnityEngine;

namespace Golden.Config.Tests
{
    public sealed class HairWorldConfigTests
    {
        private readonly List<Object> _created = new List<Object>();

        private T Create<T>(string name) where T : ScriptableObject
        {
            var asset = ScriptableObject.CreateInstance<T>();
            asset.name = name;
            _created.Add(asset);
            return asset;
        }

        [TearDown]
        public void Destroy()
        {
            foreach (var asset in _created)
            {
                Object.DestroyImmediate(asset);
            }
        }

        private LevelConfig Level(HairWorldConfig? hairWorld, params RoomEntry[] rooms)
        {
            var player = Create<PlayerConfig>("PlaygroundPlayer");
            player.Configure(TestDefinitions.Player());
            var balance = Create<BalanceProfile>("PlaygroundBalance");
            balance.Configure(player);
            var level = Create<LevelConfig>("PlaygroundLevel");
            level.Configure("playground", "Playground", "playground", balance);
            ConfigFixture.Complete(balance, level, _created);
            balance.ConfigureHair(hairWorld);
            level.ConfigureRooms(rooms);
            return level;
        }

        [Test]
        public void ToDefinitionConvertsExactly()
        {
            var config = Create<HairWorldConfig>("PlaygroundHairWorld");
            config.Configure(0.1f, 0.01f);
            Assert.AreEqual(new HairWorldDefinition(0.1, 0.01), config.ToDefinition());
        }

        [Test]
        public void RoomsAndSceneZonesConvert()
        {
            var hair = Create<HairWorldConfig>("PlaygroundHairWorld");
            hair.Configure(0.1f, 0.01f);
            var zones = new[] { TestDefinitions.Zone("zone-a") with { RoomId = new RoomId("playground") } };
            var definition = DefinitionBuilder.Build(Level(hair, new RoomEntry("playground", "Playground")), zones);
            Assert.AreEqual(new RoomDefinition(new RoomId("playground"), "Playground"), definition.Level.Rooms.Items.Single());
            Assert.AreEqual(zones[0], definition.Level.Zones.Items.Single());
            Assert.AreEqual(new HairWorldDefinition(0.1, 0.01), definition.HairWorld);
            Assert.AreEqual(0, DefinitionBuilder.Build(Level(hair)).Level.Zones.Count);
        }

        [Test]
        public void MissingHairWorldIsReported()
        {
            var error = Assert.Throws<ConfigException>(() => DefinitionBuilder.Build(Level(null)));
            CollectionAssert.AreEqual(new[] { "PlaygroundBalance.hairWorld: is not set" }, error.Problems.Select(p => p.Path + ": " + p.Message));
        }

        [Test]
        public void BadRoomEntriesAreReported()
        {
            var hair = Create<HairWorldConfig>("PlaygroundHairWorld");
            hair.Configure(0.1f, 0.01f);
            var level = Level(hair, new RoomEntry("Bad Id", "x"), new RoomEntry("a", "A"), new RoomEntry("a", "A2"), null!);
            var zone = TestDefinitions.Zone("zone-a");
            var error = Assert.Throws<ConfigException>(() => DefinitionBuilder.Build(level, new[] { zone, zone }));
            CollectionAssert.AreEqual(
                new[]
                {
                    "PlaygroundLevel.rooms[0]: invalid id Bad Id",
                    "PlaygroundLevel.rooms[2]: duplicate id a",
                    "PlaygroundLevel.rooms[3]: is not set",
                    "PlaygroundLevel.zones: duplicate id zone-a",
                },
                error.Problems.Select(p => p.Path + ": " + p.Message));
        }
    }
}
