# Doors

Status: Approved, 2026-12-30.

Builds doors between rooms: a door the player opens with E, which then stays open for the rest of the game, and a door that a hair pile in front of it holds shut until the pile stops blocking. The playground gains a second room, `North Room`, north of the first, joined to it by two doors in the shared wall: the west door opens at any time, and the east door sits behind a 150-hair pile. The door rules live in `Golden.Core`; the scene shows each door as a slab that slides into the wall with a sound.

## 1. Dependencies

| Leg | Provides | Used as |
|---|---|---|
| `ARC-1` | `RoomId`, `ZoneId`, `IdFormat`, `Catalog<TId, TItem>`, `GameDefinition`, `LevelDefinition`, `GameState`, `GameSession`, `IGameEvents`, `ConfigValidator`, `ConfigProblem`, `IGameRootConsumer`, `TestDefinitions` | Extended per `docs/specs/01-architecture-and-data-model.md` section 3.8 |
| `HAIR-1` | `HairWorld.IsBlocking(ZoneId zone)`, `HairWorld.Remove(ZoneId zone, double amount)`, `HairWorld.DevRefillAll()`, `HairZoneDefinition.RoomId` | Blocking rule 3.2 |
| `HAIR-2` | `HairZoneAuthoring`, `HairZoneRegistry.CollectDefinitions()`, `DefinitionBuilder.Build(LevelConfig level, IReadOnlyList<HairZoneDefinition> sceneZones)`, `GameRoot.zoneRegistry`, `RoomEntry` | Scene-authored doors follow the scene-authored zones |
| `HAIR-3` | `HairPileVisual` | The new piles |
| `INT-1` | `IInteractable { string Prompt; bool CanInteract(out string reason); void Interact(); }`, `InteractionScanner.StationLayer`, `InteractableHighlight.Configure(Renderer[])` | The door station |
| `HUD-1` | `GameText` | Door strings |
| `SND-1` | `AudioCueId`, `AudioCueRouter`, `PlaceholderClipFactory`, `CueBank.asset` | The door cue |
| `FND-4` | `PlaygroundBuilder.Rebuild()`, the `Room` object of `docs/specs/00-foundation.md` rule 3.5.3 | The north room and the doorways |

## 2. Scope

1. `DOOR-1`: `DoorId`, `DoorDefinition`, `LevelDefinition.Doors`, `GameState.OpenDoors`, `DoorSystem`, `DoorOpened`, `DoorRefusal`, the validator's door rules, and `TestDefinitions` doors.
2. `DOOR-2`: the north room, the doorways, two doors and four piles in the playground; `DoorAuthoring`, `DoorRegistry`, `DoorStation`, `DoorView`, `Door.mat`; the `DOOR_OPEN` cue.
3. Out of scope: saving open doors (`docs/specs/09-persistence.md` `SAVE-1` adds `openDoors` to save v1), the developer panel's door command (`docs/specs/10-hud-and-devtools.md` `HUD-2`), room cleanliness thresholds and the unlock graph (`18-rooms-and-unlocks.md`, Phase 2).

## 3. Rules

### 3.1 Doors

1. A door joins two rooms of the level, `FromRoom` and `ToRoom`. A door may name one hair zone in `FromRoom`, `BlockedBy`, that holds it shut.
2. A new game starts with every door closed.
3. An open door stays open for the rest of the game. Nothing closes it, and refilling hair never closes it.

### 3.2 Opening

1. `Check(door)` returns, in order: `ALREADY_OPEN` when the door is open; `BLOCKED_BY_HAIR` when it names a `BlockedBy` zone and `HairWorld.IsBlocking` is true for that zone; otherwise `NONE`.
2. `Open(door)` runs `Check`. On `NONE` it adds the door to `GameState.OpenDoors`, publishes `DoorOpened`, and returns `NONE`. Otherwise it changes nothing, publishes nothing, and returns the refusal.
3. `DevOpenAll()` opens every closed door in ordinal id order, whatever its hair, publishing `DoorOpened` for each.
4. Every method throws `KeyNotFoundException` naming the id for a door the level does not hold.

