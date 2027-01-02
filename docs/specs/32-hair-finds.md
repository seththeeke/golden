# Hair Finds

Status: Approved, 2027-01-01.

Builds finds: coins and coin bundles hidden in the hair. Level hair that a tool takes from a zone rolls for a find every 50 hair; a find pops out of the heap in a bouncing arc, lands on the floor between the heap and the player, and waits there, kept in the save, until the player walks close and it flies to them. A coin adds 1 coin to the balance and a bundle 10. Every new game finds its first coin after its first 30 hair, so the player learns that finds exist. The coin and the bundle are Blender models.

## 1. Dependencies

| Leg | Provides | Used as |
|---|---|---|
| `ARC-1` | `GameServices.Random` | `IRandom.NextDouble(): double` in `[0, 1)` |
| `ARC-1` | `IGameEvents` | `Publish<T>(T)`, `Subscribe<T>(Action<T>): IDisposable` |
| `ARC-1` | `GameSession` | Constructs `FindSystem` after `Economy`; `public FindSystem Finds { get; }` |
| `HAIR-1` | `HairWorld` | `Remove(ZoneId, double): double`, `Definition.Level.Zones.TryGet(ZoneId, out HairZoneDefinition)` |
| `HAIR-1` | `HairZoneDefinition` | `Center: System.Numerics.Vector3`, `RadiusMeters: double`, `RoomId: RoomId` |
| `HAIR-2` | `HairZoneRegistry` | Adds `public bool TryGetAuthoring(ZoneId zone, out HairZoneAuthoring authoring)`; `HairZoneAuthoring.Radius` |
| `HFX-2` | `IHairHeapTop` | `TopMeters: float`, the heap's drawn peak |
| `COL-1` | `CollectionSystem` | Its level `HairWorld.Remove` calls in `Evaluate` and `ClearCandidates` report to `FindSystem.Progress` |
| `TOOL-5` | `BlackHoleSystem` | Its level `HairWorld.Remove` calls report to `FindSystem.Progress` |
| `ECO-1` | `EconomySystem` | Adds `internal void AddFound(decimal coins)`; `BalanceChanged(decimal)` |
| `ECO-1` | `LifetimeStats` | `CoinsEarned: decimal` |
| `SAVE-1`, `SAVE-3` | `SaveData`, `SaveMapper`, `SaveValidator`, `SaveMigrations.CurrentSchemaVersion` (2) | Schema 3 adds `finds` |
| `ARC-2` | `BalanceProfile`, `DefinitionBuilder`, `ConfigValidator`, `ConfigProblem` | `finds` field, `FindsDefinition` built and validated |
| `SND-1` | `AudioCueId`, `AudioCueRouter`, `AudioCueBank`, `PlaceholderClipFactory.Create(AudioCueId)` | Cues `FIND_POP` and `FIND_PICKUP` |
| `PLR-1` | `PlayerMotor` | `transform.position`, the player's feet |
| `HUD-2` | `IDevCommand`, `DevCommandCatalog`, `DevContext` (`Session`, `Root`, `ViewCamera`) | The `Finds` group |
| `ART-1` | `art-source/common/golden_blender.py`, `ArtModelImport.Configure(path)` | The `Coin` and `CoinBundle` models |

## 2. Scope

1. The find rule in `Golden.Core`: rolls, the first coin, pending finds, collecting, saving.
2. Landing, pickup and the magnet in `Golden.Runtime`; the pop, the idle motion, the pickup flight, the floating amount and two sound cues in `Golden.Presentation`.
3. The `Coin` and `CoinBundle` Blender models.
4. Out of scope: finds other than coins, finds in boss hair, and HUD messages for finds.

## 3. Rules

### 3.1 Rolls

1. Finds come only from level hair a tool takes: each `HairWorld.Remove` that `CollectionSystem` or `BlackHoleSystem` performs on a level zone calls `FindSystem.Progress(zone, removed)` with the amount `Remove` returned. Boss hair, `HairWorld.DevClear` and refills never roll.
2. `Progress` adds the amount to `ProgressHair`. While `ProgressHair` is at least `HairPerRoll` (50), it subtracts `HairPerRoll` and rolls once: `r = Random.NextDouble()`; `r < BundleChance` (0.01) gives a `BUNDLE`; otherwise `r < BundleChance + CoinChance` (0.01 + 0.04) gives a `COIN`; otherwise nothing.
3. A roll that gives a find spawns it at the zone passed to `Progress` (rule 3.3). One `Progress` call that crosses several rolls spawns each find it gives.
4. `Progress` with an amount that is 0, negative, NaN or infinite does nothing.
5. Chances per 50 hair give, on average, one find per 1,000 hair and 0.14 coins per 50 hair, against 5 coins the bin pays for the same hair.

