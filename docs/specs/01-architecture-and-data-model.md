# Architecture and Data Model

Status: Approved, 2026-12-30.

Builds the simulation's skeleton in `Golden.Core`: typed ids, catalogs, the player and level definitions, `GameDefinition`, `GameState`, `GameSession`, the event bus, effective stats, the core services with their fakes, and `TestDefinitions`. Then builds the configuration layer and the composition root that start a session in the playground. Every later spec adds its types into this skeleton by the extension rules of section 3.8.

## 1. Dependencies

| Leg | Provides | Used as |
|---|---|---|
| `FND-2` | Assemblies `Golden.Core`, `Golden.Config`, `Golden.Runtime`, test assemblies, banned-API analyzer | Folders of section 4 |
| `FND-4` | `Assets/Scenes/Playground/Playground.unity` with root `Room` and `Main Camera` | Scene that receives `GameRoot` |

## 2. Scope

1. `ARC-1`: everything in `Golden.Core` listed in section 4.1.
2. `ARC-2`: `PlayerConfig`, `BalanceProfile`, `LevelConfig`, `DefinitionBuilder`, `GameRoot`, `ConfigErrorScreen`, `SystemClock`, `UnityGameLog`, and the playground configuration assets.
3. Out of scope: every gameplay system. Specs 02 to 12 add them.

## 3. Rules

### 3.1 Identifiers

1. `ZoneId`, `RoomId`, `LevelId`, `EquipmentId`, `ContainerId`, `UpgradeId` and `CatalogItemId` each wrap one string.
2. A valid id matches `^[a-z0-9]+(-[a-z0-9]+)*$` and is at most 64 characters. Constructing an id from any other string, null included, throws `ArgumentException` naming the id type and the value.
3. Two ids of the same type are equal when their strings are equal (ordinal). Ids sort by ordinal string order.
4. `ToString()` returns the string.

### 3.2 Catalogs

1. `Catalog<TId, TItem>` is an immutable ordered collection keyed by id. Its order is the order the items were given in.
2. Constructing a catalog with two items of the same id throws `ArgumentException` naming the id.
3. The indexer throws `KeyNotFoundException` naming the id for an unknown id. `TryGet` returns false instead.

### 3.3 Definitions and State

1. Definitions are `sealed record` types with positional parameters. They are built once per session and never change.
2. `GameState` holds every value that changes during play and that a save needs, and nothing derived. Its setters and mutable collections are `internal`, so only systems in `Golden.Core` change it.
3. `GameState.CreateNew(definition, clock, random)` returns the starting state: `CampaignId` is `random.NextGuid()` in `"D"` format, `LevelId` is `definition.Level.Id`, `CreatedAtUtc` is `clock.UtcNow`, `ActivePlaytimeSeconds` is 0, and `Lifetime` is all zeros. Later legs add their starting values here.

### 3.4 Session

1. `GameSession` is the one entry point the shell calls. Its constructor takes the definition, the state and the services, creates `GameEvents`, `StatSheet` and every system, and exposes each as a property.
2. `Tick(deltaSeconds)` throws `ArgumentOutOfRangeException` when `deltaSeconds` is negative, NaN or infinite. When `Paused` is true, `Tick` returns without changing anything. Otherwise it adds `deltaSeconds` to `State.ActivePlaytimeSeconds`, then ticks each time-based system in this order: `Collection` (`COL-2`), `Saves` (`SAVE-3`).
3. `Paused` is a settable property. The shell sets it for the pause overlay (`PLR-3`).

### 3.5 Events

1. `GameEvents` implements `IGameEvents`. Handlers are kept per event type `T`, in subscription order.
2. `Publish<T>(e)` calls every handler subscribed for exactly `T`, synchronously, in subscription order, over a snapshot taken when `Publish` starts. A handler subscribed or disposed during a publish takes effect from the next publish.
3. A handler that throws is caught. The exception is logged with `IGameLog.Error("Events", "<event type name> handler threw: <exception message>")`, and the remaining handlers still run.
4. Disposing the `IDisposable` returned by `Subscribe` removes the handler. Disposing twice does nothing.
5. Every event is a `sealed record` in the namespace of the system that publishes it.

### 3.6 Effective Stats

