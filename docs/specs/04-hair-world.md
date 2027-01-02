# Hair World

Status: Draft, 2026-12-30.

Builds hair as quantities in logical zones: each zone has a center, a radius and an amount of hair; rooms group zones; cleanliness is computed from what remains, weighted by amount. A zone blocks movement until its remaining hair drops below 10% of its start. Visible piles are a placeholder presentation of each zone's remaining fraction. This spec owns the playground's zone layout: five piles of 20, 40, 80, 150 and 300 hair.

## 1. Dependencies

| Leg | Provides | Used as |
|---|---|---|
| `FND-1` | Layers `Hair` (8), `HairBlocker` (9); `Player` collides with `HairBlocker`, `Hair` collides with nothing | Collider layers |
| `FND-4` | `PlaygroundBuilder.Rebuild()`, `Wall.mat` | Extended to build zones |
| `ARC-1` | `ZoneId`, `RoomId`, `Catalog<TId, TItem>`, `GameDefinition`, `LevelDefinition`, `GameState`, `GameSession`, `IGameEvents.Publish<T>`, `ConfigValidator`, `ConfigProblem`, `IGameRootConsumer.Bind(GameSession)`, `SeededRandom(long)`, `TestDefinitions` | Extended per `docs/specs/01-architecture-and-data-model.md` section 3.8 |
| `ARC-2` | `BalanceProfile`, `LevelConfig`, `DefinitionBuilder.Build(LevelConfig)`, `GameRoot` steps 2 and 5 | Extended to carry rooms, rules and scene zones |
| `PLR-1` | `Player.prefab` root transform; `CharacterController` radius 0.35 m | Blocker release check |

## 2. Scope

1. `HAIR-1`: the hair types and `HairWorld` in `Golden.Core`, `HairWorldConfig`, rooms on `LevelConfig`.
2. `HAIR-2`: `HairZoneAuthoring`, `HairZoneRegistry`, `PrismMeshFactory`, `GameRoot` zone collection, the playground zones. The `Clear aimed zone` command of section 4.3 is built by `HUD-2` (`docs/specs/10-hud-and-devtools.md`).
3. `HAIR-3`: `HairPileVisual`, `HairCarpetVisual`, `HairVisualConfig`, hair materials.
4. Out of scope: collection (`docs/specs/05-collection-and-equipment.md`), room unlocks and doors (Phase 2), final hair art (Phase 3).

## 3. Rules

### 3.1 Zones and Rooms

1. A zone has an id, a room id, a center, a radius, an initial amount of hair, and a shape, `PILE` or `CARPET`.
2. For every spatial rule a zone is a sphere: a point is in it when its distance from the center is at most the radius.
3. Hair amounts are `double` hair units. A zone's remaining hair is always within 0 and its initial amount.

### 3.2 Removing Hair

1. `Remove(zone, amount)` throws `ArgumentOutOfRangeException` for a negative, NaN or infinite amount and `KeyNotFoundException` for an unknown zone. It removes `min(amount, remaining)` and returns that amount.
2. When remaining hair after a removal is below `CleanEpsilonHair`, it becomes exactly 0, and `ZoneCleaned` is published. Since remaining hair only rises again through `DevRefillAll`, `ZoneCleaned` is published once per zone per refill.
3. Every removal of more than 0 publishes `HairCollected` with the zone, the amount removed, and the zone's new remaining fraction.
4. `ZonesIntersecting(center, radius, results)` clears `results` and adds every zone with remaining hair above 0 whose sphere intersects the query sphere (center distance at most the sum of radii), in ordinal id order. It allocates nothing.

### 3.3 Cleanliness

1. Zone cleanliness is `1 - remaining / initial`.
2. Room cleanliness is `1 - (sum of remaining) / (sum of initial)` over the room's zones, and 1 for a room with no zones.
3. Overall cleanliness is the same sum over every zone in the level, and 1 with no zones.
4. After any change to remaining hair, `RoomCleanlinessChanged` is published for each room whose `floor(cleanliness x 100)` changed, and `OverallCleanlinessChanged` when the overall `floor(cleanliness x 100)` changed.

### 3.4 Blocking