### 3.2 First Coin

1. While `FirstCoinGiven` is false, `Progress` also adds the amount to `FirstCoinProgressHair`. When it reaches `FirstCoinHair` (30), the system spawns one `COIN` at that zone and sets `FirstCoinGiven` true.
2. The first coin is in addition to the rolls of rule 3.1. A roll in the same call still spawns its own find.
3. A new game starts with `FirstCoinGiven` false. A save from schema 2 loads with `FirstCoinGiven` false and `FirstCoinProgressHair` 0.

### 3.3 Pending Finds

1. Spawning assigns `Id = NextId`, then increments `NextId`. A find holds its id, kind, value (`CoinValue` 1 for a `COIN`, `BundleValue` 10 for a `BUNDLE`), zone, and position, which starts at the zone's center and is set by `Land`.
2. Spawning adds the find to `Pending` and publishes `FindSpawned(find)`.
3. `Land(id, position)` sets a pending find's position and publishes nothing. An id that is not pending does nothing.
4. `Collect(id)` for a pending find removes it, adds its value to the balance through `EconomySystem.AddFound`, adds the value to `Lifetime.CoinsEarned` and `Lifetime.CoinsFound` and 1 to `Lifetime.FindsCollected`, publishes `FindCollected(id, kind, value, balance)` then `BalanceChanged(balance)`, and returns true. An id that is not pending returns false and changes nothing. `Collect` while the session is paused returns false.
5. Pending finds never expire. They are saved with their positions and reappear where they landed after a load.
6. `DevSpawn(kind, zone)` spawns a find as rule 3.3.1 does; it throws `KeyNotFoundException` for a zone not in the level.

### 3.4 Landing

1. `FindSpawner` reacts to `FindSpawned` in the same frame. The launch point is above the zone's center at the heap's drawn peak (`IHairHeapTop.TopMeters`), or 0.3 m above the center when the zone draws no heap.
2. The landing direction is horizontal from the zone's center toward the player's feet, turned by a random angle within `LandingSpreadDegrees` (30) either way. With the player at the center, the direction is +Z.
3. The landing distance is `zone radius + LandingMarginMeters` (0.6) from the center, or the player's horizontal distance from the center when that is smaller and at least the zone radius.
4. A sphere cast of radius 0.1 m from 0.4 m above the center to 0.4 m above the landing point, against layers `Environment` (6) and `Station` (7), where walls and furniture colliders lie, stops the landing 0.2 m before the first hit.
5. A landing where a capsule of radius 0.35 m from the floor to 3 m overlaps the target of another zone that still holds hair steps toward the player's feet, 0.1 m at a time, until it is clear; a heap's target reaches its drawn peak and a drape's covers its slab, so a find never lands hidden in a neighbouring heap or under a drape. It stops at the player's feet.
6. A ray down from 2 m above the landing point against the same layers sets its height: the find rests on the hit point. With no hit it rests at the zone center's height.
7. The spawner calls `Land(id, position)` with the resting point.

### 3.5 Pickup

1. A find can be picked up once its pop has finished (`PopSeconds` 0.9 after it spawned) or at once when it was loaded from a save.
2. Each frame, for each pickable find within `MagnetMeters` (1.5) of the player's feet horizontally and within 1.5 m vertically, `FindPickup` starts its flight: over `FlightSeconds` (0.25) it eases to 1.0 m above the player's feet and shrinks to 0.3 of its size, then calls `Collect(id)`.
3. Nothing is picked up while the session is paused or a UI panel owns the input.

### 3.6 Look, Motion and Sound

