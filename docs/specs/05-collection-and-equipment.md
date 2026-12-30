# Collection and Equipment

Status: Draft, 2026-12-30.

Builds tools and the collection rule. Every tool combines a targeting mode (`TARGETED`: one zone under the crosshair; `AREA`: every zone in a sphere) with an activation mode (`CLICK`: one use per press with a cooldown; `HOLD`: continuous while held). Collection moves hair from zones into the container in one call, never more than exists or fits. The playground has one tool per combination: tweezers, broom, handheld vacuum and backpack vacuum.

## 1. Dependencies

| Leg | Provides | Used as |
|---|---|---|
| `ARC-1` | `EquipmentId`, `Catalog<TId, TItem>`, `GameDefinition`, `LevelDefinition`, `GameState`, `GameSession` (`Paused`, `Tick` order), `IGameEvents`, `StatSheet.Effective(StatId, double)`, `StatId.COLLECTION_RATE`, `COLLECTION_RANGE`, `COLLECTION_RADIUS`, `LifetimeStats.HairCollected`, `ConfigValidator`, `IGameRootConsumer`, `TestDefinitions` | Extended per `docs/specs/01-architecture-and-data-model.md` section 3.8 |
| `ARC-2` | `BalanceProfile`, `LevelConfig`, `DefinitionBuilder` | Equipment assets and the starting tool |
| `HAIR-1` | `HairWorld.Remove(ZoneId, double): double`, `HairWorld.Remaining(ZoneId)`, `HairWorld.ZonesIntersecting(Vector3, double, List<ZoneId>)`, `HairZoneDefinition.Center` | Removing hair |
| `CTR-1` | `ContainerSystem.SpaceHair`, `ContainerSystem.Add(double): double` | Filling the container |
| `PLR-1` | `PlayerInputReader.Input.Gameplay` (`UsePrimary`, `EquipSlot1` to `EquipSlot8`, `EquipNext`, `EquipPrevious`), `HasUiOwner`, `PlayerLook.ViewCamera` | Shell input |
| `HAIR-2` | `HairZoneRegistry.TryGetZone(Collider, out ZoneId)`, `GameRoot.ZoneRegistry` | Targeting |
| `HAIR-3` | `Hair.mat` | Strand and particle material |
| `HUD-1` | `HudController.SetCrosshair(bool filled, float cooldownFraction)`, `HudController.ShowMessage(string)` | Crosshair and messages |
| `PLR-3` | `GameText` in `Golden.Runtime.Text` | Message text |

## 2. Scope

1. `COL-1`: equipment definitions, the loadout, equipment config and the four tool assets.
2. `COL-2`: `CollectionSystem`.
3. `COL-3`: `CollectionDriver` and `EquipmentSwitcher`.
4. `COL-4`: `HeldToolView`, `CollectionEffects`, `ToolVisualCatalog`.
5. Out of scope: purchases (`docs/specs/08-pantry-and-upgrades.md`), collection sounds (`docs/specs/12-audio-feedback.md`), Phase 2 tools and secondary use.

## 3. Rules

### 3.1 Loadout

1. The loadout is the set of owned tools and the one equipped tool. The equipped tool is always owned. A new game owns and equips the level's starting tool.
2. `Equip(id)` returns `NOT_OWNED` for an unowned tool and `ALREADY_EQUIPPED` for the equipped one, changing nothing. Otherwise it equips the tool, raises `EquippedChanged`, publishes `EquipmentEquipped`, and returns `EQUIPPED`.
3. `Grant(id)` throws `KeyNotFoundException` for an id missing from the catalog. Otherwise it adds the tool to owned when absent, then equips it as in rule 2.
4. `EquipSlot(n)` equips the owned tool whose tier is `n`, and returns `NOT_OWNED` when none is.
5. `EquipNext()` and `EquipPrevious()` equip the next or previous owned tool in tier order, wrapping around. With one owned tool they return `ALREADY_EQUIPPED`.

### 3.2 Effective Values

For the equipped tool, through `StatSheet.Effective`:

| Value | Base | Stat |
|---|---|---|
| `EffectiveAmountPerUse` | `BaseAmountPerUse` | `COLLECTION_RATE` |
| `EffectiveRatePerSecond` | `BaseRatePerSecond` | `COLLECTION_RATE` |
| `EffectiveRangeMeters` | `BaseRangeMeters` | `COLLECTION_RANGE` |
| `EffectiveRadiusMeters` | `BaseRadiusMeters` | `COLLECTION_RADIUS` |

