using System.Collections.Generic;
using System.Linq;
using Golden.Core.Doors;
using Golden.Core.Hair;
using Golden.Core.Ids;
using Golden.Core.Testing;
using NUnit.Framework;
using UnityEngine;

namespace Golden.Config.Tests
{
    /// <summary>docs/specs/13-doors.md section 8: scene doors convert into the level.</summary>
    public sealed class DoorConfigTests
    {
        private readonly List<Object> _created = new List<Object>();
        private LevelConfig _level = null!;

        private DoorDefinition West => new DoorDefinition(new DoorId("pg-door-west"), "West Door", new RoomId("playground"), new RoomId("north-room"), null);

        private DoorDefinition East => new DoorDefinition(new DoorId("pg-door-east"), "East Door", new RoomId("playground"), new RoomId("north-room"), new ZoneId("pg-pile-06"));

        private HairZoneDefinition Pile => new HairZoneDefinition(new ZoneId("pg-pile-06"), new RoomId("playground"), new System.Numerics.Vector3(6f, 0f, 9.1f), 1.0, 150, HairZoneShape.PILE);

        [SetUp]
        public void Create()
        {
            var player = ConfigFixture.Create<PlayerConfig>(_created, "PlaygroundPlayer");
            player.Configure(TestDefinitions.Player());
            var balance = ConfigFixture.Create<BalanceProfile>(_created, "PlaygroundBalance");
            balance.Configure(player);
            _level = ConfigFixture.Create<LevelConfig>(_created, "PlaygroundLevel");
            _level.Configure("playground", "Playground", "playground", balance);
            ConfigFixture.Complete(balance, _level, _created);
            _level.ConfigureRooms(new[] { new RoomEntry("playground", "Playground"), new RoomEntry("north-room", "North Room") });
        }

        [TearDown]
        public void Destroy() => ConfigFixture.DestroyAll(_created);

        [Test]
        public void BuildPutsBothSceneDoorsInTheLevel()
        {
            var definition = DefinitionBuilder.Build(_level, new[] { Pile }, new[] { West, East });
            var doors = definition.Level.Doors;
            Assert.AreEqual(2, doors.Count);
            Assert.AreEqual(West, doors[new DoorId("pg-door-west")]);
            Assert.AreEqual(East, doors[new DoorId("pg-door-east")]);
            Assert.AreEqual(new ZoneId("pg-pile-06"), doors[new DoorId("pg-door-east")].BlockedBy);
        }

        [Test]
        public void TheShorterOverloadsBuildNoDoors()
        {
            Assert.AreEqual(0, DefinitionBuilder.Build(_level).Level.Doors.Count);
            Assert.AreEqual(0, DefinitionBuilder.Build(_level, new[] { Pile }).Level.Doors.Count);
        }

        [Test]
        public void TwoDoorsWithOneIdAreReported()
        {
            var twin = West with { DisplayName = "Second West Door" };
            var error = Assert.Throws<ConfigException>(() => DefinitionBuilder.Build(_level, new[] { Pile }, new[] { West, twin, East }));
            CollectionAssert.AreEqual(
                new[] { "PlaygroundLevel.doors: duplicate door id pg-door-west" },
                error!.Problems.Select(p => $"{p.Path}: {p.Message}").ToArray());
        }
    }
}