1. The pop: the find rises from the launch point in a ballistic arc to the resting point with its apex `PopApexMeters` (0.7) above the higher of the two, over 0.55 s; it then bounces twice, 0.12 m and 0.04 m high over 0.22 s and 0.13 s, spinning 540 degrees a second about its own flat axis for a coin and tumbling 360 degrees a second for a bundle, and settles upright.
2. On landing, a coin stands on its edge and a bundle sits on its base. At rest, each turns 90 degrees a second about the up axis and bobs 0.03 m at 0.8 Hz; a coin glints every 1.6 s (a white spark billboard at its top edge, 0.15 s).
3. On `FindSpawned`, cue `FIND_POP` plays; on `FindCollected`, `FIND_PICKUP` plays and a `TextMesh` (`LegacyRuntime.ttf`, character size 0.05, golden `#D9A441`) reading `+<CoinFormat.FormatAmount(value)>` rises 0.5 m above the player's view point, 0.8 m ahead, and fades over 1 s, facing the camera.
4. A coin is 0.16 m across and 0.025 m thick; a bundle is 0.30 m tall and 0.24 m wide.

| Cue | Length | Sound | Peak |
|---|---|---|---|
| `FIND_POP` | 0.18 s | A soft noise puff (white noise through a one-pole low-pass, coefficient 0.15, decaying with time constant 0.03 s), then a sine sweeping 500 to 900 Hz from 0.03 s, decaying with time constant 0.06 s | 0.5 |
| `FIND_PICKUP` | 0.35 s | Sine at 1,319 Hz for 0.1 s, then 1,760 Hz for 0.25 s, each decaying with time constant 0.08 s, with its octave at 0.3 of the level | 0.6 |

### 3.7 Models

| Model | Look | Triangles | Materials |
|---|---|---|---|
| `Coin` | A chunky gold coin with a raised rim, a paw print embossed on both faces and a reeded edge | 2,000 or fewer | `CoinGold` |
| `CoinBundle` | A stuffed burlap drawstring sack with a gathered neck tied by a gold cord in a bow, a paw print stitched on its front and three gold coins peeking out of the top | 8,000 or fewer | `SackBurlap`, `CoinGold`, `Cord` |

1. Each model's origin is its resting point: the bottom of the coin's edge, the bottom of the bundle's base. `FindVisual` shows the model as a child `Model`, or a primitive `Fallback` (a gold cylinder for a coin, a tan sphere for a bundle) while the model is missing.
2. `CoinGold` is metallic 1, smoothness 0.8, base color `#E0B040`.

## 4. Types

### 4.1 FIND-1, Golden.Core

```csharp
// Scripts/Core/Finds/FindKind.cs, namespace Golden.Core.Finds
public enum FindKind { COIN, BUNDLE }

// Scripts/Core/Finds/FindsDefinition.cs
public sealed record FindsDefinition(
    double HairPerRoll, double CoinChance, double BundleChance,
    decimal CoinValue, decimal BundleValue, double FirstCoinHair,
    double PopSeconds, double MagnetMeters);

// Scripts/Core/Finds/Find.cs
public sealed class Find
{
    public int Id { get; }
    public FindKind Kind { get; }
    public decimal Value { get; }
    public ZoneId ZoneId { get; }
    public System.Numerics.Vector3 Position { get; internal set; }
}

// Scripts/Core/Finds/FindsState.cs
public sealed class FindsState
{
    public double ProgressHair { get; internal set; }
    public double FirstCoinProgressHair { get; internal set; }
    public bool FirstCoinGiven { get; internal set; }
    public int NextId { get; internal set; }
    public IReadOnlyList<Find> Pending { get; }
}

// Scripts/Core/Finds/FindSystem.cs
public sealed class FindSystem
{
    public FindSystem(GameDefinition definition, GameState state, EconomySystem economy, IRandom random, IGameEvents events, Func<bool> isPaused);
    public IReadOnlyList<Find> Pending { get; }
    public void Progress(ZoneId zone, double hair);
    public void Land(int id, System.Numerics.Vector3 position);
    public bool Collect(int id);
    public Find DevSpawn(FindKind kind, ZoneId zone);
}

// Scripts/Core/Finds/FindSpawned.cs, FindCollected.cs
public sealed record FindSpawned(Find Find);
public sealed record FindCollected(int Id, FindKind Kind, decimal Value, decimal BalanceCoins);

// Scripts/Core/Persistence/FindsSave.cs
public sealed class FindsSave
{
    [JsonProperty("progressHair")] public double ProgressHair { get; set; }
    [JsonProperty("firstCoinProgressHair")] public double FirstCoinProgressHair { get; set; }
    [JsonProperty("firstCoinGiven")] public bool FirstCoinGiven { get; set; }
    [JsonProperty("nextId")] public int NextId { get; set; }
    [JsonProperty("pending")] public List<FindSave> Pending { get; set; } = new();
}

public sealed class FindSave
{
    [JsonProperty("id")] public int Id { get; set; }
    [JsonProperty("kind")] public string Kind { get; set; } = "";
    [JsonProperty("zone")] public string Zone { get; set; } = "";
    [JsonProperty("x")] public double X { get; set; }
    [JsonProperty("y")] public double Y { get; set; }
    [JsonProperty("z")] public double Z { get; set; }
}
```

