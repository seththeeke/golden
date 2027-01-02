# Collection and Equipment

Status: Draft, 2026-12-30.

Builds tools and the collection rule. Every tool combines a targeting mode (`TARGETED`: one zone under the crosshair; `AREA`: every zone in a sphere) with an activation mode (`CLICK`: one use per press with a cooldown; `HOLD`: continuous while held). Collection moves hair from zones into the container in one call, never more than exists or fits. The player sees placeholder first-person hands holding the equipped tool. The playground starts with tweezers alone, which pinch on each click. `COL-6` adds the lint roller, the tier 2 area tool sold in the pantry, and switching between tools; `COL-5` adds the handheld and backpack vacuums. `COL-7` adds Mjolnir, a development tool that clears a whole pile in one click, sold only by the development market of `docs/specs/08-pantry-and-upgrades.md` rule 3.4.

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
| `HUD-1` | `GameText` in `Golden.Runtime.Text` | Message text |

## 2. Scope

1. `COL-1`: equipment definitions, the loadout, equipment config and the `Tweezers` asset.
2. `COL-2`: `CollectionSystem`.
3. `COL-3`: `CollectionDriver`.
4. `COL-4`: `HeldToolView` with the hands and the tweezers model, `CollectionEffects` strands, `ToolVisualCatalog`.
5. `COL-6`: the `LintRoller` asset, its model and roll, and `EquipmentSwitcher`.
6. `COL-5`: the `HandheldVacuum` and `BackpackVacuum` assets and their models and effects.
7. `COL-7`: zone-clearing tools, the `Mjolnir` asset and its hammer model.
8. Out of scope: purchases (`docs/specs/08-pantry-and-upgrades.md`), collection sounds (`docs/specs/12-audio-feedback.md`), Phase 2 tools and secondary use.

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
   2. `AREA`: `ZonesIntersecting(AreaCenter, EffectiveRadiusMeters)`, and the `TargetZone` when it is set and `HitDistanceMeters` is at most `EffectiveRangeMeters`, once, however far the heap's center lies from the sphere (revised 2027-01-01, so a tall heap aimed at high up is collected).
5. Available hair is the sum of remaining hair in the candidates. 0 gives `NO_TARGET`.
6. Container space 0 gives `CONTAINER_FULL`.
7. Requested hair is `EffectiveAmountPerUse` for `USE` and `EffectiveRatePerSecond x DeltaSeconds` for `HOLD_FRAME`. Actual hair is `min(requested, available, space)`.
8. Actual hair is split across the candidates in proportion to each one's remaining hair, and each share is removed with `HairWorld.Remove`. The sum of the amounts `Remove` returned is added with `ContainerSystem.Add`. Zones and container always change by the same total.
9. `Lifetime.HairCollected` increases by that sum. A `USE` sets the cooldown remaining to `CooldownSeconds` and publishes `ToolUsed`. The outcome is `COLLECTED`.
10. Every request that is not `PAUSED` publishes `ToolActivated` before it is evaluated: each `USE`, and the first `HOLD_FRAME` of a press. `EndHold()` and an equip change start a new press. A tool always performs its motion when used; it collects only when the crosshair is filled.
11. The candidates with a share above 0 become `LastTouchedZones`, kept until the next call.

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
5. The crosshair is set every frame: filled when a `TARGETED` tool has a target zone within range with remaining hair above 0, or when an `AREA` tool's sphere intersects a zone with hair or its target zone within range has hair; hollow otherwise. The cooldown fraction is `CooldownFraction`.
6. A `CONTAINER_FULL` result from a `USE`, or from the first `HOLD_FRAME` of a press, calls `ShowMessage(GameText.ContainerFull)`, at most once per 3 s. `COL-3` adds `public const string ContainerFull = "Container full. Empty it at the bin.";` to `GameText`.
7. `EquipmentSwitcher` calls `EquipSlot(n)` when `EquipSlotN` is pressed this frame, `EquipNext()` on `EquipNext` and `EquipPrevious()` on `EquipPrevious`, only when not paused and with no UI owner.

### 3.6 Placeholder Presentation