### 3.3 Validation

`ConfigValidator` reports, each at path `Level.Doors[<id>]`:

| Problem | Message |
|---|---|
| Empty display name | `display name is empty` |
| `FromRoom` not in the level | `unknown room <id>` |
| `ToRoom` not in the level | `unknown room <id>` |
| `FromRoom` equals `ToRoom` | `joins room <id> to itself` |
| `BlockedBy` not in the level | `unknown zone <id>` |
| `BlockedBy` zone outside `FromRoom` | `blocking zone <id> is not in room <FromRoom>` |

`DefinitionBuilder` reports `duplicate door id <id>` at path `<level name>.doors` for two scene doors with one id, as it reports duplicate zones.

### 3.4 In the Scene

1. Each door is a `Station`-layer box filling its doorway, with `DoorStation` and `InteractableHighlight`. While the door is closed, the box blocks walking and the focus ray.
2. Looking at a closed door within reach shows `E  Open door`. When `Check` returns `BLOCKED_BY_HAIR`, the prompt is the grey reason `Blocked by hair` and E does nothing. The focus ray passes through hair, so the reason shows while the pile stands in front.
3. Pressing E calls `DoorSystem.Open`. On `DoorOpened` for its door, `DoorStation` turns its box collider off in the same frame, so the doorway is passable at once and the door takes no more focus.
4. On `DoorOpened`, `DoorView` slides the door's `Panel` along its local x by its width, 1.4 m, in its slide direction, over 0.4 s with smooth-step easing, into the wall beside the doorway. A door already open when the session binds shows its panel at the open position with no slide.
5. `AudioCueRouter` plays `DOOR_OPEN` on `DoorOpened`.

## 4. Types

### 4.1 DOOR-1, Golden.Core

```csharp
// Scripts/Core/Ids/DoorId.cs, namespace Golden.Core.Ids: the shape of ZoneId, validated by IdFormat.
public readonly struct DoorId : IEquatable<DoorId>, IComparable<DoorId> { public DoorId(string value); public string Value { get; } }

// Scripts/Core/Doors/DoorDefinition.cs, namespace Golden.Core.Doors
public sealed record DoorDefinition(DoorId Id, string DisplayName, RoomId FromRoom, RoomId ToRoom, ZoneId? BlockedBy);

// Scripts/Core/Doors/DoorRefusal.cs
public enum DoorRefusal { NONE, ALREADY_OPEN, BLOCKED_BY_HAIR }

// Scripts/Core/Doors/DoorOpened.cs
public sealed record DoorOpened(DoorId DoorId);

// Scripts/Core/Doors/DoorSystem.cs
public sealed class DoorSystem
{
    public DoorSystem(GameDefinition definition, GameState state, HairWorld hair, IGameEvents events);
    public bool IsOpen(DoorId door);
    public DoorRefusal Check(DoorId door);
    public DoorRefusal Open(DoorId door);
    public void DevOpenAll();
}
```

1. `LevelDefinition` gains a trailing `Catalog<DoorId, DoorDefinition> Doors`.
2. `GameState` gains `public IReadOnlyCollection<DoorId> OpenDoors`, backed by an internal `SortedSet<DoorId> MutableOpenDoors` taken as a trailing constructor parameter; `CreateNew` starts it empty.
3. `GameSession` gains `public DoorSystem Doors { get; }`, built after `Hair`.
4. `TestDefinitions.Level()` holds no doors. `TestDefinitions.DoorGame()` is `Game()` on `DoorLevel()`: `Level()` with room `north-room`, zone `pg-pile-06` (150 hair in `room-a` at x 6, z 9) and the doors `WestDoor()` (`pg-door-west`, `West Door`, `room-a` to `north-room`, no `BlockedBy`) and `EastDoor()` (`pg-door-east`, `East Door`, `room-a` to `north-room`, `BlockedBy` `pg-pile-06`).