`CooldownSeconds` has no stat.

### 3.3 Collection Rule

`Collect(request)` evaluates in this order and returns at the first outcome:

1. `request.Kind` is `USE` for a `CLICK` tool and `HOLD_FRAME` for a `HOLD` tool; a mismatch throws `ArgumentException`. A `HOLD_FRAME` with a negative, NaN or infinite `DeltaSeconds` throws `ArgumentOutOfRangeException`.
2. Session paused: `PAUSED`.
3. A `USE` while the cooldown remaining is above 0: `COOLING_DOWN`.
4. Candidate zones:
   1. `TARGETED`: no `TargetZone` gives `NO_TARGET`; `HitDistanceMeters` above `EffectiveRangeMeters` gives `OUT_OF_RANGE`; otherwise the target zone alone.
   2. `AREA`: `ZonesIntersecting(AreaCenter, EffectiveRadiusMeters)`.
5. Available hair is the sum of remaining hair in the candidates. 0 gives `NO_TARGET`.
6. Container space 0 gives `CONTAINER_FULL`.
7. Requested hair is `EffectiveAmountPerUse` for `USE` and `EffectiveRatePerSecond x DeltaSeconds` for `HOLD_FRAME`. Actual hair is `min(requested, available, space)`.
8. Actual hair is split across the candidates in proportion to each one's remaining hair, and each share is removed with `HairWorld.Remove`. The sum of the amounts `Remove` returned is added with `ContainerSystem.Add`. Zones and container always change by the same total.
9. `Lifetime.HairCollected` increases by that sum. A `USE` sets the cooldown remaining to `CooldownSeconds` and publishes `ToolUsed`. The outcome is `COLLECTED`.
10. The candidates with a share above 0 become `LastTouchedZones`, kept until the next call.

### 3.4 Hold State, Denials and Cooldown

1. `IsCollecting` turns true on a `COLLECTED` `HOLD_FRAME`, publishing `CollectingChanged(tool, true)`. It turns false on any other `HOLD_FRAME` outcome, on `EndHold()`, and on `Loadout.EquippedChanged`, publishing `CollectingChanged(tool, false)`.
2. `CollectionDenied(tool, outcome)` is published for a `USE` returning `CONTAINER_FULL` or `COOLING_DOWN`, and for a `CONTAINER_FULL` `HOLD_FRAME` that is the first since `EndHold()` or since the system was created.
3. `Tick(dt)` lowers the cooldown remaining by `dt`, to a minimum of 0. `Loadout.EquippedChanged` sets it to 0. Cooldowns are not saved.
4. `CooldownFraction` is `remaining / CooldownSeconds`, and 0 for a tool whose `CooldownSeconds` is 0.

### 3.5 Shell

1. Each frame, when the session is not paused and the input reader has no UI owner, `CollectionDriver` casts one ray from `ViewCamera` along its forward axis, 50 m long, against layers `Hair`, `Environment` and `Station`, ignoring triggers.
2. Targeted request data: when the hit collider maps to a zone through `TryGetZone`, `TargetZone` is that zone and `HitDistanceMeters` the hit distance; otherwise `TargetZone` is null.
3. Area request data: `AreaCenter` is the hit point when there is a hit within `EffectiveRangeMeters`, and otherwise the camera position plus forward times `EffectiveRangeMeters`.
4. `CLICK` tool: `UsePrimary` pressed this frame sends one `USE`. `HOLD` tool: `UsePrimary` held sends one `HOLD_FRAME` with `Time.deltaTime`; release, pause, a UI owner or an equip change calls `EndHold()`.
5. The crosshair is set every frame: filled when a `TARGETED` tool has a target zone within range with remaining hair above 0, or when an `AREA` tool's sphere intersects a zone with hair; hollow otherwise. The cooldown fraction is `CooldownFraction`.
6. A `CONTAINER_FULL` result from a `USE`, or from the first `HOLD_FRAME` of a press, calls `ShowMessage(GameText.ContainerFull)`, at most once per 3 s. `COL-3` adds `public const string ContainerFull = "Container full. Empty it at the bin.";` to `GameText`.
7. `EquipmentSwitcher` calls `EquipSlot(n)` when `EquipSlotN` is pressed this frame, `EquipNext()` on `EquipNext` and `EquipPrevious()` on `EquipPrevious`, only when not paused and with no UI owner.