1. `HeldToolView` sits on a `HeldTool` child of `CameraPivot` at local (0.28, -0.3, 0.5). It always shows two hands, and in the right hand one model for the equipped tool, chosen through `ToolVisualCatalog`. Every part is built in `Awake` and reused, and has no collider. `ModelTip` is a child transform at the model's front end.
2. The hands are the Blender model `Hands` of `docs/specs/25-art-pipeline.md` section 4.1, under a `Hands` child of `HeldTool`.

3. Models, under a `Model` child of `HeldTool`:

   | Kind | Model |
   |---|---|
   | `TWEEZERS` | The Blender model `Tweezers` of `docs/specs/25-art-pipeline.md` section 4.2. The arm pivots `ArmLeft` and `ArmRight` sit at local (-0.006, 0.03, 0.02) and (0.006, 0.03, 0.02). Open, they are yawed 3 degrees outward; closed, 2.1 degrees inward, so the tips meet. `ModelTip` is at local (0, 0.03, 0.18). |
   | Id missing from the catalog | A gray cube 0.1 m with `Tool.mat` |

4. `ToolActivated` with a `TWEEZERS` model, when the arms are not already pinching: the arms close over 0.05 s, stay closed for 0.05 s and open over 0.08 s, and the `Model` moves 0.05 m forward and back over 0.12 s. `ToolUsed`: one golden strand (a cylinder 0.005 m wide, `Hair.mat`) travels from the top of each zone in `LastTouchedZones` (its center plus 0.3 m in y) to `ModelTip` over 0.25 s, then hides. Strands come from a pool of 8, built in `Awake`.
5. `Tool.mat` is URP Lit, base color `#B8B8B8`, metallic 0.8, smoothness 0.6, in `Assets/Art/Placeholder/`. The hands and tweezers materials are in `docs/specs/25-art-pipeline.md` section 5.
6. Visuals follow events and `CollectionSystem.LastTouchedZones` only. They never read input.
7. `COL-6` adds the `LINT_ROLLER` model under `Model/LintRoller`, every part a primitive without collider:

   | Part | Shape | Local position | Scale | Material |
   |---|---|---|---|---|
   | `Handle` | Cylinder rotated 90 degrees around x | (0, 0, 0.05) | (0.03, 0.06, 0.03) | `Tool.mat` |
   | `Arm` | Cube | (0, 0.04, 0.12) | (0.008, 0.08, 0.008) | `Tool.mat` |
   | `Drum` | Empty pivot | (0, 0.08, 0.15) | 1 | none |
   | `Drum/Roll` | Cylinder rotated 90 degrees around z | (0, 0, 0) | (0.06, 0.06, 0.06) | `Roller.mat` |

   `ModelTip` is the `Drum` pivot. `Roller.mat` is URP Lit, base color `#F4F1E8`, smoothness 0.1.

   1. `ToolActivated` with a `LINT_ROLLER` model, when it is not already rolling: the model tilts 12 degrees down and strokes 0.12 m forward over 0.15 s and back over 0.15 s, and the `Drum` turns around its local x by the stroke distance over the roll radius (0.03 m), so it rolls forward and back without sliding.
   2. `ToolUsed` with a `LINT_ROLLER` model: the strands fly to the drum, and the roll's base color moves 15% of the way from `#F4F1E8` to `#D9A441`, so hair visibly builds up on it. `HairDeposited` resets it to `#F4F1E8`.
   3. `HeldToolView` exposes `IsRolling`, `DrumAngleDegrees` and `RollerBuildup` (0 clean, 1 golden) for tests.
8. `COL-5` adds the models and effects of `HANDHELD_VACUUM` and `BACKPACK_VACUUM`:

   | Kind | Model |
   |---|---|
   | `HANDHELD_VACUUM` | A gray box 0.12 by 0.12 by 0.25 m with a dark cylinder nozzle 0.04 m wide and 0.2 m long |
   | `BACKPACK_VACUUM` | A dark cylinder nozzle 0.08 m wide and 0.5 m long |

   1. `CollectingChanged` true with a `HANDHELD_VACUUM` model: a golden particle stream (60 per second, 0.4 s lifetime) flows from the top of the first touched zone toward `ModelTip`, and the model jitters by up to 0.005 m each frame, until `CollectingChanged` false.
   2. `CollectingChanged` true with a `BACKPACK_VACUUM` model: the same stream from every zone in `LastTouchedZones`, refreshed each frame, until `CollectingChanged` false.
   3. Particle systems come from a pool of 8 per effect kind, each capped at 200 particles, using `Hair.mat`.