1. `StatSheet.Effective(stat, baseValue)` returns `max(0, baseValue x (1 + percentSum) + flatSum)`, where `percentSum` and `flatSum` are the sums every registered `IStatModifierSource` adds for that stat. With no sources it returns `baseValue`.
2. `StatSheet.MoveSpeedMetersPerSecond` is `Effective(MOVE_SPEED, Player.WalkSpeedMetersPerSecond)`.
3. Sources are registered once in the session constructor, never during play.

### 3.7 Services

1. `SeededRandom` is a SplitMix64 generator. The same seed gives the same sequence on every platform. `Next(min, max)` returns an int in `[min, max)` and throws `ArgumentOutOfRangeException` when `max <= min`. `NextDouble()` returns a double in `[0, 1)` built from the top 53 bits. `NextGuid()` fills 16 bytes from the generator and sets the version 4 and RFC 4122 variant bits.
2. `FixedClock` starts at the time it is given and changes only through `Set` and `Advance`.
3. `RecordingGameLog` appends every call to `Entries` and writes nothing else.
4. `SystemClock.UtcNow` returns `DateTimeOffset.UtcNow`.
5. `UnityGameLog` writes `[<category>] <message>` with `Debug.Log`, `Debug.LogWarning` or `Debug.LogError`.
6. Every service reports `Status` as `ServiceStatus.Available("<implementation name>")`.

### 3.8 Extension Rules

Later legs extend this skeleton in exactly these ways, each in the same commit as the type it adds:

1. A new definition becomes a new positional parameter, appended last, on `GameDefinition` or `LevelDefinition`. The leg updates `TestDefinitions` and `DefinitionBuilder` to supply it.
2. A new state part becomes a new `public` property on `GameState`, set by `CreateNew` and by the internal constructor's caller.
3. A new system becomes a new `public` property on `GameSession`, constructed in the constructor after the systems it uses.
4. A new configuration value becomes a field on `BalanceProfile`, `LevelConfig` or a catalog asset, never a literal.

### 3.9 Configuration

1. Each configuration asset converts to its definition with a `ToDefinition()` method. Converted definitions hold no reference to a `UnityEngine.Object`. A `float` field converts through `decimal`, so `1.6f` becomes the double `1.6`, not `1.60000002`.
5. Each configuration asset has an `internal Configure(...)` method that sets every serialized field, for tests and asset builders. `Golden.Config` and `Golden.Runtime` grant internals to their test assemblies through `AssemblyInfo.cs`.
2. `DefinitionBuilder.Build(level)` converts a `LevelConfig` and its `BalanceProfile` into a `GameDefinition`. It collects every problem before throwing one `ConfigException`: a missing (null) asset reference is `ConfigProblem("<asset name>.<field>", "is not set")`; an id that fails the id format is `ConfigProblem("<asset name>.<field>", "invalid id <value>")`; a second item with an id already in its list is `ConfigProblem("<asset name>.<field>", "duplicate id <id>")`.
3. `ConfigValidator.Validate(definition)` returns every problem with a definition, in a stable order, and an empty list for a valid one. Rules owned by this spec: every `PlayerDefinition` value is finite and above 0 (`ConfigProblem("Player.<member>", "must be finite and above 0")`), except `AirControl`, which is within 0 to 1 (`"must be within 0 and 1"`); `LevelDefinition.DisplayName` is not empty or white space (`ConfigProblem("Level.DisplayName", "is empty")`); `LevelDefinition.SaveSlot` matches the id format (`ConfigProblem("Level.SaveSlot", "invalid id <value>")`). Player problems come first, in parameter order, then level problems. Later legs add their rules.
4. A configuration value changed in the Inspector during Play Mode does not change the running session.

### 3.10 Composition Root

`GameRoot.Awake` runs these steps in order:

1. Services: `new GameServices(new SystemClock(), new SeededRandom(DateTimeOffset.UtcNow.Ticks), new UnityGameLog())`.
2. Definition: `DefinitionBuilder.Build(level)`, then `ConfigValidator.Validate`. On a `ConfigException` or any problem, it calls `errorScreen.Show(problems)`, logs each problem with `Error("Config", "<path>: <message>")`, leaves `Session` null, and stops.
3. State: `GameState.CreateNew(definition, clock, random)`. `SAVE-4` replaces this step with a load.
4. Session: `new GameSession(definition, state, services)`.
5. Binding: calls `Bind(session)` on each entry of the serialized `consumers` array in array order. A null entry (`"<object>.consumers[<i>]", "is not set"`) or an entry that does not implement IGameRootConsumer (`"<type> does not implement IGameRootConsumer"`) is a configuration problem reported in step 2, and so is a null `level` (`"<object>.level", "is not set"`).
6. Logs `Info("Session", "Started level <level id>")`.

