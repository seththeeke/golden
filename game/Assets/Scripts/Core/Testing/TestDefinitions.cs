using System;
using System.Numerics;
using Golden.Core.Definitions;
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
            LookSensitivityDegreesPerCount: 0.08,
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
            Zones(Zone("zone-a", 100, 0, 5), Zone("zone-b", 200, 4, 5)));

        /// <summary>Blocking threshold 0.10, clean epsilon 0.01.</summary>
        public static HairWorldDefinition HairWorld() => new HairWorldDefinition(0.10, 0.01);

        /// <summary><see cref="Level"/>, <see cref="Player"/> and <see cref="HairWorld"/>.</summary>
        public static GameDefinition Game() => new GameDefinition(Level(), Player(), HairWorld());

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