| Type | Change |
|---|---|
| `GameDefinition` | Appends `FindsDefinition Finds` |
| `GameState` | Adds `public FindsState Finds`; `CreateNew` starts it empty with `FirstCoinGiven` false and `NextId` 1 |
| `GameSession` | Adds `public FindSystem Finds`, constructed after `Economy` and passed to `CollectionSystem` and `BlackHoleSystem` as an optional last argument |
| `EconomySystem` | Adds `internal void AddFound(decimal coins)`: adds to the balance and to `Lifetime.CoinsEarned` |
| `LifetimeStats`, `LifetimeSave` | Add `CoinsFound: decimal` (`coinsFound`) and `FindsCollected: int` (`findsCollected`) |
| `SaveData` | Adds `[JsonProperty("finds")] public FindsSave Finds` |
| `SaveMigrations` | `CurrentSchemaVersion` 3; `MigrationV2ToV3` adds an empty `finds` with `nextId` 1 and `coinsFound` 0 and `findsCollected` 0 to `lifetime` |
| `SaveJson` | Writes and reads `finds` after `lifetime`, and `coinsFound` and `findsCollected` at the end of `lifetime`; each is required, as every other field is |
| `SaveValidator` | Repairs finds and never rejects a save for them, because a room's layout may drop the zone a find came from: progress that is negative or not finite becomes 0; a find with an unknown kind, a zone not in the level, a coordinate that is not finite, an id below 1 or an id seen before is dropped; `nextId` rises above every id kept; missing finds become none; negative `coinsFound` and `findsCollected` become 0. Each repair adds a line to the fix log |
| `ConfigValidator` | `HairPerRoll`, `FirstCoinHair`, `PopSeconds` and `MagnetMeters` finite and above 0; each chance in `[0, 1]` and their sum at most 1; values above 0 and multiples of 0.01 |
| `TestDefinitions` | `Finds()` is `(50, 0.04, 0.01, 1m, 10m, 30, 0.9, 1.5)`; `Game()` holds it |

### 4.2 FIND-1, Golden.Config

```csharp
// Scripts/Config/FindsConfig.cs
[CreateAssetMenu(menuName = "Golden/Finds Config")]
public sealed class FindsConfig : ScriptableObject
{
    [SerializeField] private float hairPerRoll = 50f;
    [SerializeField] private float coinChance = 0.04f;
    [SerializeField] private float bundleChance = 0.01f;
    [SerializeField] private float coinValue = 1f;
    [SerializeField] private float bundleValue = 10f;
    [SerializeField] private float firstCoinHair = 30f;
    [SerializeField] private float popSeconds = 0.9f;
    [SerializeField] private float magnetMeters = 1.5f;
    public FindsDefinition ToDefinition();
}
```

`BalanceProfile` adds `[SerializeField] private FindsConfig? finds`; a missing one is a `ConfigProblem` at `<profile>.finds`. Values convert with the exact decimal of each float, values rounded down to 0.01.

### 4.3 FIND-2, Golden.Runtime and Golden.Presentation

```csharp
// Scripts/Runtime/Finds/FindSpawner.cs, namespace Golden.Runtime.Finds
public sealed class FindSpawner : MonoBehaviour, IGameRootConsumer
{
    public const float LandingSpreadDegrees = 30f;
    public const float LandingMarginMeters = 0.6f;
    [SerializeField] private HairZoneRegistry? zones;
    [SerializeField] private Transform? player;
    [SerializeField] private FindVisual? coinPrefab;
    [SerializeField] private FindVisual? bundlePrefab;
    public IReadOnlyDictionary<int, FindVisual> Visuals { get; }
}

// Scripts/Runtime/Finds/FindPickup.cs
public sealed class FindPickup : MonoBehaviour, IGameRootConsumer
{
    [SerializeField] private FindSpawner? spawner;
    [SerializeField] private PlayerInputReader? input;
}

// Scripts/Runtime/Finds/FindVisual.cs
public sealed class FindVisual : MonoBehaviour
{
    public int Id { get; }
    public FindKind Kind { get; }
    public bool Pickable { get; }
    public bool Flying { get; }
    internal void Pop(Vector3 launch, Vector3 rest, float popSeconds);
    internal void Rest(Vector3 rest);
    internal void Fly(Transform target, Action arrived);
}

// Scripts/Presentation/Finds/FindAmountText.cs, namespace Golden.Presentation.Finds
public sealed class FindAmountText : MonoBehaviour, IGameRootConsumer { }
```