`GameRoot` runs at execution order -1000, before every other component. `GameRoot.Update` calls `Session.Tick(Time.deltaTime)` when `Session` is not null.

`IGameRootConsumer` lives in `Golden.Core`, so `Golden.Presentation` components bind to the session the same way shell components do.

## 4. Types

### 4.1 ARC-1, Golden.Core

All files are under `game/Assets/Scripts/Core/`. Public members carry `///` doc comments.

```csharp
// Ids/IdFormat.cs, namespace Golden.Core.Ids
public static class IdFormat
{
    public const int MaxLength = 64;
    public static bool IsValid(string? value);
    public static string Require(string? value, string idTypeName);
}

// IsExternalInit.cs, namespace System.Runtime.CompilerServices
internal static class IsExternalInit { }    // lets C# 9 records compile on .NET Standard 2.1; NamingConventionTests skips it

// Ids/ZoneId.cs; RoomId, LevelId, EquipmentId, ContainerId, UpgradeId and CatalogItemId are identical in shape, one file each
// Unity 6.7 compiles C# 9, which has no record structs, so ids are readonly structs with hand-written equality.
public readonly struct ZoneId : IEquatable<ZoneId>, IComparable<ZoneId>
{
    public ZoneId(string value);            // Value = IdFormat.Require(value, nameof(ZoneId))
    public string Value { get; }
    public static bool operator ==(ZoneId left, ZoneId right);
    public static bool operator !=(ZoneId left, ZoneId right);
    public bool Equals(ZoneId other);       // ordinal
    public int CompareTo(ZoneId other);     // ordinal
    public override string ToString();      // Value, or "" for default
}

// Definitions/Catalog.cs, namespace Golden.Core.Definitions
public sealed class Catalog<TId, TItem> where TId : struct
{
    public Catalog(IEnumerable<TItem> items, Func<TItem, TId> idOf);
    public IReadOnlyList<TItem> Items { get; }
    public int Count { get; }
    public TItem this[TId id] { get; }
    public bool TryGet(TId id, out TItem item);
    public bool Contains(TId id);
}

// Definitions/PlayerDefinition.cs
public sealed record PlayerDefinition(
    double WalkSpeedMetersPerSecond,
    double SprintMultiplier,
    double JumpHeightMeters,
    double GravityMetersPerSecond2,
    double GroundAccelerationMetersPerSecond2,
    double AirControl,
    double InteractDistanceMeters,
    double LookSensitivityDegreesPerCount,
    double StrideMeters,
    double CoyoteTimeSeconds);

// Definitions/LevelDefinition.cs
public sealed record LevelDefinition(LevelId Id, string DisplayName, string SaveSlot);

// Definitions/GameDefinition.cs
public sealed record GameDefinition(LevelDefinition Level, PlayerDefinition Player);

// Definitions/ConfigProblem.cs
public sealed record ConfigProblem(string Path, string Message);

// Definitions/ConfigValidator.cs
public static class ConfigValidator
{
    public static IReadOnlyList<ConfigProblem> Validate(GameDefinition definition);
}

// State/LifetimeStats.cs, namespace Golden.Core.State
public sealed class LifetimeStats
{
    public double HairCollected { get; internal set; }
    public double HairDeposited { get; internal set; }
    public decimal CoinsEarned { get; internal set; }
    public decimal CoinsSpent { get; internal set; }
    public int Deposits { get; internal set; }
}

// State/GameState.cs
public sealed class GameState
{
    internal GameState(string campaignId, LevelId levelId, DateTimeOffset createdAtUtc);
    public string CampaignId { get; }
    public LevelId LevelId { get; }
    public DateTimeOffset CreatedAtUtc { get; }
    public double ActivePlaytimeSeconds { get; internal set; }
    public LifetimeStats Lifetime { get; }
    public static GameState CreateNew(GameDefinition definition, IClock clock, IRandom random);
}

// Events/IGameEvents.cs, namespace Golden.Core.Events
public interface IGameEvents
{
    IDisposable Subscribe<T>(Action<T> handler) where T : class;
    void Publish<T>(T gameEvent) where T : class;
}

// Events/GameEvents.cs
public sealed class GameEvents : IGameEvents
{
    public GameEvents(IGameLog log);
}

// Stats/StatId.cs, namespace Golden.Core.Stats
public enum StatId { COLLECTION_RATE, COLLECTION_RANGE, COLLECTION_RADIUS, MOVE_SPEED }

// Stats/IStatModifierSource.cs
public interface IStatModifierSource
{
    void Accumulate(StatId stat, ref double percentSum, ref double flatSum);
}

// Stats/StatSheet.cs
public sealed class StatSheet
{
    public StatSheet(PlayerDefinition player);
    public void AddSource(IStatModifierSource source);
    public double Effective(StatId stat, double baseValue);
    public double MoveSpeedMetersPerSecond { get; }
}

// Services/ServiceStatus.cs, namespace Golden.Core.Services
public sealed record ServiceStatus(bool IsAvailable, string Detail)
{
    public static ServiceStatus Available(string detail);
    public static ServiceStatus Unavailable(string detail);
}

// Services/IClock.cs, IRandom.cs, IGameLog.cs
public interface IClock { DateTimeOffset UtcNow { get; } ServiceStatus Status { get; } }
public interface IRandom { int Next(int minInclusive, int maxExclusive); double NextDouble(); Guid NextGuid(); ServiceStatus Status { get; } }
public interface IGameLog { void Info(string category, string message); void Warn(string category, string message); void Error(string category, string message); ServiceStatus Status { get; } }

// Services/SeededRandom.cs
public sealed class SeededRandom : IRandom { public SeededRandom(long seed); }

// Services/Fakes/FixedClock.cs, namespace Golden.Core.Services.Fakes
public sealed class FixedClock : IClock
{
    public FixedClock(DateTimeOffset start);
    public void Set(DateTimeOffset utcNow);
    public void Advance(TimeSpan by);
}

// Services/Fakes/RecordingGameLog.cs
public enum LogLevel { INFO, WARN, ERROR }
public sealed record LogEntry(LogLevel Level, string Category, string Message);
public sealed class RecordingGameLog : IGameLog
{
    public IReadOnlyList<LogEntry> Entries { get; }
}

// Session/IGameRootConsumer.cs, namespace Golden.Core.Session
public interface IGameRootConsumer { void Bind(GameSession session); }

// Session/GameServices.cs
public sealed record GameServices(IClock Clock, IRandom Random, IGameLog Log);

// Session/GameSession.cs
public sealed class GameSession
{
    public GameSession(GameDefinition definition, GameState state, GameServices services);
    public GameDefinition Definition { get; }
    public GameState State { get; }
    public GameServices Services { get; }
    public IGameEvents Events { get; }
    public StatSheet Stats { get; }
    public bool Paused { get; set; }
    public void Tick(double deltaSeconds);
}

// Testing/TestDefinitions.cs, namespace Golden.Core.Testing
public static class TestDefinitions
{
    public static readonly DateTimeOffset Epoch;   // 2026-01-01T00:00:00Z
    public static PlayerDefinition Player();       // the playground values of section 5
    public static LevelDefinition Level();         // ("test-level", "Test Level", "test-level")
    public static GameDefinition Game();           // Level() and Player()
    public static GameServices Services(RecordingGameLog? log = null); // FixedClock(Epoch), SeededRandom(1), log or a new RecordingGameLog
    public static GameSession Session(GameDefinition? definition = null, GameServices? services = null);
}
```