### 3.6 Placeholder Presentation

1. `HeldToolView` sits under `CameraPivot` at local (0.35, -0.3, 0.6) and shows one model for the equipped tool, chosen through `ToolVisualCatalog`. Models are primitives without colliders, built when first shown and reused. `ModelTip` is a child transform at the model's front end.

   | Kind | Model |
   |---|---|
   | `TWEEZERS` | Two gray cylinders 0.01 m wide and 0.18 m long, 0.01 m apart, pointing forward |
   | `BROOM` | A brown cylinder 0.03 m wide and 0.9 m long, angled 30 degrees down, with a yellow box head 0.25 by 0.04 by 0.08 m |
   | `HANDHELD_VACUUM` | A gray box 0.12 by 0.12 by 0.25 m with a dark cylinder nozzle 0.04 m wide and 0.2 m long |
   | `BACKPACK_VACUUM` | A dark cylinder nozzle 0.08 m wide and 0.5 m long |
   | Id missing from the catalog | A gray cube 0.1 m |

2. `ToolUsed` with a `TWEEZERS` model: the model moves 0.05 m forward and back over 0.12 s, and one golden strand (a cylinder 0.005 m wide, `Hair.mat`) travels from the top of each zone in `LastTouchedZones` (its center plus 0.3 m in y) to `ModelTip` over 0.25 s, then hides.
3. `ToolUsed` with a `BROOM` model: the model rotates from -40 to 40 degrees around the camera's up axis and back over 0.3 s, and a 20-particle golden burst plays at the top of each touched zone.
4. `CollectingChanged` true with a `HANDHELD_VACUUM` model: a golden particle stream (60 per second, 0.4 s lifetime) flows from the top of the first touched zone toward `ModelTip`, and the model jitters by up to 0.005 m each frame, until `CollectingChanged` false.
5. `CollectingChanged` true with a `BACKPACK_VACUUM` model: the same stream from every zone in `LastTouchedZones`, refreshed each frame, until `CollectingChanged` false.
6. Particle systems come from a pool of 8 per effect kind, each capped at 200 particles, using `Hair.mat`.
7. Visuals follow events and `CollectionSystem.LastTouchedZones` only. They never read input.

## 4. Types

### 4.1 COL-1, Golden.Core

```csharp
// Scripts/Core/Equipment/Targeting.cs, Activation.cs, namespace Golden.Core.Equipment
public enum Targeting { TARGETED, AREA }
public enum Activation { CLICK, HOLD }

// Scripts/Core/Equipment/EquipmentDefinition.cs
public sealed record EquipmentDefinition(
    EquipmentId Id, string DisplayName, string Description, int Tier,
    Targeting Targeting, Activation Activation,
    double BaseAmountPerUse, double BaseRatePerSecond,
    double BaseRangeMeters, double BaseRadiusMeters, double CooldownSeconds);

// Scripts/Core/Equipment/LoadoutState.cs
public sealed class LoadoutState
{
    public IReadOnlyCollection<EquipmentId> Owned { get; }
    public EquipmentId Equipped { get; internal set; }
}

// Scripts/Core/Equipment/EquipResult.cs
public enum EquipResult { EQUIPPED, ALREADY_EQUIPPED, NOT_OWNED }

// Scripts/Core/Equipment/Loadout.cs
public sealed class Loadout
{
    public Loadout(GameDefinition definition, GameState state, IGameEvents events);
    public EquipmentDefinition Equipped { get; }
    public IReadOnlyList<EquipmentDefinition> OwnedInTierOrder { get; }
    public bool Owns(EquipmentId id);
    public EquipResult Equip(EquipmentId id);
    public void Grant(EquipmentId id);
    public EquipResult EquipSlot(int tier);
    public EquipResult EquipNext();
    public EquipResult EquipPrevious();
    public event Action? EquippedChanged;
}

// Scripts/Core/Equipment/EquipmentEquipped.cs
public sealed record EquipmentEquipped(EquipmentId EquipmentId);
```

| Type | Change |
|---|---|
| `LevelDefinition` | Appends `EquipmentId StartingEquipmentId` |
| `GameDefinition` | Appends `Catalog<EquipmentId, EquipmentDefinition> Equipment` |
| `GameState` | Adds `public LoadoutState Loadout`; `CreateNew` owns and equips the starting tool |
| `GameSession` | Adds `public Loadout Loadout` |
| `TestDefinitions` | `Tweezers()`, `Broom()`, `HandheldVacuum()`, `BackpackVacuum()` with the values of section 5; `Game()` holds all four; `Level()` starts with `tweezers` |
| `ConfigValidator` | Tier 1 to 8; display name not empty; range above 0; `CLICK` needs amount per use and cooldown above 0; `HOLD` needs rate above 0; `AREA` needs radius above 0; starting tool in the catalog |