`FindVisual` holds the motion of rules 3.6.1 and 3.6.2, because pickup reads where the find is. `AudioCueId` appends `FIND_POP` and `FIND_PICKUP`; `AudioCueRouter` plays them on `FindSpawned` and `FindCollected`.

## 5. Configuration

| Asset | Field | Type | Value |
|---|---|---|---|
| `Config/Playground/PlaygroundFinds.asset` (`FindsConfig`, shared by `PlaygroundBalance` and `HouseBalance`) | `hairPerRoll` | `float` | 50 hair |
| | `coinChance` | `float` | 0.04 |
| | `bundleChance` | `float` | 0.01 |
| | `coinValue` | `float` | 1 coin |
| | `bundleValue` | `float` | 10 coins |
| | `firstCoinHair` | `float` | 30 hair |
| | `popSeconds` | `float` | 0.9 s |
| | `magnetMeters` | `float` | 1.5 m |

## 6. Unity Components

| Component | Assembly | File | Does |
|---|---|---|---|
| `FindSpawner` | `Golden.Runtime` | `Scripts/Runtime/Finds/FindSpawner.cs` | On `Bind`, shows every pending find at rest at its position; on `FindSpawned`, lands it (section 3.4), calls `Finds.Land`, and pops a visual; on `FindCollected`, destroys the visual |
| `FindPickup` | `Golden.Runtime` | `Scripts/Runtime/Finds/FindPickup.cs` | Reads the player's position, `Paused` and `HasUiOwner`; starts flights and calls `Finds.Collect` (section 3.5) |
| `FindVisual` | `Golden.Runtime` | `Scripts/Runtime/Finds/FindVisual.cs` | Moves its own transform through the pop, rest and flight |
| `FindAmountText` | `Golden.Presentation` | `Scripts/Presentation/Finds/FindAmountText.cs` | On `FindCollected`, shows the rising amount of rule 3.6.3 |

The root `Finds` in `Playground.unity` and `House.unity` holds `FindSpawner`, `FindPickup` and `FindAmountText`, and `GameRoot.consumers` lists it after `HairZoneRegistry`. The prefabs are `Assets/Prefabs/Finds/Coin.prefab` and `CoinBundle.prefab`, each a `FindVisual` with the model child.

## 7. Playground

1. The playground and the house get the `Finds` root of section 6.
2. The developer panel's group `Finds` holds `Pop a coin` and `Pop a coin bundle`, which call `DevSpawn` at the level zone whose center is nearest the player and holds hair, and `Collect every find`, which calls `Collect` on each pending find.

## 8. Tests

| Tier | Class | Cases |
|---|---|---|
| Unit (EditMode) | `FindRollTests` | 49 hair rolls nothing and 50 rolls once; 120 hair in one call rolls twice and keeps 20; below 0.01 gives a bundle, below 0.05 a coin, at 0.05 nothing; 0, negative, NaN and infinite amounts do nothing; `DevClear` and boss hair never roll; a tool's use and a black hole both roll |
| Unit (EditMode) | `FirstCoinTests` | A new game spawns one coin at 30 hair and never again; the first coin and a roll in the same call both spawn; a schema 2 save gets its first coin after 30 more hair |
| Unit (EditMode) | `FindCollectTests` | Collecting a coin adds 1 and a bundle 10 to the balance, `CoinsEarned` and `CoinsFound`, and 1 to `FindsCollected`; publishes `FindCollected` then `BalanceChanged`; a second collect returns false; paused returns false; ids count up from 1; `Land` moves a pending find and ignores an unknown id; `DevSpawn` throws for an unknown zone |
| Unit (EditMode) | `FindsSaveTests` | Pending finds, progress, the first coin and the lifetime counts round-trip; schema 2 migrates to 3 with no finds and gets its first coin after 30 more hair; each repair of `SaveValidator`; the committed fixture `Fixtures/Saves/v3.json` is the serialized played state, and v1 and v2 both migrate to it |
| Unit (EditMode) | `FindsConfigTests` | The playground asset builds `TestDefinitions.Finds()`; each rejected case of `ConfigValidator`; a missing `finds` is a problem |
| Functional (PlayMode) | `FindPlayTests` | In the playground, 30 hair from a pile pops one coin that lands outside the pile's blocker, on the floor, between the pile and the player; walking within 1.5 m collects it and adds 1 coin; a find is not picked up during its pop; a pending find reloads where it landed; a find landing toward a wall stops before it |
| Functional (PlayMode) | `FindArtTests` | Both prefabs show their model, not the fallback; each model keeps its triangle and material budget; a coin rests with its bottom edge on the floor |