1. A zone blocks movement while `remaining / initial` is at or above `BlockingThresholdFraction`.
2. When a removal takes a zone from blocking to not blocking, `ZoneUnblocked` is published. When `DevRefillAll` takes a zone from not blocking to blocking, `ZoneBlocked` is published.
3. Every zone, `PILE` and `CARPET` alike, has a blocker collider on layer `HairBlocker`: a convex 16-sided prism of the zone's radius, from y = 0 to y = 4.0 m (the ceiling), centered on the zone's x and z. Jumping never clears it.
4. Each frame, `HairZoneRegistry` sets each blocker enabled to match `IsBlocking`, except that a blocker about to be enabled stays disabled while the player's horizontal distance to the zone center is below the zone radius plus 0.35 m. It enables on the first frame that is no longer true. The player is never trapped inside hair.
5. Blockers stop movement only. Targeting, area queries and the interaction ray never include layer `HairBlocker`.

### 3.5 Developer Entry Points

1. `DevRefillAll()` sets every zone's remaining hair to its initial amount, publishes `ZonesRefilled`, then the blocking and cleanliness events of rules 3.3.4 and 3.4.2.
2. `DevClear(zone)` calls `Remove(zone, remaining)`.

### 3.6 Authoring

1. A zone in a scene is a GameObject with `HairZoneAuthoring`. Its position is the zone center. Its serialized fields are the zone id, room id, radius, initial hair and shape.
2. In `Awake`, `HairZoneAuthoring` creates two children from `PrismMeshFactory.Create(radius, height, 16)`:
   1. `Target` on layer `Hair`: a convex `MeshCollider`, height `max(0.2, 0.6 x radius)` for `PILE` and 0.2 m for `CARPET`, its base at the zone center's y. Once the zone's consumers are bound, a `PILE` zone whose heap (`IHairHeapTop`) peaks higher raises its target to that peak, so aiming anywhere on the heap the player sees hits it (revised 2027-01-01, when the house's denser heaps stood taller than their targets). It never shrinks.
   2. `Blocker` on layer `HairBlocker`: a convex `MeshCollider` of height 4.0 m from y = 0.
3. `HairZoneRegistry` holds a serialized array of every `HairZoneAuthoring` in the scene and the player transform. The Editor menu item `Golden/Refresh Zone Registry` and `PlaygroundBuilder.Rebuild()` fill the array; gameplay code never searches the scene.
4. `GameRoot` calls `registry.CollectDefinitions()` in its step 2 and passes the list to `DefinitionBuilder.Build(level, zones)`. A scene with no registry passes an empty list.
5. `HairZoneRegistry` is an `IGameRootConsumer`. Its `Bind` keeps the session and calls `Bind` on every other `IGameRootConsumer` component on each zone object and its children.
6. `HairZoneAuthoring.TargetCollider` and `HairZoneAuthoring.ZoneId` let targeting map a hit collider to its zone (`COL-3`). `HairZoneRegistry.TryGetZone(Collider, out ZoneId)` does that lookup through a dictionary built in `Awake`.
7. `OnDrawGizmos` draws the zone sphere in yellow, and in the Editor its id as a label.

### 3.7 Validation

`ConfigValidator` adds these rules:

1. At least one room; room display names not empty.
2. Each zone: radius and initial hair finite and above 0, room id present in the rooms catalog.
3. No two zone centers closer than 0.1 m.
4. `BlockingThresholdFraction` within 0 (exclusive) and 1 (exclusive); `CleanEpsilonHair` above 0.

### 3.8 Visuals

1. Each visual keeps a displayed fraction that moves toward the zone's remaining fraction each frame: `displayed += (actual - displayed) x min(1, easeRate x Time.deltaTime)`. It starts equal to the actual fraction.
2. `PILE`: one of the five hair pile models of `docs/specs/25-art-pipeline.md` section 4.4, chosen by the hair it shows, `displayed x initial hair`: the first model in `pileModels` whose `maxHair` holds it, or the last, turned to a yaw of `360 x u` degrees with `u` from `SeededRandom(StableHash.Fnv1a32(zoneId))`. The model names the pile's tier; the scene's `HairField` draws the pile as a heap whose height eases between the models' heights (`docs/specs/28-hair-at-scale.md` rule 3.2); the zone object holds no renderer.
3. `PILE` size: the chosen model is scaled evenly to its footprint radius, `radius x (0.45 + 0.55 x sqrt(displayed))`; bites show what was taken (`docs/specs/28-hair-at-scale.md` rule 3.3).
4. `CARPET`: a cylinder primitive without collider, material `HairCarpet.mat` (transparent), scaled to `(2 x radius, carpetHeight x displayed / 2, 2 x radius)`, its base on the zone center's y, with base color alpha `0.3 + 0.7 x displayed`.
5. When `displayed` is below 0.001, the visual is not drawn.


### 3.9 Hair Switch

1. `HairSwitch.Enabled` turns every hair zone on or off for a session, so a level's rooms can be seen and walked with no hair placed. It is true unless something turns it off.
2. In a player build, the command-line argument `-no-hair` turns it off. In the Editor, the menu item `Golden/Hair In Play Mode` is a checked toggle, stored in `EditorPrefs` under `Golden.HairInPlayMode` (default on), and its value is copied into `HairSwitch.Enabled` on every entry to Play Mode except one the Test Runner starts (its scene name starts with `InitTestScene`), so an unchecked toggle never changes a test run; PlayMode tests set the switch through `PlayerTestSupport.Load(scene, hair)`.
3. With hair off, `GameRoot` loads the level as if its zone registry held no zones: the session has no zones, the HUD shows `Clean 100%`, every zone object under the registry is deactivated so no visual, target or blocker remains, and a door's `BlockedBy` is dropped so every door opens with E.
4. The switch changes no scene, prefab or asset; toggling it never needs a rebuild.

## 4. Types

### 4.1 HAIR-1, Golden.Core

```csharp
// Scripts/Core/Hair/HairZoneShape.cs, namespace Golden.Core.Hair
public enum HairZoneShape { PILE, CARPET }

// Scripts/Core/Hair/HairZoneDefinition.cs
public sealed record HairZoneDefinition(ZoneId Id, RoomId RoomId, Vector3 Center, double RadiusMeters, double InitialHair, HairZoneShape Shape);

// Scripts/Core/Hair/RoomDefinition.cs
public sealed record RoomDefinition(RoomId Id, string DisplayName);

// Scripts/Core/Hair/HairWorldDefinition.cs
public sealed record HairWorldDefinition(double BlockingThresholdFraction, double CleanEpsilonHair);

// Scripts/Core/Hair/ZoneState.cs
public sealed class ZoneState
{
    public double RemainingHair { get; internal set; }
}

// Scripts/Core/Hair/HairWorld.cs
public sealed class HairWorld
{
    public HairWorld(GameDefinition definition, GameState state, IGameEvents events);
    public double Remaining(ZoneId zone);
    public double RemainingFraction(ZoneId zone);
    public double Remove(ZoneId zone, double amount);
    public void ZonesIntersecting(Vector3 center, double radiusMeters, List<ZoneId> results);
    public bool IsBlocking(ZoneId zone);
    public double ZoneCleanliness(ZoneId zone);
    public double RoomCleanliness(RoomId room);
    public double OverallCleanliness { get; }
    public void DevRefillAll();
    public void DevClear(ZoneId zone);
}

// Scripts/Core/Hair/HairEvents.cs (one record per file: HairCollected.cs, ZoneCleaned.cs, ...)
public sealed record HairCollected(ZoneId ZoneId, double AmountHair, double RemainingFraction);
public sealed record ZoneCleaned(ZoneId ZoneId, RoomId RoomId);
public sealed record ZoneBlocked(ZoneId ZoneId);
public sealed record ZoneUnblocked(ZoneId ZoneId);
public sealed record ZonesRefilled();
public sealed record RoomCleanlinessChanged(RoomId RoomId, double Cleanliness);
public sealed record OverallCleanlinessChanged(double Cleanliness);

// Scripts/Core/Util/StableHash.cs, namespace Golden.Core.Util
public static class StableHash
{
    public static long Fnv1a32(string text);   // FNV-1a 32-bit over UTF-16 code units, returned as a non-negative long
}
```

Extensions per `docs/specs/01-architecture-and-data-model.md` section 3.8:

| Type | Change |
|---|---|
| `LevelDefinition` | Appends `Catalog<RoomId, RoomDefinition> Rooms, Catalog<ZoneId, HairZoneDefinition> Zones` |
| `GameDefinition` | Appends `HairWorldDefinition HairWorld` |
| `GameState` | Adds `public IReadOnlyDictionary<ZoneId, ZoneState> Zones`; `CreateNew` adds one `ZoneState` per zone at its initial hair |
| `GameSession` | Adds `public HairWorld Hair` |
| `TestDefinitions` | `Room()` is `("room-a", "Room A")`; `Zone(string id, double hair = 100, double x = 0, double z = 0, double radius = 1, HairZoneShape shape = PILE)` in `room-a` at y 0; `Level()` holds `Room()` and zones `zone-a` (100 hair, x 0, z 5) and `zone-b` (200 hair, x 4, z 5); `HairWorld()` is `(0.10, 0.01)` |

### 4.2 HAIR-1, Golden.Config

```csharp
// Scripts/Config/HairWorldConfig.cs
[CreateAssetMenu(menuName = "Golden/Hair World Config")]
public sealed class HairWorldConfig : ScriptableObject
{
    [SerializeField] private float blockingThresholdFraction;
    [SerializeField] private float cleanEpsilonHair;
    public HairWorldDefinition ToDefinition();
}

// Scripts/Config/RoomEntry.cs
[Serializable] public sealed class RoomEntry { public string roomId = ""; public string displayName = ""; }
```

`BalanceProfile` adds `[SerializeField] private HairWorldConfig? hairWorld;`. `LevelConfig` adds `[SerializeField] private RoomEntry[] rooms`. `DefinitionBuilder.Build(level)` fills rooms, the hair world definition, and an empty zone catalog.

### 4.3 HAIR-2, Golden.Runtime

```csharp
// Scripts/Runtime/Hair/HairZoneAuthoring.cs, namespace Golden.Runtime.Hair
public sealed class HairZoneAuthoring : MonoBehaviour
{
    [SerializeField] private string zoneId = "";
    [SerializeField] private string roomId = "";
    [SerializeField] private float radius = 1f;
    [SerializeField] private float initialHair = 100f;
    [SerializeField] private HairZoneShape shape = HairZoneShape.PILE;
    public ZoneId ZoneId { get; }
    public Collider TargetCollider { get; }
    public Collider BlockerCollider { get; }
    public HairZoneDefinition ToDefinition();
}

// Scripts/Runtime/Hair/HairZoneRegistry.cs
public sealed class HairZoneRegistry : MonoBehaviour, IGameRootConsumer
{
    [SerializeField] private HairZoneAuthoring[] zones = Array.Empty<HairZoneAuthoring>();
    [SerializeField] private Transform? player;
    public IReadOnlyList<HairZoneDefinition> CollectDefinitions();
    public bool TryGetZone(Collider collider, out ZoneId zone);
    public void SetZones(HairZoneAuthoring[] authored, Transform player);   // Editor tooling only
}

// Scripts/Runtime/Hair/PrismMeshFactory.cs
public static class PrismMeshFactory
{
    public static Mesh Create(float radius, float height, int sides);
}
```

`DefinitionBuilder.Build` becomes `Build(LevelConfig level, IReadOnlyList<HairZoneDefinition> sceneZones)`. `GameRoot` gains `[SerializeField] private HairZoneRegistry? zoneRegistry;` and `public HairZoneRegistry? ZoneRegistry { get; }`. `Golden.Editor.ZoneRegistryMenu` adds `Golden/Refresh Zone Registry`.

```csharp
// Scripts/DevTools/Commands/ClearAimedZoneCommand.cs, namespace Golden.DevTools.Commands
// Group "Hair", name "Clear aimed zone": casts a 50 m ray from the view camera against layer Hair,
// maps the hit with ZoneRegistry.TryGetZone, and calls Session.Hair.DevClear on it. No hit does nothing.
public sealed class ClearAimedZoneCommand : IDevCommand { }
```

`HUD-2` builds it and appends it to `DevCommandCatalog.All`.

### 4.4 HAIR-3, Golden.Presentation

```csharp
// Scripts/Presentation/Hair/HairVisualConfig.cs, namespace Golden.Presentation.Hair
[CreateAssetMenu(menuName = "Golden/Hair Visual Config")]
public sealed class HairVisualConfig : ScriptableObject
{
    [SerializeField] private HairPileModel[] pileModels;   // docs/specs/25-art-pipeline.md section 4.4
    [SerializeField] private float easeRate;
    [SerializeField] private float carpetHeight;
}

// Scripts/Presentation/Hair/HairPileVisual.cs and HairCarpetVisual.cs
public sealed class HairPileVisual : MonoBehaviour, IGameRootConsumer
{
    [SerializeField] private string zoneId = "";
    [SerializeField] private HairVisualConfig? config;
    public float DisplayedFraction { get; }
    public string ShownModel { get; }        // the drawn model's name, or "" when none draws
    public float FootprintRadius { get; }    // radius x sqrt(displayed)
    public int ModelCount { get; }
}
public sealed class HairCarpetVisual : MonoBehaviour, IGameRootConsumer
{
    [SerializeField] private string zoneId = "";
    [SerializeField] private HairVisualConfig? config;
    [SerializeField] private Material? carpetMaterial;
    public float DisplayedFraction { get; }
}
```

## 5. Configuration

| Asset | Path | Field | Playground value |
|---|---|---|---|
| `PlaygroundHairWorld` | `Assets/Config/Playground/PlaygroundHairWorld.asset` | `blockingThresholdFraction` | 0.10 |
| | | `cleanEpsilonHair` | 0.01 |
| `PlaygroundBalance` | | `hairWorld` | `PlaygroundHairWorld` |
| `PlaygroundLevel` | | `rooms` | one entry: `playground`, `Playground` |
| `HairVisuals` | `Assets/Art/Placeholder/HairVisuals.asset` | `pileModels` (`maxHair`, model) | `HairTuft` 10, `HairClump` 50, `HairMound` 100, `HairHeap` 250, `HairDrift` 500 |
| | | `easeRate` | 8 per second |
| | | `carpetHeight` | 0.03 m |
| `Hair.mat` | `Assets/Art/Placeholder/Hair.mat` | URP Lit, opaque, base color | `#D9A441` |
| `HairCarpet.mat` | `Assets/Art/Placeholder/HairCarpet.mat` | URP Lit, transparent, base color | `#D9A441` |

## 6. Unity Components

| Component | Assembly | File | Does |
|---|---|---|---|
| `HairZoneAuthoring` | `Golden.Runtime` | `Scripts/Runtime/Hair/HairZoneAuthoring.cs` | Rules 3.6.1, 3.6.2, 3.6.6, 3.6.7 |
| `HairZoneRegistry` | `Golden.Runtime` | `Scripts/Runtime/Hair/HairZoneRegistry.cs` | Rules 3.4.4, 3.6.3 to 3.6.6 |
| `HairPileVisual` | `Golden.Presentation` | `Scripts/Presentation/Hair/HairPileVisual.cs` | Rules 3.8.1 to 3.8.3, 3.8.5 |
| `HairCarpetVisual` | `Golden.Presentation` | `Scripts/Presentation/Hair/HairCarpetVisual.cs` | Rules 3.8.1, 3.8.4, 3.8.5 |

## 7. Playground

`HAIR-2` extends `PlaygroundBuilder.Rebuild()` to delete and recreate a root `HairZones` object holding one child per zone below, named by its id, with `HairZoneAuthoring`, all in room `playground`. The playground has no `CARPET` zone; `HairCarpetVisual` is built and tested with a test zone. It then creates or updates a root `HairZoneRegistry` with every zone and the `Player` transform, assigns it to `GameRoot.zoneRegistry`, and appends it to `consumers`. `HAIR-3` makes the builder add `HairPileVisual` or `HairCarpetVisual` by shape, with `HairVisuals` and the matching material.

| Zone | Shape | Center (x, y, z) | Radius | Hair |
|---|---|---|---|---|
| `pg-pile-01` | `PILE` | (-3, 0, -4) | 0.5 m | 20 |
| `pg-pile-02` | `PILE` | (2, 0, -3) | 0.8 m | 40 |
| `pg-pile-03` | `PILE` | (-6, 0, 1) | 1.0 m | 80 |
| `pg-pile-04` | `PILE` | (4, 0, 3) | 1.5 m | 150 |
| `pg-pile-05` | `PILE` | (-2, 0, 6) | 2.0 m | 300 |

1. The piles sit north of the spawn point (0, 0, -8), clear of the test features at x = 13 and of each other.
2. The five piles hold 590 hair. `DOOR-2` adds `pg-pile-06` to `pg-pile-09` (`docs/specs/13-doors.md` section 5), for 1,120 in all; `FURN-2` adds three drape zones (`docs/specs/14-furniture.md` section 5), for 1,270.

## 8. Tests

| Tier | Class | Cases |
|---|---|---|
| Unit (EditMode) | `HairWorldRemoveTests` | Removal returns the amount; clamps at remaining; below epsilon snaps to 0 and publishes `ZoneCleaned` once; `HairCollected` carries amount and new fraction; zero removal publishes nothing; negative, NaN, infinite throw; unknown zone throws |
| Unit (EditMode) | `HairWorldQueryTests` | Touching spheres intersect; separated do not; empty zones excluded; results in id order; results list is cleared first |
| Unit (EditMode) | `HairWorldBlockingTests` | Blocking at 1.0 and at exactly the threshold; not below; `ZoneUnblocked` once on crossing; `DevRefillAll` publishes `ZonesRefilled` and `ZoneBlocked` for unblocked zones |
| Unit (EditMode) | `HairWorldCleanlinessTests` | Zone, room and overall weighting with a 100 and a 600 zone; whole-percent crossing events and no event within a percent |
| Unit (EditMode) | `StableHashTests` | Known FNV-1a values for `""`, `a`, `pg-pile-01`; non-negative |
| Unit (EditMode) | `ConfigValidatorHairTests` | Each rule of 3.7 |
| Unit (EditMode) | `HairWorldConfigTests` (Config) | `ToDefinition` values; rooms conversion; missing `hairWorld` reports `PlaygroundBalance.hairWorld` |
| Unit (EditMode) | `CommittedConfigTests` (Config) | Extended in `HAIR-2`: opens `Playground.unity`, builds the definition with its registry's zones, and finds no problems and 590 hair |
| Functional (PlayMode) | `HairBlockingTests` | From (-2, 0, 2.5), walking north for 2 s stops outside `pg-pile-05` (horizontal distance to its center at least 2.0 m); after `DevClear("pg-pile-05")` the same walk passes its center; a running jump into `pg-pile-04` does not pass; `DevRefillAll` while standing in cleared `pg-pile-05` leaves the blocker off until the player walks out |
| Functional (PlayMode) | `HairZoneLoadTests` | The session has 5 zones with the table's amounts; `TryGetZone` maps each target collider to its id; a ray from (2, 1.6, -5) toward (2, 0.3, -3) hits `pg-pile-02`'s target and no blocker |
| Functional (PlayMode) | `HairVisualTests` | A full `pg-pile-04` builds 5 models, shows `HairHeap` alone, with footprint 1.5 m; after removing half, its footprint approaches `1.5 x sqrt(0.5)` within 1 s and it shows `HairMound`; `pg-pile-05` shows `HairDrift`, then `HairHeap`, `HairMound`, `HairClump` and `HairTuft` as it falls to 240, 90, 40 and 8 hair; after `DevClear`, no renderer of the zone is enabled after 1 s; a `CARPET` test zone's carpet alpha falls as its hair falls |

## 9. Legs

### HAIR-1: Hair simulation

1. Requires: ARC-2.
2. Build: section 4.1 with its extensions; section 4.2; `PlaygroundHairWorld`; `PlaygroundBalance.hairWorld`; `PlaygroundLevel.rooms`.
3. Tests: `HairWorldRemoveTests`, `HairWorldQueryTests`, `HairWorldBlockingTests`, `HairWorldCleanlinessTests`, `StableHashTests`, `ConfigValidatorHairTests`, `HairWorldConfigTests`.
4. Done when: `node scripts/unity.mjs verify` passes.
5. Playground check: None.

### HAIR-2: Zones in the scene

1. Requires: HAIR-1, PLR-2.
2. Build: section 4.3 without `ClearAimedZoneCommand`; `GameRoot` zone collection; validator rules wired through `Build`; the playground zones, table and registry of section 7; rebuild and commit the scene.
3. Tests: `CommittedConfigTests` extension, `HairBlockingTests`, `HairZoneLoadTests`.
4. Done when: `node scripts/unity.mjs verify` passes.
5. Playground check: Press Play and walk north: five invisible round walls stop you (zone gizmos show them in the Scene view).

### HAIR-3: Placeholder piles

1. Requires: HAIR-2.
2. Build: section 4.4; `HairVisuals`, `Hair.mat`, `HairCarpet.mat`; the builder adds visuals; rebuild and commit the scene.
3. Tests: `HairVisualTests`.
4. Done when: `node scripts/unity.mjs verify` passes.
5. Playground check: Five golden mounds of rising size stand north of the start, and walking into one stops you at its edge.

### HAIR-4: Hair switch

1. Requires: HAIR-3, DOOR-2.
2. Build: rule 3.9: `HairSwitch` in `Scripts/Runtime/Hair/HairSwitch.cs`, `GameRoot` and `DoorRegistry` honoring it, and the Editor toggle `HairSwitchMenu` in `Scripts/Editor/HairSwitchMenu.cs`.
3. Tests: `HairSwitchTests` (PlayMode): with the switch off the playground loads with no zones, `Clean 100%`, every `HairZones` child inactive and `pg-door-east` opening on E; with it on again the next load has every zone; `-no-hair` among the arguments turns it off.
4. Done when: `node scripts/unity.mjs verify` passes.
5. Playground check: Uncheck Golden > Hair In Play Mode and press Play: the playground has no hair and both doors open. Check it again and the hair is back.

## Appendix: Implementation Progress

1. 2026-12-30, HAIR-1: Section 4.1 and 4.2 with `PlaygroundHairWorld`, `PlaygroundBalance.hairWorld` and `PlaygroundLevel.rooms`. `RoomEntry` holds serialized private fields with `RoomId` and `DisplayName` getters, because `NamingConventionTests` requires public fields to be PascalCase. `DefinitionBuilder.Build(level, sceneZones)` lands here with `Build(level)` passing an empty list. Validator paths: `Level.Rooms` `has no room`, `Room.<id>.DisplayName` `is empty`, `Zone.<id>.RadiusMeters` and `.InitialHair` `must be finite and above 0`, `Zone.<id>.RoomId` `unknown room <id>`, `Zone.<id>.Center` `closer than 0.1 m to <other>`, `HairWorld.BlockingThresholdFraction` `must be within 0 and 1, exclusive`, `HairWorld.CleanEpsilonHair` `must be finite and above 0`. `Remove` returns `min(amount, remaining)`; hair below `CleanEpsilonHair` that snaps to 0 is not returned. 169 EditMode tests pass in the Editor.
2. 2026-12-30, HAIR-2: Section 3.6 and the playground. `PlaygroundBuilder` builds `HairZones` with the five piles of section 7 and a root `HairZoneRegistry`, sets `GameRoot.zoneRegistry`, and fills `GameRoot.consumers` from the roots Player, HairZoneRegistry, Hud and Stations in that order. Zone targets are 16-sided convex prisms from `PrismMeshFactory`, with height max(0.2, 0.6 x radius). Blockers are 4 m prisms that start at the floor. The 590-hair check runs in PlayMode `HairZoneLoadTests`, because `Golden.Config.Tests` does not reference `Golden.Runtime`. `GameRootTests.MissingBalanceProfileShowsErrorScreen` now expects the startingEquipment and startingContainer problems that COL-1 and CTR-1 added. All 25 PlayMode tests pass in the Editor.
3. 2026-12-30, HAIR-3: Section 4.4 and rule 3.8. `PlaygroundBuilder` writes `HairVisuals` (0.6, 24, 8, 0.03), `Hair.mat` and the transparent `HairCarpet.mat`, and adds `HairPileVisual` to each pile. `HairZoneRegistry` binds the visuals under each zone, so `GameRoot.consumers` does not list them. `Golden.Presentation` gains `AssemblyInfo.cs`, granting internals to `Golden.Runtime.Tests` and `Golden.Editor`, and an internal `PrimitiveFactory`. The 11 hair PlayMode tests pass in the Editor.
4. 2026-12-31, HAIR-4: Rule 3.9. `HairSwitch` applies `-no-hair` from a `RuntimeInitializeOnLoadMethod` in players only. `GameRoot` reads the switch once in `Awake`; with hair off it calls `HairZoneRegistry.HideZones()`, which deactivates every zone and makes `Bind`, `Update` and `TryGetZone` skip them, and `DoorRegistry.CollectDefinitions(false)` drops every `BlockedBy`. `PlayerTestSupport.Load(scene, hair)` sets the switch before a load and `RestoreTime()` turns it back on. Hair PlayMode tests 30 of 30 pass in the Editor.