### 4.2 COL-1, Golden.Config

```csharp
// Scripts/Config/EquipmentConfig.cs
[CreateAssetMenu(menuName = "Golden/Equipment Config")]
public sealed class EquipmentConfig : ScriptableObject
{
    [SerializeField] private string equipmentId = "";
    [SerializeField] private string displayName = "";
    [SerializeField, TextArea] private string description = "";
    [SerializeField] private int tier;
    [SerializeField] private Targeting targeting;
    [SerializeField] private Activation activation;
    [SerializeField] private float amountPerUse;
    [SerializeField] private float ratePerSecond;
    [SerializeField] private float range;
    [SerializeField] private float radius;
    [SerializeField] private float cooldown;
    public EquipmentDefinition ToDefinition();
}
```

`BalanceProfile` adds `[SerializeField] private EquipmentConfig[] equipment`. `LevelConfig` adds `[SerializeField] private EquipmentConfig? startingEquipment`.

### 4.3 COL-2, Golden.Core

```csharp
// Scripts/Core/Collection/RequestKind.cs, CollectionOutcome.cs, namespace Golden.Core.Collection
public enum RequestKind { USE, HOLD_FRAME }
public enum CollectionOutcome { COLLECTED, NO_TARGET, OUT_OF_RANGE, CONTAINER_FULL, COOLING_DOWN, PAUSED }

// Scripts/Core/Collection/CollectionRequest.cs
public readonly record struct CollectionRequest(
    RequestKind Kind, double DeltaSeconds, ZoneId? TargetZone, double HitDistanceMeters, Vector3 AreaCenter);

// Scripts/Core/Collection/CollectionResult.cs
public readonly record struct CollectionResult(CollectionOutcome Outcome, double CollectedHair);

// Scripts/Core/Collection/CollectionSystem.cs
public sealed class CollectionSystem
{
    public CollectionSystem(GameState state, HairWorld hair, ContainerSystem container, Loadout loadout,
                            StatSheet stats, IGameEvents events, Func<bool> isPaused);
    public CollectionResult Collect(in CollectionRequest request);
    public void EndHold();
    public void Tick(double deltaSeconds);
    public bool IsCollecting { get; }
    public double CooldownRemainingSeconds { get; }
    public double CooldownFraction { get; }
    public IReadOnlyList<ZoneId> LastTouchedZones { get; }
    public double EffectiveAmountPerUse { get; }
    public double EffectiveRatePerSecond { get; }
    public double EffectiveRangeMeters { get; }
    public double EffectiveRadiusMeters { get; }
}

// Scripts/Core/Collection/ToolUsed.cs, CollectingChanged.cs, CollectionDenied.cs
public sealed record ToolUsed(EquipmentId EquipmentId, double CollectedHair);
public sealed record CollectingChanged(EquipmentId EquipmentId, bool IsCollecting);
public sealed record CollectionDenied(EquipmentId EquipmentId, CollectionOutcome Outcome);
```

`GameSession` adds `public CollectionSystem Collection`, constructed with `() => Paused`, and its `Tick` calls `Collection.Tick(deltaSeconds)` after adding playtime.

### 4.4 COL-3, Golden.Runtime

```csharp
// Scripts/Runtime/Collection/CollectionDriver.cs, namespace Golden.Runtime.Collection
public sealed class CollectionDriver : MonoBehaviour, IGameRootConsumer
{
    [SerializeField] private PlayerInputReader? input;
    [SerializeField] private PlayerLook? look;
    [SerializeField] private HudController? hud;
    [SerializeField] private GameRoot? root;
    public CollectionResult LastResult { get; }
}

// Scripts/Runtime/Collection/EquipmentSwitcher.cs
public sealed class EquipmentSwitcher : MonoBehaviour, IGameRootConsumer
{
    [SerializeField] private PlayerInputReader? input;
}
```

### 4.5 COL-4, Golden.Presentation