## 9. Legs

### FIND-1: The find rule

1. Requires: `ECO-1`, `SAVE-3`, `TOOL-5`, `BOSS-1`.
2. Build: section 4.1 and 4.2, rules 3.1 to 3.3, `PlaygroundFinds.asset` assigned to both balance profiles, the schema 3 fixture, and the earlier save tests moved to schema 3.
3. Tests: `FindRollTests`, `FirstCoinTests`, `FindCollectTests`, `FindsSaveTests`, `FindsConfigTests`.
4. Done when: every gate passes; `Golden.Core` coverage stays at 90% or more per file.
5. Playground check: None.

### FIND-2: Popping out and picking up

1. Requires: `FIND-1`, `SND-1`, `HUD-2`.
2. Build: section 4.3, rules 3.4 to 3.6 with the primitive fallbacks as the models, the two cues with placeholder clips, the `Finds` root in both builders, the developer commands of section 7.
3. Tests: `FindPlayTests`.
4. Done when: every gate passes.
5. Playground check: in a new game, the first pile's first 30 hair pop a coin that bounces onto the floor toward the player; walking near it pulls it in with a chime and a rising `+1`.

### FIND-3: Coin and bundle models

1. Requires: `FIND-2`, `ART-1`.
2. Build: `art-source/coin/build.py` and `art-source/coinbundle/build.py` per section 3.7, their FBX and materials under `Assets/Art/Models/Coin` and `Assets/Art/Models/CoinBundle`, the prefabs showing them.
3. Tests: `FindArtTests`.
4. Done when: every gate passes; preview renders of both models are shown to the owner.
5. Playground check: `Pop a coin` and `Pop a coin bundle` show the gold coin and the tied sack popping out and settling.

## Appendix: Implementation Progress

1. 2027-01-01, FIND-1: `FindSystem`, `Find`, `FindsState`, `FindsDefinition`, `FindKind`, `FindSpawned` and `FindCollected` in `Scripts/Core/Finds`; `CollectionSystem` and `BlackHoleSystem` report each level `Remove` to `Progress`, so `DevClear` and boss hair never roll. `EconomySystem.AddFound`, `LifetimeStats.CoinsFound` and `FindsCollected`. Save schema 3: `SaveJson` writes and reads `finds` and the two lifetime counts, `MigrationV2ToV3` adds them, and `SaveValidator` repairs finds instead of rejecting the save. `FindsConfig` and `Config/Playground/PlaygroundFinds.asset`, shared by both balance profiles. The save tests that named schema 2 moved to 3, with the new fixture `Fixtures/Saves/v3.json`. Batch verify: EditMode 1,085 of 1,085, coverage lowest 96.43%, PlayMode 512 of 512, build and smoke pass.
2. 2027-01-01, FIND-2: `FindSpawner`, `FindVisual` and `FindPickup` in `Scripts/Runtime/Finds`, `FindAmountText` in `Scripts/Presentation/Finds`, and `FindsBuilder` writing the `Finds` root and the fallback `Coin` and `CoinBundle` prefabs into both scenes. A landing stops before walls and furniture, then steps toward the player until it is clear of every other zone's hair target (rule 3.4.5, added in this leg after a kitchen landing hid a coin in the next heap). The `FIND_POP` and `FIND_PICKUP` placeholder cues, and the developer panel's Finds group: pop a coin, pop a bundle, collect every find. The scenario step `collectFinds` (spec 11) takes waiting finds, and every player run of a scenario, in `Phase1LoopPlayModeTests` and the smoke gate, seeds its random with 1 like the simulation run, so both meet the same finds; the loop's balances rise by the first coin. `FindPlayTests` covers the first coin's landing, the pickup, no pickup while popping, a pending find shown where it landed, and a landing stopped by a wall.