### 4.2 DOOR-2

```csharp
// Scripts/Config/DefinitionBuilder.cs gains, the two existing overloads passing no doors:
public static GameDefinition Build(LevelConfig level, IReadOnlyList<HairZoneDefinition> sceneZones, IReadOnlyList<DoorDefinition> sceneDoors);

// Scripts/Runtime/Doors/DoorAuthoring.cs, namespace Golden.Runtime.Doors
public sealed class DoorAuthoring : MonoBehaviour
{
    [SerializeField] private string doorId = "";
    [SerializeField] private string displayName = "";
    [SerializeField] private string fromRoom = "";
    [SerializeField] private string toRoom = "";
    [SerializeField] private HairZoneAuthoring? blockedBy;
    public DoorDefinition ToDefinition();
}

// Scripts/Runtime/Doors/DoorRegistry.cs
public sealed class DoorRegistry : MonoBehaviour
{
    [SerializeField] private DoorAuthoring[] doors = Array.Empty<DoorAuthoring>();
    public IReadOnlyList<DoorDefinition> CollectDefinitions();
    internal void SetDoors(DoorAuthoring[] authored);
}

// Scripts/Runtime/Doors/DoorStation.cs
public sealed class DoorStation : MonoBehaviour, IInteractable, IGameRootConsumer
{
    [SerializeField] private DoorAuthoring? door;
    [SerializeField] private BoxCollider? blocker;
    public bool IsOpen { get; }
}

// Scripts/Presentation/Doors/DoorView.cs, namespace Golden.Presentation.Doors
public sealed class DoorView : MonoBehaviour, IGameRootConsumer
{
    [SerializeField] private string doorId = "";
    [SerializeField] private Transform? panel;
    [SerializeField] private float slideDirection = 1f;
    public bool IsSliding { get; }
    public float OpenFraction { get; }   // 0 closed, 1 open
}
```

1. `GameRoot` gains `[SerializeField] private DoorRegistry? doorRegistry` and builds the definition with `DefinitionBuilder.Build(level, zones, doors)`.
2. `GameText` adds `OpenDoor = "Open door"` and `DoorBlocked = "Blocked by hair"`.
3. `AudioCueId` appends `DOOR_OPEN` after `UI_CLOSE`. Its placeholder is 0.4 s of white noise through a one-pole low-pass whose coefficient rises linearly from 0.05 to 0.3, shaped by a half-sine envelope, peak 0.4. `CueBank.asset` adds `DOOR_OPEN` at volume 0.6, pitch 0.95 to 1.05, minimum interval 0.

## 5. Configuration

`PlaygroundLevel.rooms` adds `north-room`, `North Room`. Doors and zones are authored in the scene (section 7).

| Door | `FromRoom` | `ToRoom` | `BlockedBy` | Doorway center | Slide direction |
|---|---|---|---|---|---|
| `pg-door-west`, `West Door` | `playground` | `north-room` | none | (-6, 0, 10.25) | -1 (west) |
| `pg-door-east`, `East Door` | `playground` | `north-room` | `pg-pile-06` | (6, 0, 10.25) | 1 (east) |

| Zone | Room | Shape | Center (x, y, z) | Radius | Hair |
|---|---|---|---|---|---|
| `pg-pile-06` | `playground` | `PILE` | (6, 0, 9.1) | 1.0 m | 150 |
| `pg-pile-07` | `north-room` | `PILE` | (-5, 0, 14) | 1.0 m | 60 |
| `pg-pile-08` | `north-room` | `PILE` | (4, 0, 16) | 1.4 m | 120 |
| `pg-pile-09` | `north-room` | `PILE` | (0, 0, 21) | 1.8 m | 200 |

Total playground hair becomes 1,120. `pg-pile-06` reaches the wall and covers the east doorway with the player's 0.35 m radius, so the east door cannot be reached on foot until the pile stops blocking; its near edge at z = 8.1 keeps the door face within the 2.5 m reach for the `Blocked by hair` prompt.