Tests change single values with `with` expressions: `TestDefinitions.Game() with { Player = TestDefinitions.Player() with { WalkSpeedMetersPerSecond = 2 } }`.

### 4.2 ARC-2, Golden.Config and Golden.Runtime

```csharp
// Scripts/Config/PlayerConfig.cs, namespace Golden.Config
[CreateAssetMenu(menuName = "Golden/Player Config")]
public sealed class PlayerConfig : ScriptableObject
{
    [SerializeField] private float walkSpeed;
    [SerializeField] private float sprintMultiplier;
    [SerializeField] private float jumpHeight;
    [SerializeField] private float gravity;
    [SerializeField] private float groundAcceleration;
    [SerializeField] private float airControl;
    [SerializeField] private float interactDistance;
    [SerializeField] private float lookSensitivity;
    [SerializeField] private float strideMeters;
    [SerializeField] private float coyoteTime;
    public PlayerDefinition ToDefinition();
}

// Scripts/Config/BalanceProfile.cs
[CreateAssetMenu(menuName = "Golden/Balance Profile")]
public sealed class BalanceProfile : ScriptableObject
{
    [SerializeField] private PlayerConfig? player;
    public PlayerConfig? Player { get; }
}

// Scripts/Config/LevelConfig.cs
[CreateAssetMenu(menuName = "Golden/Level Config")]
public sealed class LevelConfig : ScriptableObject
{
    [SerializeField] private string levelId = "";
    [SerializeField] private string displayName = "";
    [SerializeField] private string saveSlot = "";
    [SerializeField] private BalanceProfile? balanceProfile;
}

// Scripts/Config/ConfigException.cs
public sealed class ConfigException : Exception
{
    public ConfigException(IReadOnlyList<ConfigProblem> problems);
    public IReadOnlyList<ConfigProblem> Problems { get; }
}

// Scripts/Config/DefinitionBuilder.cs
public static class DefinitionBuilder
{
    public static GameDefinition Build(LevelConfig level);
}

// Scripts/Runtime/Root/GameRoot.cs, namespace Golden.Runtime.Root
public sealed class GameRoot : MonoBehaviour
{
    [SerializeField] private LevelConfig? level;
    [SerializeField] private MonoBehaviour[] consumers = Array.Empty<MonoBehaviour>();
    [SerializeField] private ConfigErrorScreen? errorScreen;
    public GameSession? Session { get; }
}

// Scripts/Runtime/Root/ConfigErrorScreen.cs
public sealed class ConfigErrorScreen : MonoBehaviour
{
    [SerializeField] private PanelSettings? panelSettings;      // Assets/UI/GoldenPanelSettings.asset
    internal IReadOnlyList<ConfigProblem> Shown { get; }         // for tests
    public void Show(IReadOnlyList<ConfigProblem> problems);
}

// Scripts/Runtime/Services/SystemClock.cs, UnityGameLog.cs, namespace Golden.Runtime.Services
public sealed class SystemClock : IClock { }
public sealed class UnityGameLog : IGameLog { }
```