```csharp
// Scripts/Presentation/Equipment/ToolModelKind.cs, namespace Golden.Presentation.Equipment
public enum ToolModelKind { TWEEZERS, BROOM, HANDHELD_VACUUM, BACKPACK_VACUUM }

// Scripts/Presentation/Equipment/ToolVisualEntry.cs
[Serializable] public sealed class ToolVisualEntry { public string equipmentId = ""; public ToolModelKind kind; }

// Scripts/Presentation/Equipment/ToolVisualCatalog.cs
[CreateAssetMenu(menuName = "Golden/Tool Visual Catalog")]
public sealed class ToolVisualCatalog : ScriptableObject
{
    [SerializeField] private ToolVisualEntry[] entries = Array.Empty<ToolVisualEntry>();
    public bool TryGetKind(EquipmentId id, out ToolModelKind kind);
}

// Scripts/Presentation/Equipment/HeldToolView.cs
public sealed class HeldToolView : MonoBehaviour, IGameRootConsumer
{
    [SerializeField] private ToolVisualCatalog? catalog;
    public Transform? ModelTip { get; }
}

// Scripts/Presentation/Equipment/CollectionEffects.cs
public sealed class CollectionEffects : MonoBehaviour, IGameRootConsumer
{
    [SerializeField] private HeldToolView? tool;
    [SerializeField] private Material? hairMaterial;
    public int ActiveEffectCount { get; }
}
```

## 5. Configuration

Equipment assets in `Assets/Config/Catalog/Equipment/`, all listed in `PlaygroundBalance.equipment`:

| Asset | `equipmentId` | `displayName` | Tier | Targeting | Activation | Amount per use | Rate per second | Range | Radius | Cooldown |
|---|---|---|---|---|---|---|---|---|---|---|
| `Tweezers` | `tweezers` | `Tweezers` | 1 | `TARGETED` | `CLICK` | 2 | 0 | 1.5 m | 0 | 0.25 s |
| `Broom` | `broom` | `Broom` | 2 | `AREA` | `CLICK` | 6 | 0 | 2.0 m | 1.2 m | 0.6 s |
| `HandheldVacuum` | `handheld-vacuum` | `Handheld Vacuum` | 3 | `TARGETED` | `HOLD` | 0 | 30 | 2.5 m | 0 | 0 |
| `BackpackVacuum` | `backpack-vacuum` | `Backpack Vacuum` | 5 | `AREA` | `HOLD` | 0 | 60 | 3.0 m | 1.5 m | 0 |

Descriptions: Tweezers `Plucks a few hairs per click.`; Broom `Sweeps an area per swing.`; Handheld Vacuum `Pulls hair from one pile while held.`; Backpack Vacuum `Pulls hair from every pile in reach while held.`

`PlaygroundLevel.startingEquipment` is `Tweezers`. `Assets/Art/Placeholder/ToolVisuals.asset` maps `tweezers`, `broom`, `handheld-vacuum` and `backpack-vacuum` to the four kinds.

## 6. Unity Components

| Component | Assembly | File | Does |
|---|---|---|---|
| `CollectionDriver` | `Golden.Runtime` | `Scripts/Runtime/Collection/CollectionDriver.cs` | Rules 3.5.1 to 3.5.6 |
| `EquipmentSwitcher` | `Golden.Runtime` | `Scripts/Runtime/Collection/EquipmentSwitcher.cs` | Rule 3.5.7 |
| `HeldToolView` | `Golden.Presentation` | `Scripts/Presentation/Equipment/HeldToolView.cs` | Rule 3.6.1 and the model motions of 3.6.2 to 3.6.4 |
| `CollectionEffects` | `Golden.Presentation` | `Scripts/Presentation/Equipment/CollectionEffects.cs` | Strands and particles of rules 3.6.2 to 3.6.7 |

`CollectionDriver` and `EquipmentSwitcher` sit on the `Player` prefab root; `HeldToolView` and `CollectionEffects` on a `HeldTool` child of `CameraPivot`. All four are appended to `consumers`.

## 7. Playground

No new objects. The player starts with tweezers inside the ring of `docs/specs/04-hair-world.md` section 7.

## 8. Tests