## 6. Unity Components

| Component | Assembly | File | Does |
|---|---|---|---|
| `DoorAuthoring` | `Golden.Runtime` | `Scripts/Runtime/Doors/DoorAuthoring.cs` | Holds one door's ids; `ToDefinition()` reads its fields and `blockedBy`'s zone id |
| `DoorRegistry` | `Golden.Runtime` | `Scripts/Runtime/Doors/DoorRegistry.cs` | Returns every authored door's definition for `GameRoot` |
| `DoorStation` | `Golden.Runtime` | `Scripts/Runtime/Doors/DoorStation.cs` | Rules 3.4.1 to 3.4.3: reads `DoorSystem.Check`, calls `DoorSystem.Open`, turns `blocker` off on `DoorOpened` and on bind when open |
| `DoorView` | `Golden.Presentation` | `Scripts/Presentation/Doors/DoorView.cs` | Rule 3.4.4: reads `DoorOpened` and `DoorSystem.IsOpen`, moves `panel` |

## 7. Playground

`DOOR-2` changes `PlaygroundBuilder.Rebuild()`:

1. `Room`'s `WallNorth` becomes three wall pieces and two lintels with doorways 1.4 m wide and 2.4 m high, all on layer `Environment` with `Wall.mat`; `docs/specs/00-foundation.md` rule 3.5.3 lists them:

   | Object | Center | Size (x, y, z) |
   |---|---|---|
   | `WallNorthWest` | (-11.1, 2, 10.25) | (8.8, 4, 0.5) |
   | `WallNorthMiddle` | (0, 2, 10.25) | (10.6, 4, 0.5) |
   | `WallNorthEast` | (11.1, 2, 10.25) | (8.8, 4, 0.5) |
   | `LintelWest` | (-6, 3.2, 10.25) | (1.4, 1.6, 0.5) |
   | `LintelEast` | (6, 3.2, 10.25) | (1.4, 1.6, 0.5) |

2. `Room` adds the north room, 20 by 14 m inside, x from -10 to 10 and z from 10.5 to 24.5, 4 m high, on layer `Environment`. The floor uses `GridNorth.mat` (`Grid.mat` with tiling (21, 14)); the rest use `Wall.mat`, casting no shadows:

   | Object | Center | Size (x, y, z) |
   |---|---|---|
   | `NorthFloor` | (0, -0.25, 17.5) | (21, 0.5, 14.5) |
   | `NorthCeiling` | (0, 4.25, 17.5) | (21, 0.5, 14.5) |
   | `NorthWallNorth` | (0, 2, 24.75) | (21, 4, 0.5) |
   | `NorthWallEast` | (10.25, 2, 17.5) | (0.5, 4, 14.5) |
   | `NorthWallWest` | (-10.25, 2, 17.5) | (0.5, 4, 14.5) |

3. `HairZones` adds the four zones of section 5.
4. A root `Doors` holds `DoorRegistry` and one child per door, named by its id, at its doorway center: `DoorAuthoring`, `DoorStation`, a `BoxCollider` on layer `Station` with center (0, 1.2, 0) and size (1.4, 2.4, 0.5), `InteractableHighlight` on the panel's renderer, and a child `Panel` (cube at (0, 1.2, 0), size (1.4, 2.4, 0.1), no collider, `Door.mat`: URP Lit `#8D6E63`, smoothness 0.2) with `DoorView`. `GameRoot.doorRegistry` is the `Doors` object, and `consumers` adds the root `Doors` after `Stations`.

## 8. Tests