`Assets/UI/GoldenTheme.tss` holds `@import url("unity-theme://default");`, and `Assets/UI/GoldenPanelSettings.asset` uses it with Scale With Screen Size at 1920 by 1080. `ConfigErrorScreen.Show` adds a `UIDocument` with those panel settings at sorting order 1000 and builds a full-screen overlay: a black backing, the heading `Configuration problems`, and one line per problem as `<path>: <message>` in white system font.

## 5. Configuration

| Asset | Path | Field | Playground value |
|---|---|---|---|
| `PlaygroundPlayer` | `Assets/Config/Playground/PlaygroundPlayer.asset` | `walkSpeed` | 4.5 m/s |
| | | `sprintMultiplier` | 1.6 |
| | | `jumpHeight` | 1.0 m |
| | | `gravity` | 20 m/s2 |
| | | `groundAcceleration` | 40 m/s2 |
| | | `airControl` | 0.3 |
| | | `interactDistance` | 2.5 m |
| | | `lookSensitivity` | 0.2128 degrees per count |
| | | `strideMeters` | 1.6 m |
| | | `coyoteTime` | 0.1 s |
| `PlaygroundBalance` | `Assets/Config/Playground/PlaygroundBalance.asset` | `player` | `PlaygroundPlayer` |
| `PlaygroundLevel` | `Assets/Config/Playground/PlaygroundLevel.asset` | `levelId` | `playground` |
| | | `displayName` | `Playground` |
| | | `saveSlot` | `playground` |
| | | `balanceProfile` | `PlaygroundBalance` |

`TestDefinitions.Player()` returns the same values as `PlaygroundPlayer`.

## 6. Unity Components

| Component | Assembly | File | Does |
|---|---|---|---|
| `GameRoot` | `Golden.Runtime` | `Scripts/Runtime/Root/GameRoot.cs` | Section 3.10 |
| `ConfigErrorScreen` | `Golden.Runtime` | `Scripts/Runtime/Root/ConfigErrorScreen.cs` | Shows configuration problems |
| `SystemClock` | `Golden.Runtime` | `Scripts/Runtime/Services/SystemClock.cs` | `IClock` on the system clock |
| `UnityGameLog` | `Golden.Runtime` | `Scripts/Runtime/Services/UnityGameLog.cs` | `IGameLog` on the Unity Console |

## 7. Playground

`Playground.unity` gets a root object `GameRoot` holding `GameRoot` with `level` set to `PlaygroundLevel`, and `ConfigErrorScreen` on the same object with `GoldenPanelSettings`, assigned to `errorScreen`. The `consumers` array starts empty.