| Tier | Class | Cases |
|---|---|---|
| Unit (EditMode) | `LoadoutTests` | A new game owns and equips tweezers; `Equip` of an unowned and of the equipped tool; `Grant` adds, equips, raises `EquippedChanged`, publishes `EquipmentEquipped`, and throws for an unknown id; `EquipSlot` by tier; next and previous wrap in tier order; one owned tool returns `ALREADY_EQUIPPED` |
| Unit (EditMode) | `EquipmentValidatorTests` | Each `ConfigValidator` rule of section 4.1 |
| Unit (EditMode) | `EquipmentConfigTests` (Config) | `ToDefinition` values; a duplicate id is reported; a missing `startingEquipment` is reported |
| Unit (EditMode) | `CollectionClickTests` | A tweezers `USE` on a 120 zone collects 2 and starts a 0.25 s cooldown; a `USE` during cooldown is `COOLING_DOWN` and publishes `CollectionDenied`; `Tick(0.25)` clears it; equipping clears it; `ToolUsed` per success; a `HOLD_FRAME` for tweezers throws |
| Unit (EditMode) | `CollectionHoldTests` | A handheld vacuum `HOLD_FRAME` of 0.1 s collects 3; `CollectingChanged` true once, then false on `EndHold`, on a failed frame and on equip; a negative delta throws |
| Unit (EditMode) | `CollectionTargetingTests` | `NO_TARGET` with no zone; `OUT_OF_RANGE` at 1.6 m and `COLLECTED` at 1.5 m for tweezers; an area use over a 100 and a 300 zone takes one quarter from the first; an area with no zone is `NO_TARGET`; an emptied target is `NO_TARGET` |
| Unit (EditMode) | `CollectionInvariantTests` | Over 1,000 requests from `SeededRandom(7)` mixing tools, deltas up to 1 s, stat sources up to +500%, and full containers: hair removed equals container gain, no zone goes below 0, the container never exceeds capacity |
| Unit (EditMode) | `CollectionStatTests` | +25% `COLLECTION_RATE` gives 2.5 per pluck and 37.5 per second; +20% `COLLECTION_RANGE` puts 1.75 m in range for tweezers; paused gives `PAUSED` |
| Functional (PlayMode) | `CollectionDriverTests` | From spawn, looking at `pg-ring-04`, 5 clicks 0.3 s apart add 10 to the container; 5 clicks within 0.2 s add 2; with the handheld vacuum granted, holding for 1 s adds 30 within 1; the crosshair is filled on the pile and hollow on a wall; repeated clicks with a full container show the message once in 3 s |
| Functional (PlayMode) | `EquipmentSwitcherTests` | After granting all tools, keys 1, 2, 3 and 5 equip by tier; key 4 does nothing; the wheel cycles in tier order |
| Functional (PlayMode) | `CollectionEffectsTests` | A tweezers click shows one strand; a held vacuum keeps a stream active until release; with every `Golden.Presentation` component disabled, collection still works |

## 9. Legs

### COL-1: Equipment and loadout

1. Requires: HAIR-1.
2. Build: sections 4.1 and 4.2; the four equipment assets; `PlaygroundBalance.equipment`; `PlaygroundLevel.startingEquipment`.
3. Tests: `LoadoutTests`, `EquipmentValidatorTests`, `EquipmentConfigTests`.
4. Done when: `node scripts/unity.mjs verify` passes.
5. Playground check: None.

### COL-2: Collection rule

1. Requires: COL-1, CTR-1.
2. Build: section 4.3 following rules 3.2 to 3.4.
3. Tests: `CollectionClickTests`, `CollectionHoldTests`, `CollectionTargetingTests`, `CollectionInvariantTests`, `CollectionStatTests`.
4. Done when: `node scripts/unity.mjs verify` passes.
5. Playground check: None.

### COL-3: Using tools

1. Requires: COL-2, HAIR-2, HUD-1.
2. Build: section 4.4 following rule 3.5; both components on the `Player` prefab and in `consumers`.
3. Tests: `CollectionDriverTests`, `EquipmentSwitcherTests`.
4. Done when: `node scripts/unity.mjs verify` passes.
5. Playground check: Click `pg-ring-04` with tweezers and watch the HUD container count rise by 2 per pluck. Open F1, run Equipment > Grant all tools, press 3, hold the mouse on a pile, and watch it drain.

### COL-4: Tool visuals

1. Requires: COL-3, HAIR-3.
2. Build: section 4.5 following rule 3.6; `ToolVisuals.asset`; the `HeldTool` child.
3. Tests: `CollectionEffectsTests`.
4. Done when: `node scripts/unity.mjs verify` passes.
5. Playground check: Each tool shows its model; plucks throw strands, the broom swings and puffs, the vacuums stream hair.

## Appendix: Implementation Progress

None yet.
