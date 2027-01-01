using System.Collections.Generic;
using System.Linq;
using Golden.Core.Boss;
using Golden.Core.Definitions;
using Golden.Core.Doors;
using Golden.Core.Ids;
using Golden.Core.Testing;
using NUnit.Framework;
using UnityEngine;

namespace Golden.Config.Tests
{
    /// <summary>docs/specs/27-final-boss.md sections 4 and 5: a level's <see cref="BossConfig"/> converts into its boss and passes the validator.</summary>
    public sealed class BossConfigTests
    {
        private readonly List<Object> _created = new List<Object>();
        private LevelConfig _level = null!;
        private BossConfig _boss = null!;

        /// <summary>Goldie's door as the scene authors it, with no gate of its own.</summary>
        private static DoorDefinition SceneDoor => new DoorDefinition(new DoorId("pg-door-goldie"), "Goldie's Door", new RoomId("north-room"), new RoomId("goldies-room"), null);

        private static DoorDefinition OtherDoor => new DoorDefinition(new DoorId("pg-door-west"), "West Door", new RoomId("playground"), new RoomId("north-room"), null);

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
            _level.ConfigureRooms(new[] { new RoomEntry("playground", "Playground"), new RoomEntry("north-room", "North Room"), new RoomEntry("goldies-room", "Goldie's Room") });
            _boss = ConfigFixture.Create<BossConfig>(_created, "PlaygroundBoss");
            _boss.ConfigureDoor("pg-door-goldie", 0.80f);
            _boss.ConfigurePositions(
                new Vector3(0, -200, 60), new Vector3(0, -199.4f, 60), new Vector3(4, 0.6f, 3), new Vector3(0, -200, 85),
                new Vector3(0, 0, 23.5f), 0, new Vector3(0, 0, 3), new Vector3(0, 1.7f, 0), new Vector3(10, 0, 0));
            _boss.ConfigureRoutes(TestDefinitions.BossRoutes()
                .Select(route => new RouteEntry(route.Select(p => new Vector3(p.X, p.Y, p.Z)).ToArray()))
                .ToArray());
            _level.ConfigureBoss(_boss);
        }

        [TearDown]
        public void Destroy() => ConfigFixture.DestroyAll(_created);

        private GameDefinition Build() => DefinitionBuilder.Build(_level, new List<Golden.Core.Hair.HairZoneDefinition>(), new[] { SceneDoor, OtherDoor });

        private static string[] Problems(GameDefinition definition) => ConfigValidator.Validate(definition).Select(p => $"{p.Path}: {p.Message}").ToArray();

        [Test]
        public void ANewBossConfigHoldsThePlaygroundValues()
        {
            var boss = Build().Level.Boss!;
            Assert.AreEqual(new DoorId("pg-door-goldie"), boss.Door);
            Assert.AreEqual(new RoomId("goldies-room"), boss.ArenaRoom);
            Assert.AreEqual(0.80, boss.RequiredCleanliness);
            Assert.AreEqual(2.5, boss.BedReachMeters);
            Assert.AreEqual(new BossIntroDefinition(4, 2, 2, 3, 3), boss.Intro);
            Assert.AreEqual(6, boss.ConcedeSeconds);
            var run = boss.Run;
            Assert.AreEqual(90, run.TimeLimitSeconds);
            Assert.AreEqual(9, run.SpeedMetersPerSecond);
            Assert.AreEqual(6, run.RouteChangeSeconds);
            Assert.AreEqual(30, run.DropSeconds);
            Assert.AreEqual(40, run.ClumpCount);
            Assert.AreEqual(6, run.ClumpHair);
            Assert.AreEqual(0.4, run.ClumpRadiusMeters);
            Assert.AreEqual(3, run.Routes.Count);
            Assert.IsTrue(run.Routes.All(route => route.Count == 16));
            Assert.AreEqual(new BossDigDefinition(120, 3, 9, 3, 12, 0.8, 20, 10, 2, 40, 40, 1.4), boss.Dig);
            Assert.AreEqual(new BossStormDefinition(150, 6, 5, 20, 15, 2, 0.8, 0.5, 1.0, 2.5, 22, 14, 0.9, 1.0, 2), boss.Storm);
            Assert.AreEqual(6, boss.CloudRadiusMeters);
        }