## 8. Tests

| Tier | Class | Cases |
|---|---|---|
| Unit (EditMode) | `IdTests` | Each id type accepts `a`, `a-1`, `handheld-vacuum`; rejects null, empty, `A`, `a_b`, `-a`, `a-`, `a--b`, 65 characters; equality and ordinal ordering; `ToString` |
| Unit (EditMode) | `CatalogTests` | Keeps input order; indexer and `TryGet` for known and unknown ids; duplicate id throws naming the id; `Contains`; `Count` |
| Unit (EditMode) | `GameStateTests` | `CreateNew` sets campaign id from the random source, level id, creation time, zero playtime and zero lifetime totals |
| Unit (EditMode) | `GameSessionTests` | `Tick` adds playtime; `Tick` while paused changes nothing; negative, NaN and infinite deltas throw; properties expose what was given |
| Unit (EditMode) | `GameEventsTests` | Delivery in subscription order; exact type only; dispose removes; double dispose; subscribe and dispose during publish take effect next publish; a throwing handler is logged and the next handler runs |
| Unit (EditMode) | `StatSheetTests` | No sources returns base; percent and flat sums from two sources; result clamps at 0; `MoveSpeedMetersPerSecond` |
| Unit (EditMode) | `SeededRandomTests` | Same seed gives the same first 100 values; `Next` bounds and invalid range; `NextDouble` in range; `NextGuid` version 4 bits |
| Unit (EditMode) | `FakeServiceTests` | `FixedClock` set and advance; `RecordingGameLog` records level, category and message |
| Unit (EditMode) | `ConfigValidatorTests` | `TestDefinitions.Game()` is valid; each `PlayerDefinition` rule with a zero, a negative and a NaN value; `AirControl` 1.1; empty display name; bad save slot |
| Unit (EditMode) | `DefinitionBuilderTests` (Config) | Converts every `PlayerConfig` field; null `balanceProfile` and null `player` throw `ConfigException` with paths `PlaygroundLevel.balanceProfile` and `PlaygroundBalance.player` |
| Unit (EditMode) | `CommittedConfigTests` (Config) | Every `LevelConfig` under `Assets/Config/` builds and validates with no problems |
| Functional (PlayMode) | `GameRootTests` | The playground starts a session for level `playground` and logs `[Session] Started level playground`; a `LevelConfig` with no balance profile shows `ConfigErrorScreen` and leaves `Session` null; a consumer receives `Bind` with the session; playtime advances while playing |

## 9. Legs

### ARC-1: Simulation skeleton

1. Requires: FND-4.
2. Build: every file of section 4.1, following sections 3.1 to 3.8.
3. Tests: `IdTests`, `CatalogTests`, `GameStateTests`, `GameSessionTests`, `GameEventsTests`, `StatSheetTests`, `SeededRandomTests`, `FakeServiceTests`, `ConfigValidatorTests`.
4. Done when: `node scripts/unity.mjs verify` passes with every file of section 4.1 at 90% coverage or more.
5. Playground check: None.

### ARC-2: Configuration and composition root

1. Requires: ARC-1.
2. Build: every file of section 4.2 following sections 3.9 and 3.10; the three assets of section 5; the `GameRoot` object of section 7.
3. Tests: `DefinitionBuilderTests`, `CommittedConfigTests`, `GameRootTests`.
4. Done when: `node scripts/unity.mjs verify` passes.
5. Playground check: Press Play in the playground and see `[Session] Started level playground` in the Console. Clear `PlaygroundBalance` from `PlaygroundLevel`, press Play, see the configuration problems screen, and restore the field.

## Appendix: Implementation Progress

1. 2026-12-30, ARC-1: every file of section 4.1, with ids as readonly structs (C# 9) and the `IsExternalInit` shim. 103 Core tests plus the architecture and naming tests: `verify` passed (105 EditMode, 4 PlayMode, build), every gated class at 100% sequence coverage. The `test:edit` gate now deletes old coverage results before it runs.
2. 2026-12-30, ARC-2: configuration types, `DefinitionBuilder`, `GameRoot`, `ConfigErrorScreen`, `SystemClock`, `UnityGameLog`, the three playground assets, the UI theme and panel settings, and the scene's `GameRoot`. In the Editor: 112 EditMode and 9 PlayMode tests pass; the Console shows `[Session] Started level playground`; the error screen renders its heading and problem line.
