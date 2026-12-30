using System;
using Golden.Core.Definitions;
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

        /// <summary>The level "test-level".</summary>
        public static LevelDefinition Level() => new LevelDefinition(new LevelId("test-level"), "Test Level", "test-level");

        /// <summary><see cref="Level"/> and <see cref="Player"/>.</summary>
        public static GameDefinition Game() => new GameDefinition(Level(), Player());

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
