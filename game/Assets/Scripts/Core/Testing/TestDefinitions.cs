using System;
using System.Numerics;
using Golden.Core.Definitions;
using Golden.Core.Containers;
using Golden.Core.Economy;
using Golden.Core.Equipment;
using Golden.Core.Hair;
using Golden.Core.Ids;
using Golden.Core.Services;
using Golden.Core.Services.Fakes;
using Golden.Core.Session;
using Golden.Core.State;

namespace Golden.Core.Testing
{
    /// <summary>Valid definitions and sessions for tests. Change single values with <c>with</c> expressions.</summary>
    public static class TestDefinitions
    {
        /// <summary>The fixed start time of test clocks: 2026-01-01T00:00:00Z.</summary>
        public static readonly DateTimeOffset Epoch = new DateTimeOffset(2026, 1, 1, 0, 0, 0, TimeSpan.Zero);

        /// <summary>The playground player values.</summary>
        public static PlayerDefinition Player() => new PlayerDefinition(
            WalkSpeedMetersPerSecond: 4.5,
            SprintMultiplier: 1.6,
            JumpHeightMeters: 1.0,
            GravityMetersPerSecond2: 20,
            GroundAccelerationMetersPerSecond2: 40,
            AirControl: 0.3,
            InteractDistanceMeters: 2.5,
            LookSensitivityDegreesPerCount: 0.1064,
            StrideMeters: 1.6,
            CoyoteTimeSeconds: 0.1);

        /// <summary>The room "room-a", "Room A".</summary>
        public static RoomDefinition Room() => new RoomDefinition(new RoomId("room-a"), "Room A");

        /// <summary>A zone in "room-a" at y 0.</summary>
        public static HairZoneDefinition Zone(string id, double hair = 100, double x = 0, double z = 0, double radius = 1, HairZoneShape shape = HairZoneShape.PILE) =>
            new HairZoneDefinition(new ZoneId(id), new RoomId("room-a"), new Vector3((float)x, 0, (float)z), radius, hair, shape);

        /// <summary>A room catalog.</summary>
        public static Catalog<RoomId, RoomDefinition> Rooms(params RoomDefinition[] rooms) => new Catalog<RoomId, RoomDefinition>(rooms, room => room.Id);

        /// <summary>A zone catalog.</summary>
        public static Catalog<ZoneId, HairZoneDefinition> Zones(params HairZoneDefinition[] zones) => new Catalog<ZoneId, HairZoneDefinition>(zones, zone => zone.Id);

        /// <summary>The level "test-level" with <see cref="Room"/>, "zone-a" (100 hair at x 0, z 5) and "zone-b" (200 hair at x 4, z 5).</summary>
        public static LevelDefinition Level() => new LevelDefinition(
            new LevelId("test-level"), "Test Level", "test-level",
            Rooms(Room()),
            Zones(Zone("zone-a", 100, 0, 5), Zone("zone-b", 200, 4, 5)),
            new EquipmentId("tweezers"),
            new ContainerId("small-bag"));

        /// <summary>Blocking threshold 0.10, clean epsilon 0.01.</summary>
        public static HairWorldDefinition HairWorld() => new HairWorldDefinition(0.10, 0.01);

        /// <summary>Tier 1, targeted, click: 2 per use, 3.0 m, 0.25 s cooldown.</summary>
        public static EquipmentDefinition Tweezers() => new EquipmentDefinition(
            new EquipmentId("tweezers"), "Tweezers", "Plucks a few hairs per click.", 1, Targeting.TARGETED, Activation.CLICK, 2, 0, 3.0, 0, 0.25);

        /// <summary>Tier 2, area, click: 6 per use, 2.0 m, radius 1.2 m, 0.6 s cooldown.</summary>
        public static EquipmentDefinition Broom() => new EquipmentDefinition(
            new EquipmentId("broom"), "Broom", "Sweeps an area per swing.", 2, Targeting.AREA, Activation.CLICK, 6, 0, 2.0, 1.2, 0.6);

        /// <summary>Tier 3, targeted, hold: 30 per second, 2.5 m.</summary>
        public static EquipmentDefinition HandheldVacuum() => new EquipmentDefinition(
            new EquipmentId("handheld-vacuum"), "Handheld Vacuum", "Pulls hair from one pile while held.", 3, Targeting.TARGETED, Activation.HOLD, 0, 30, 2.5, 0, 0);

        /// <summary>Tier 5, area, hold: 60 per second, 3.0 m, radius 1.5 m.</summary>
        public static EquipmentDefinition BackpackVacuum() => new EquipmentDefinition(
            new EquipmentId("backpack-vacuum"), "Backpack Vacuum", "Pulls hair from every pile in reach while held.", 5, Targeting.AREA, Activation.HOLD, 0, 60, 3.0, 1.5, 0);

        /// <summary>An equipment catalog.</summary>
        public static Catalog<EquipmentId, EquipmentDefinition> Equipment(params EquipmentDefinition[] tools) =>
            new Catalog<EquipmentId, EquipmentDefinition>(tools, tool => tool.Id);

        /// <summary>Tier 1, 100 hair.</summary>
        public static ContainerDefinition SmallBag() => new ContainerDefinition(new ContainerId("small-bag"), "Small Bag", 1, 100);

        /// <summary>Tier 2, 500 hair.</summary>
        public static ContainerDefinition LaundrySack() => new ContainerDefinition(new ContainerId("laundry-sack"), "Laundry Sack", 2, 500);

        /// <summary>A container catalog.</summary>
        public static Catalog<ContainerId, ContainerDefinition> Containers(params ContainerDefinition[] containers) =>
            new Catalog<ContainerId, ContainerDefinition>(containers, container => container.Id);

        /// <summary>Warnings at 0.75, 0.90 and 1.00.</summary>
        public static ContainerRules ContainerRules() => new ContainerRules(new[] { 0.75, 0.90, 1.00 });

        /// <summary>10 hair per coin, starting at 0 coins.</summary>
        public static EconomyDefinition Economy() => new EconomyDefinition(10, 0m, "coins");

        /// <summary><see cref="Level"/>, <see cref="Player"/>, <see cref="HairWorld"/>, the four tools, both containers and <see cref="Economy"/>.</summary>
        public static GameDefinition Game() => new GameDefinition(
            Level(), Player(), HairWorld(),
            Equipment(Tweezers(), Broom(), HandheldVacuum(), BackpackVacuum()),
            Containers(SmallBag(), LaundrySack()), ContainerRules(),
            Economy());

        /// <summary>A fixed clock at <see cref="Epoch"/>, seed 1, and <paramref name="log"/> or a new recording log.</summary>
        public static GameServices Services(RecordingGameLog? log = null) =>
            new GameServices(new FixedClock(Epoch), new SeededRandom(1), log ?? new RecordingGameLog());

        /// <summary>A session with a new state for <paramref name="definition"/> (default <see cref="Game"/>).</summary>
        public static GameSession Session(GameDefinition? definition = null, GameServices? services = null)
        {
            var def = definition ?? Game();
            var svc = services ?? Services();
            return new GameSession(def, GameState.CreateNew(def, svc.Clock, svc.Random), svc);
        }
    }
}