9. `COL-7` adds the `MJOLNIR` model under `Model/Mjolnir`, an original Norse war hammer built from primitives without collider, not a copy of any film's design. The root sits at local (0, 0, 0.06), pitched 15 degrees forward. Sizes are in meters:

   | Part | Shape | Material |
   |---|---|---|
   | `Grip` | A cylinder 0.026 wide and 0.14 long from y -0.05 to 0.09, wrapped by `Wrap1` to `Wrap5`, five leather turns 0.031 wide and 0.008 thick, 0.025 apart, leaning 8 degrees alternately | `Leather.mat` |
   | `Collar` | A cylinder 0.034 wide and 0.012 thick where the grip enters the head | `Bronze.mat` |
   | `Pommel`, `PommelCap` | Two squared blocks turned 45 degrees at the grip's foot, 0.036 and 0.024 across | `Bronze.mat` |
   | `StrapLeft`, `StrapRight`, `StrapBottom` | A wrist strap loop hanging 0.07 below the pommel: two strands leaning 18 degrees apart and a bar 0.044 wide joining them | `Leather.mat` |
   | `Head` | An empty pivot at y 0.14 holding an octagonal block 0.11 across and 0.18 long along z: `Core` and `CoreTall` crossed, with the four long edges chamfered by `Edge0` to `Edge3` | `Steel.mat` |
   | `FaceFront`, `FaceBack` and their `Bevel` plates | A square plate 0.08 across and a diamond plate over each end, a stepped and bevelled strike face | `Steel.mat` |
   | `BandFront`, `BandBack` | A raised octagonal ring 0.116 across and 0.014 wide 0.055 from each end, with two strands crossing it as an X on each side face | `Bronze.mat` |
   | `KnotRight`, `KnotLeft` | A diamond knot panel on each side face, crossed by two strands at 30 degrees, with a steel eye at its center | `Bronze.mat`, `Steel.mat` |

   `ModelTip` is at the front strike face's center, a child of `Head`. `Steel.mat` is the existing house material; `Leather.mat` is URP Lit `#5C3A21`, smoothness 0.1; `Bronze.mat` is URP Lit `#9C7A3C`, metallic 0.7, smoothness 0.5. A missing material falls back to `Tool.mat`.

   1. `ToolActivated` with a `MJOLNIR` model, when it is not already swinging: the hammer pitches 50 degrees further down over 0.08 s and back over 0.2 s, eased.
   2. `HeldToolView` exposes `IsSwinging` for tests.

### 3.7 Zone-Clearing Tools

1. A tool with `ClearsZone` evaluates rule 3.3 steps 1 to 5 unchanged: kind, pause, cooldown, candidates and available hair. Then, in place of steps 6 to 9, it removes every candidate's remaining hair with `HairWorld.Remove` and discards it: the container is not checked and does not change, `Lifetime.HairCollected` does not change, no coins are earned, and the cooldown is not started. It publishes `ToolUsed(tool, cleared)`, the candidates become `LastTouchedZones`, and the outcome is `COLLECTED` with `CollectedHair` equal to the hair cleared.
2. A zone-clearing tool is a `CLICK` tool. Its amount per use and cooldown are 0 and are not checked.
3. The validator reports `Equipment.<id>.ClearsZone` `needs a CLICK tool` for a zone-clearing `HOLD` tool, and keeps the range rule.
4. `Mjolnir` is the only zone-clearing tool. It is a development tool: the player gets it only from the development market (`docs/specs/08-pantry-and-upgrades.md` rule 3.4).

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
    double BaseRangeMeters, double BaseRadiusMeters, double CooldownSeconds,
    bool ClearsZone = false);                  // COL-7, rule 3.7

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
| `TestDefinitions` | `Tweezers()`, `LintRoller()`, `HandheldVacuum()`, `BackpackVacuum()` with the values of section 5; `Game()` holds all four; `Level()` starts with `tweezers` |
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
    [SerializeField] private bool clearsZone;  // COL-7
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
// Scripts/Core/Collection/ToolActivated.cs
public sealed record ToolActivated(EquipmentId EquipmentId);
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
public enum ToolModelKind { TWEEZERS, LINT_ROLLER, MJOLNIR }   // COL-7 appends MJOLNIR; COL-5 appends HANDHELD_VACUUM, BACKPACK_VACUUM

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
    [SerializeField] private GameObject? handsModel;      // docs/specs/25-art-pipeline.md section 6
    [SerializeField] private GameObject? tweezersModel;
    [SerializeField] private Material? toolMaterial;
    public Transform? ModelTip { get; }
    public bool IsPinching { get; }          // true from ToolActivated until the arms are open again
    public float ArmYawDegrees { get; }       // the right arm's current yaw: 3 open, -2.1 closed
    public float PinchWeight { get; }         // the right hand's Pinch blend shape, 0 open to 100 closed
    public bool IsSwinging { get; }           // COL-7: true from a Mjolnir ToolActivated until the hammer is at rest
    internal void ConfigureMjolnir(Material? head, Material? grip, Material? bands);   // COL-7, serialized as mjolnirHeadMaterial, mjolnirGripMaterial, mjolnirBandMaterial
}