        [Test]
        public void PositionsConvertToTheSimulationsVectors()
        {
            var boss = Build().Level.Boss!;
            Assert.AreEqual(new System.Numerics.Vector3(0, -200, 60), boss.ArenaCenter);
            Assert.AreEqual(new System.Numerics.Vector3(0, -199.4f, 60), boss.BedCenter);
            Assert.AreEqual(new System.Numerics.Vector3(4, 0.6f, 3), boss.BedHalfExtents);
            Assert.AreEqual(new System.Numerics.Vector3(0, -200, 85), boss.DogFlap);
            Assert.AreEqual(new System.Numerics.Vector3(0, 0, 23.5f), boss.KickOutPoint);
            Assert.AreEqual(0, boss.KickOutYawDegrees);
            Assert.AreEqual(new System.Numerics.Vector3(0, 0, 3), boss.FinalBedPoint);
            Assert.AreEqual(new System.Numerics.Vector3(0, 1.7f, 0), boss.FinalShotPosition);
            Assert.AreEqual(new System.Numerics.Vector3(10, 0, 0), boss.FinalShotEulerDegrees);
            CollectionAssert.AreEqual(TestDefinitions.BossRoutes()[1], boss.Run.Routes[1]);
        }

        [Test]
        public void TheBossesDoorTakesItsRequiredCleanliness()
        {
            var doors = Build().Level.Doors;
            Assert.AreEqual(0.80, doors[new DoorId("pg-door-goldie")].RequiredCleanliness);
            Assert.AreEqual(0, doors[new DoorId("pg-door-west")].RequiredCleanliness);
        }

        [Test]
        public void TheBuiltBossPassesTheValidator()
        {
            CollectionAssert.IsEmpty(Problems(Build()));
        }

        [Test]
        public void ConfigureCopiesEveryValueOfADefinition()
        {
            var expected = TestDefinitions.Boss();
            _boss.Configure(expected);
            var boss = Build().Level.Boss!;
            Assert.AreEqual(expected with { Run = expected.Run with { Routes = boss.Run.Routes } }, boss);
            for (var i = 0; i < expected.Run.Routes.Count; i++)
            {
                CollectionAssert.AreEqual(expected.Run.Routes[i], boss.Run.Routes[i]);
            }
        }

        [Test]
        public void ALevelWithNoBossBuildsNone()
        {
            _level.ConfigureBoss(null);
            var definition = Build();
            Assert.IsNull(definition.Level.Boss);
            Assert.AreEqual(0, definition.Level.Doors[new DoorId("pg-door-goldie")].RequiredCleanliness);
        }

        [Test]
        public void InvalidIdsAndUnsetRoutesAreReported()
        {
            _boss.ConfigureDoor("Goldie Door", 0.8f);
            _boss.ConfigureArenaRoom("");
            _boss.ConfigureRoutes(new RouteEntry[] { null! });
            var error = Assert.Throws<ConfigException>(() => Build());
            CollectionAssert.AreEqual(
                new[] { "PlaygroundBoss.doorId: invalid id Goldie Door", "PlaygroundBoss.arenaRoomId: invalid id ", "PlaygroundBoss.routes[0]: is not set" },
                error!.Problems.Select(p => $"{p.Path}: {p.Message}").ToArray());
        }

        [Test]
        public void ABossDoorNotInTheLevelIsReported()
        {
            _boss.ConfigureDoor("pg-door-nowhere", 0.8f);
            CollectionAssert.AreEqual(new[] { "Level.Boss.Door: unknown door pg-door-nowhere" }, Problems(Build()));
        }

        [TestCase(0f)]
        [TestCase(1.5f)]
        public void ARequiredCleanlinessOutsideZeroToOneIsReported(float value)
        {
            _boss.ConfigureDoor("pg-door-goldie", value);
            CollectionAssert.AreEqual(new[] { "Level.Boss.RequiredCleanliness: must be above 0 and at most 1" }, Problems(Build()));
        }

        [Test]
        public void NoRouteOrAShortRouteIsReported()
        {
            _boss.ConfigureRoutes(new RouteEntry[0]);
            CollectionAssert.AreEqual(new[] { "Level.Boss.Run.Routes: has no route" }, Problems(Build()));
            _boss.ConfigureRoutes(new[] { new RouteEntry(new[] { new Vector3(0, -200, 70), new Vector3(5, -200, 70) }) });
            CollectionAssert.AreEqual(new[] { "Level.Boss.Run.Routes[0]: needs at least three points" }, Problems(Build()));
        }

        [Test]
        public void ACountTimeSpeedHairOrRadiusNotAboveZeroIsReported()
        {
            var values = TestDefinitions.Boss();
            _boss.Configure(values with
            {
                Run = values.Run with { ClumpCount = 0, SpeedMetersPerSecond = 0 },
                Dig = values.Dig with { IntervalSeconds = 0, StartHair = 0 },
                Storm = values.Storm with { HitRadiusMeters = 0 },
            });
            CollectionAssert.AreEqual(
                new[]
                {
                    "Level.Boss.Run.SpeedMetersPerSecond: must be finite and above 0",
                    "Level.Boss.Run.ClumpCount: must be above 0",
                    "Level.Boss.Dig.IntervalSeconds: must be finite and above 0",
                    "Level.Boss.Dig.StartHair: must be finite and above 0",
                    "Level.Boss.Storm.HitRadiusMeters: must be finite and above 0",
                },
                Problems(Build()));
        }
    }
}