| Tier | Class | Cases |
|---|---|---|
| Unit (EditMode) | `DoorTests` | A new game has no door open; the west door checks `NONE` and the east door `BLOCKED_BY_HAIR`; opening the west door returns `NONE`, adds it to `OpenDoors` and publishes one `DoorOpened`; opening it again returns `ALREADY_OPEN` and publishes nothing; opening the east door while `pg-pile-06` blocks returns `BLOCKED_BY_HAIR` and changes nothing; removing 136 of its 150 hair makes it check `NONE` and open; `DevRefillAll` after opening leaves both doors open; `DevOpenAll` opens the east door through its hair, publishes in id order and skips open doors; an unknown id throws `KeyNotFoundException` naming it |
| Unit (EditMode) | `DoorValidatorTests` | `TestDefinitions.Game()` and `DoorGame()` have no problem; each row of rule 3.3 gives its message at its path |
| Unit (EditMode) | `DoorConfigTests` | `Build` with two scene doors puts both in `Level.Doors`; two doors with one id report `duplicate door id pg-door-west` |
| Functional (PlayMode) | `DoorPlayTests` | From (-6, 0, 8.5) facing the west door the prompt is `E  Open door`; pressing E turns its collider off that frame, plays `DOOR_OPEN`, and slides its panel 1.4 m west within 0.45 s; then walking north for 3 s takes the player past z = 12; from (6, 0, 7.6) facing the east door the prompt is the grey `Blocked by hair` and E leaves it closed; after `DevClear(pg-pile-06)` the prompt is `E  Open door` and E opens it; walking into a closed door does not pass it |
| Functional (PlayMode) | `PlaygroundSceneTests` changes | `Room` holds the pieces of section 7 on layer `Environment`; a ray toward +z from (-6, 1, 8) hits `pg-door-west` and, once open, passes into the north room to `NorthWallNorth` |
| Functional (PlayMode) | `HairZoneLoadTests` changes | The playground loads nine zones holding 1,120 hair |

## 9. Legs

### DOOR-1: Door rules

1. Requires: ARC-1, HAIR-1.
2. Build: section 4.1 following rules 3.1 to 3.3.
3. Tests: `DoorTests`, `DoorValidatorTests`.
4. Done when: `node scripts/unity.mjs verify` passes.
5. Playground check: None.

### DOOR-2: North room and doors

1. Requires: DOOR-1, INT-1, HAIR-3, SND-1.
2. Build: section 4.2 following rule 3.4; the configuration of section 5; the playground of section 7; the `DOOR_OPEN` cue.
3. Tests: `DoorConfigTests`, `DoorPlayTests`, and the `PlaygroundSceneTests` and `HairZoneLoadTests` changes.
4. Done when: `node scripts/unity.mjs verify` passes.
5. Playground check: Walk to the west door in the north wall, press E, watch it slide into the wall with a whoosh, and walk into the north room; walk to the east door, see the pile in front and `Blocked by hair`, pluck the pile below 15 hair, press E, and walk through.

## Appendix: Implementation Progress

1. 2026-12-30, DOOR-1: `DoorId`, `DoorDefinition`, `DoorRefusal`, `DoorOpened`, `DoorSystem` (check, open, permanent, `DevOpenAll`), `LevelDefinition.Doors`, `GameState.OpenDoors`, `GameSession.Doors`, the validator door rules, `TestDefinitions.DoorGame()`. `DoorTests` and `DoorValidatorTests` pass; EditMode 369 of 369.
2. 2026-12-30, DOOR-2: The north room (20 by 14 m) behind a north wall split around two doorways; `pg-door-west` and `pg-door-east` with `DoorAuthoring`, `DoorRegistry`, `DoorStation` (prompt, `Blocked by hair`, collider off on open) and `DoorView` (0.4 s slide into the wall); `pg-pile-06` in front of the east door and `pg-pile-07` to `pg-pile-09` in the north room (1,120 hair in all); `Door.mat`, `GridNorth.mat`; the `DOOR_OPEN` cue. The duplicate door path follows the zones, `<level name>.doors`. `DoorConfigTests`, `DoorPlayTests` and the scene, zone, HUD and audio test updates pass; EditMode 372 of 372, PlayMode 152 of 152. Also drops the temporary test scene the `DOOR-1` commit carried and ignores it.