// Scripts/Presentation/Equipment/MjolnirModel.cs, COL-7
internal static class MjolnirModel
{
    internal static Transform Build(Transform parent, Material? head, Material? grip, Material? bands, List<Renderer> renderers, out Transform tip);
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

Equipment assets in `Assets/Config/Catalog/Equipment/`, each listed in `PlaygroundBalance.equipment`. `COL-1` builds `Tweezers`, `COL-6` builds `LintRoller`, and `COL-5` builds the vacuums. `TestDefinitions` holds all four from `COL-1`.

| Asset | `equipmentId` | `displayName` | Tier | Targeting | Activation | Amount per use | Rate per second | Range | Radius | Cooldown |
|---|---|---|---|---|---|---|---|---|---|---|
| `Tweezers` | `tweezers` | `Tweezers` | 1 | `TARGETED` | `CLICK` | 2 | 0 | 3.0 m | 0 | 0.25 s |
| `LintRoller` | `lint-roller` | `Lint Roller` | 2 | `AREA` | `CLICK` | 6 | 0 | 3.0 m | 0.5 m | 0.4 s |
| `HandheldVacuum` | `handheld-vacuum` | `Handheld Vacuum` | 3 | `TARGETED` | `HOLD` | 0 | 30 | 2.5 m | 0 | 0 |
| `BackpackVacuum` | `backpack-vacuum` | `Backpack Vacuum` | 5 | `AREA` | `HOLD` | 0 | 60 | 3.0 m | 1.5 m | 0 |
| `Mjolnir` | `mjolnir` | `Mjolnir` | 8 | `TARGETED` | `CLICK` | 0 | 0 | 6.0 m | 0 | 0 |

Descriptions: Tweezers `Plucks a few hairs per click.`; Lint Roller `Rolls up hair from every pile under it.`; Handheld Vacuum `Pulls hair from one pile while held.`; Backpack Vacuum `Pulls hair from every pile in reach while held.`; Mjolnir `Dev only. One strike clears a whole pile.` `Mjolnir` alone has `clearsZone` on; `TestDefinitions.Mjolnir()` holds its values and `TestDefinitions.DevGame()` is `Game()` with it among the tools.

`PlaygroundLevel.startingEquipment` is `Tweezers`. `Assets/Art/Placeholder/ToolVisuals.asset` maps `tweezers` to `TWEEZERS`; `COL-6` maps `lint-roller` to `LINT_ROLLER`; `COL-5` maps `handheld-vacuum` and `backpack-vacuum` to their kinds; `COL-7` maps `mjolnir` to `MJOLNIR` and lists `Mjolnir` in `PlaygroundBalance.equipment` (the house balance copies it). The playground starts with tweezers only; the pantry sells the lint roller (`docs/specs/08-pantry-and-upgrades.md`).

## 6. Unity Components

| Component | Assembly | File | Does |
|---|---|---|---|
| `CollectionDriver` | `Golden.Runtime` | `Scripts/Runtime/Collection/CollectionDriver.cs` | Rules 3.5.1 to 3.5.6 |
| `EquipmentSwitcher` | `Golden.Runtime` | `Scripts/Runtime/Collection/EquipmentSwitcher.cs` | Rule 3.5.7 (`COL-6`) |
| `HeldToolView` | `Golden.Presentation` | `Scripts/Presentation/Equipment/HeldToolView.cs` | Rules 3.6.1 to 3.6.3, the model motions of 3.6.4 and 3.6.7 |
| `CollectionEffects` | `Golden.Presentation` | `Scripts/Presentation/Equipment/CollectionEffects.cs` | Strands of rule 3.6.4, particles of 3.6.7 |

`CollectionDriver` and `EquipmentSwitcher` sit on the `Player` prefab root; `HeldToolView` and `CollectionEffects` on the `HeldTool` child of `CameraPivot`. Each is appended to `consumers`.

## 7. Playground

No new objects. The player starts with tweezers south of the piles of `docs/specs/04-hair-world.md` section 7.

## 8. Tests

| Tier | Class | Cases |
|---|---|---|
| Unit (EditMode) | `LoadoutTests` | A new game owns and equips tweezers; `Equip` of an unowned and of the equipped tool; `Grant` adds, equips, raises `EquippedChanged`, publishes `EquipmentEquipped`, and throws for an unknown id; `EquipSlot` by tier; next and previous wrap in tier order; one owned tool returns `ALREADY_EQUIPPED` |
| Unit (EditMode) | `EquipmentValidatorTests` | Each `ConfigValidator` rule of section 4.1 |
| Unit (EditMode) | `EquipmentConfigTests` (Config) | `ToDefinition` values; a duplicate id is reported; a missing `startingEquipment` is reported |
| Unit (EditMode) | `CollectionClickTests` | A tweezers `USE` on a 120 zone collects 2 and starts a 0.25 s cooldown; a `USE` during cooldown is `COOLING_DOWN` and publishes `CollectionDenied`; `Tick(0.25)` clears it; equipping clears it; `ToolUsed` per success; a `HOLD_FRAME` for tweezers throws |
| Unit (EditMode) | `ToolActivatedTests` | Every `USE` publishes `ToolActivated` whatever the outcome; a paused `USE` does not; a hold publishes it once per press; equipping starts a new press |
| Unit (EditMode) | `CollectionHoldTests` | A handheld vacuum `HOLD_FRAME` of 0.1 s collects 3; `CollectingChanged` true once, then false on `EndHold`, on a failed frame and on equip; a negative delta throws |
| Unit (EditMode) | `CollectionTargetingTests` | `NO_TARGET` with no zone; `OUT_OF_RANGE` at 3.1 m and `COLLECTED` at 3.0 m for tweezers; an area use over a 100 and a 300 zone takes one quarter from the first; an area with no zone is `NO_TARGET`; an emptied target is `NO_TARGET` |
| Unit (EditMode) | `CollectionInvariantTests` | Over 1,000 requests from `SeededRandom(7)` mixing tools, deltas up to 1 s, stat sources up to +500%, and full containers: hair removed equals container gain, no zone goes below 0, the container never exceeds capacity |
| Unit (EditMode) | `CollectionStatTests` | +25% `COLLECTION_RATE` gives 2.5 per pluck and 37.5 per second; +20% `COLLECTION_RANGE` gives tweezers 3.6 m and puts 3.5 m in range; paused gives `PAUSED` |
| Functional (PlayMode) | `CollectionDriverTests` | From (2, 0, -4.5) looking at `pg-pile-02`, 5 clicks 0.3 s apart add 10 to the container; 5 clicks within 0.2 s add 2; the crosshair is filled on the pile and hollow on a wall; repeated clicks with a full container show the message once in 3 s. `COL-5` adds: with the handheld vacuum granted, holding for 1 s adds 30 within 1 |
| Functional (PlayMode) | `EquipmentSwitcherTests` (`COL-6`) | After granting the lint roller, key 1 equips tweezers and key 2 the lint roller; key 3 does nothing; the wheel cycles in tier order; keys do nothing while a UI owner holds input |
| Functional (PlayMode) | `LintRollerTests` (`COL-6`) | With the lint roller equipped, a click on nothing rolls the drum forward and back within 0.35 s and takes no hair; a click aimed at `pg-pile-04` takes 6 hair and raises `RollerBuildup` to 0.15; a deposit resets it to 0; the model shown is `Model/LintRoller` |
| Unit (EditMode) | `MjolnirCollectionTests` (`COL-7`) | One Mjolnir use on a 120 zone at 5.5 m clears it: `COLLECTED` with 120, the container and `Lifetime.HairCollected` stay 0, no cooldown, events `ToolActivated`, `ZoneCleaned`, `ToolUsed`; a full container does not stop it; back-to-back uses both clear; no target and 6.1 m are refused and an emptied zone is `NO_TARGET`; paused is `PAUSED`; a `HOLD_FRAME` throws; an area zone-clearing tool clears every zone in its sphere; tweezers still fill the container |
| Unit (EditMode) | `DevMarketValidatorTests` (`COL-7` cases) | A zone-clearing `HOLD` tool reports `needs a CLICK tool`; a zone-clearing tool still needs range |
| Unit (EditMode) | `DevMarketConfigTests` (Config, `COL-7` case) | `clearsZone` converts exactly |
| Functional (PlayMode) | `MjolnirTests` (`COL-7`) | Bought from the development market, Mjolnir shows `Model/Mjolnir` with its bands and strap and `ModelTip` under `Head`; one click at `pg-pile-04` clears its 150 hair with the bag still empty; a full bag does not stop it; a click swings the hammer and it is back at rest within 0.35 s |
| Functional (PlayMode) | `CollectionEffectsTests` | Both hands and the tweezers are visible at start; a tweezers click shows one strand and closes the arms, which open again within 0.25 s; a click on nothing closes the arms and shows no strand; with every `Golden.Presentation` component disabled, collection still works; the model cases of `docs/specs/25-art-pipeline.md` section 8. `COL-5` adds: a held vacuum keeps a stream active until release |

## 9. Legs

### COL-1: Equipment and loadout

1. Requires: HAIR-1.
2. Build: sections 4.1 and 4.2; the `Tweezers` asset; `PlaygroundBalance.equipment`; `PlaygroundLevel.startingEquipment`.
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
2. Build: `CollectionDriver` of section 4.4 following rules 3.5.1 to 3.5.6, on the `Player` prefab and in `consumers`.
3. Tests: `CollectionDriverTests`.
4. Done when: `node scripts/unity.mjs verify` passes.
5. Playground check: Click `pg-pile-02` with tweezers and watch the HUD container count rise by 2 per pluck.

### COL-4: Tool visuals

1. Requires: COL-3, HAIR-3.
2. Build: section 4.5 following rules 3.6.1 to 3.6.6; `ToolVisuals.asset`, `Skin.mat`, `Tool.mat`; the `HeldTool` child.
3. Tests: `CollectionEffectsTests`.
4. Done when: `node scripts/unity.mjs verify` passes.
5. Playground check: Two hands hold the tweezers in view; each click pinches the tips shut and a golden strand flies from the pile to them.

### COL-6: Lint roller

1. Requires: COL-4.
2. Build: the `LintRoller` asset in `PlaygroundBalance.equipment`; `Roller.mat`; the model and roll of rule 3.6.7; its `ToolVisuals.asset` entry and `ToolModelKind` member; `EquipmentSwitcher` of section 4.4 following rule 3.5.7, on the `Player` prefab and in `consumers`.
3. Tests: `EquipmentSwitcherTests`, `LintRollerTests`.
4. Done when: `node scripts/unity.mjs verify` passes.
5. Playground check: None until `UPG-3` sells the roller.

### COL-5: Vacuums

Superseded: by the owner's decision of 2026-12-31, the utensil line of `docs/specs/16-equipment-tiers.md` (`TOOL-1` to `TOOL-5`) replaces these two vacuums with its hand vacuum and shop vacuum. This leg is not built.

1. Requires: COL-6, HUD-2.
2. Build: the `HandheldVacuum` and `BackpackVacuum` assets in `PlaygroundBalance.equipment`; the models and effects of rule 3.6.8; their `ToolVisuals.asset` entries and `ToolModelKind` members.
3. Tests: the `COL-5` cases of `CollectionDriverTests` and `CollectionEffectsTests`.
4. Done when: `node scripts/unity.mjs verify` passes.
5. Playground check: Open F1, run Equipment > Grant all tools, press 3, hold the mouse on a pile, and watch it drain; the vacuums stream hair.

### COL-7: Mjolnir

1. Requires: COL-6, UPG-3.
2. Build: `EquipmentDefinition.ClearsZone`, `EquipmentConfig.clearsZone`, the collection and validator rules of rule 3.7; the `Mjolnir` asset in `PlaygroundBalance.equipment` and `HouseBalance.equipment` (menu `Golden/Build Mjolnir Assets`); `Leather.mat`, `Bronze.mat`; the hammer and swing of rule 3.6.9; its `ToolVisuals.asset` entry and `ToolModelKind` member; rebuild the playground so `Player.prefab` carries the materials. Built together with `UPG-4`, which sells it.
3. Tests: `MjolnirCollectionTests`, the `COL-7` cases of `DevMarketValidatorTests` and `DevMarketConfigTests`, `MjolnirTests`.
4. Done when: `node scripts/unity.mjs verify` passes.
5. Playground check: See `UPG-4`.

## Appendix: Implementation Progress

1. 2026-12-30, COL-1: Sections 4.1 and 4.2, the `Tweezers` asset, `PlaygroundBalance.equipment` and `PlaygroundLevel.startingEquipment`. Validator paths: `Equipment.<id>.<member>` with `must be within 1 and 8`, `is empty` or `must be finite and above 0`, and `Level.StartingEquipmentId` `unknown equipment <id>`. `DefinitionBuilder` reports a null, invalid or duplicate tool as `<balance>.equipment[i]`, and a missing or invalid starting tool as `<level>.startingEquipment`. Test fixtures `ConfigFixture` (Config tests) and `RuntimeConfigFixture` (PlayMode) fill every system a valid level needs. 190 EditMode tests pass in the Editor.
2. 2026-12-30, COL-2: Section 4.3 following rules 3.2 to 3.4. `CollectionRequest` and `CollectionResult` are `readonly struct` types with the same constructors and properties, because Unity 6.7 compiles C# 9. A request that fails publishes no `ToolUsed`, and `LastTouchedZones` is cleared at the start of every call. `CollectionInvariantTests` checks that zones, container and deposits account for every hair, except the remainder below `CleanEpsilonHair` that a zone drops when it snaps to 0. Every EditMode test passes in the Editor.
3. 2026-12-30, COL-3: Section 4.4 following rules 3.5.1 to 3.5.6. `PlaygroundBuilder.WirePlayer` adds `CollectionDriver` to `Player.prefab` with input and look. The scene instance sets `hud` and `root`, and the driver is bound after `InteractionScanner`. `PlayerLook.LookAt(point)` (internal) aims the view for tests. `CollectionDriverTests` aims from (2, 0, -4.5) at (2, 0.4, -3.6), the near edge of the `pg-pile-02` target: the pile center is 1.7 m from the eye, beyond the 1.5 m tweezers reach. The 4 driver tests pass in the Editor.
4. 2026-12-30, COL-4: Section 4.5 following rules 3.6.1 to 3.6.6. `PlaygroundBuilder.BuildHeldTool` rebuilds the `HeldTool` child of `CameraPivot` in `Player.prefab`, with `HeldToolView` and `CollectionEffects`, and writes `ToolVisuals.asset` (`tweezers` maps to `TWEEZERS`), `Skin.mat` and `Tool.mat`. `ToolVisualEntry` keeps `equipmentId` and `kind` as private serialized fields with getters and constructors, because public fields fail `NamingConventionTests`. The 3 equipment PlayMode tests pass in the Editor.
5. 2026-12-30, playtest fix: Owner playtest. Every non-paused `USE`, and the first `HOLD_FRAME` of a press, publishes `ToolActivated` (rule 3.3.10). `HeldToolView` pinches on it, so a click on nothing still pinches, and the strand still follows `ToolUsed` only. Tweezers reach is 3.0 m in `Tweezers.asset` and `TestDefinitions`. `CollectionDriverTests` aims at the `pg-pile-02` center again. 286 EditMode and 80 PlayMode tests pass in the Editor.
6. 2026-12-30, COL-6: The `LintRoller` asset (tier 2, area, click, 6 per use, 3.0 m, 0.5 m, 0.4 s) in `PlaygroundBalance.equipment`; `Roller.mat`; the `LINT_ROLLER` model with its forward-and-back roll, drum turn and golden buildup reset by a deposit; `EquipmentSwitcher` on the `Player` prefab. `EquipmentSwitcherTests` and `LintRollerTests` pass; PlayMode 89 of 89.
7. 2026-12-31, COL-7 and UPG-4 together: Mjolnir and the development market as staged; built with `Golden/Build Mjolnir Assets` and a playground rebuild. Batch verify: EditMode 406 of 406, coverage lowest 100%, PlayMode 328 of 328, build passes.
