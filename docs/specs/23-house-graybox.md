# House Graybox

Status: Approved, 2026-12-30.

Builds the production house, room by room, as primitive geometry that functions in play before any Blender model is layered on. The house is its own scene, `House.unity`, with its own level and balance assets, the same player, HUD, pause menu and audio as the playground, and no new gameplay code. The floor plan is `docs/level-design.excalidraw`, with the top of the drawing north. The house is built like a real house: the shell first, then each component. A tall entry opens north, with no wall between, into the Great Room, an 88 by 60 ft room. Both have 20 ft ceilings. Three wide windows fill the upper half of the Great Room's north wall, and recessed lights fill both ceilings. The entry's front is a pair of grand closed double doors under a window. The entry holds a bench with shoes under it and a coat rack on the wall above it, low-fidelity pieces that Blender models replace. Baseboards and crown molding run around every wall. The house has no hair, no garbage bin, no pantry and no doors to other rooms yet.

## 1. Dependencies

| Leg | Provides | Used as |
|---|---|---|
| `ARC-2` | `GameRoot` (`level`, `consumers`, `errorScreen`, `zoneRegistry`, `doorRegistry`), `ConfigErrorScreen` (`panelSettings`), `IGameRootConsumer` | The house's composition root |
| `ARC-1` | `LevelConfig.Configure(string id, string name, string slot, BalanceProfile? balance)`, `ConfigureRooms(RoomEntry[])`, `ConfigureStartingEquipment(EquipmentConfig?)`, `ConfigureStartingContainer(ContainerConfig?)`, `RoomEntry`, `BalanceProfile` | `HouseLevel.asset`, `HouseBalance.asset` |
| `HAIR-1` | `HairWorld.OverallCleanliness`, 1 with no zones | The HUD's `Clean 100%` |
| `PLR-1` | `Player.prefab`: `CharacterController` height 1.8 m, radius 0.35 m | Spawn and blocking |
| `PLR-3` | `PlaygroundBuilder.BuildPauseMenu(Scene)` | The house's pause menu |
| `HUD-1` | `PlaygroundBuilder.BuildHud(Scene)` | The house's HUD |
| `SND-1` | `PlaygroundBuilder.BuildAudio(Scene)` | The house's audio |
| `DOOR-2` | `Door.mat` (`#8D6E63`) | The front doors |
| `LIGHT-1` | `PlaygroundBuilder.BuildSun(Scene)`: the root `Lighting` with `Sun` at (32, 135, 0), `Sky.mat`, the trilight ambient, skybox reflections and `Lighting/Volume`; `Glass.mat`, `Frame.mat` | The house's daylight |
| `LIGHT-2` | `PlaygroundBuilder.Fixture`, `AddLight`, `Glow`, `EmissiveMaterial`; the downlight build of `docs/specs/15-lighting.md` rule 3.3 | Recessed lights |
| `FURN-1` | `FurnitureKind`, `FurnitureAuthoring.Configure(FurnitureKind kind, string label, Vector3 topCenterLocal, Vector2 topSize)`, `PlaygroundBuilder.FurniturePrefab(string name, FurnitureKind kind, Vector3 colliderSize, Vector3 topCenter, Vector2 topSize, Action<Transform> parts)`, `Wood.mat`, `DarkWood.mat`, `Fabric.mat` | The entry's furniture |

## 2. Scope

1. `HOUSE-1`: `House.unity`, `HouseLevel.asset`, `HouseBalance.asset`, `HouseBuilder`, and the shell of the entry and the Great Room: floors, walls, ceilings, the windows, the closed front doors and the spawn.
2. `HOUSE-2`: the recessed lights of the entry and the Great Room.
3. `HOUSE-3`: the shell of rules 3.2 to 3.4 as revised on 2026-12-30: the 88 by 60 ft Great Room, the 20 ft entry open to it, the grand front doors with the window above them, and the three north windows; the lights of rule 3.7 for the larger rooms.
4. `HOUSE-4`: the entry's bench, shoes and coat rack (rule 3.8).
5. `HOUSE-5`: baseboards and crown molding (rule 3.9).
6. Out of scope: hair zones, the garbage bin and the pantry, doors to other rooms, the other rooms of the drawing, window and door casings, the house's own balance values (`22-balance-simulator.md`), the release build's scene list, and Blender models (`24-house-dressing.md`).

## 3. Rules

### 3.1 Units and Placement

1. The house is built in meters from feet at 1 ft = 0.3048 m. Every size below is given in feet with its meter value.
2. World +z is north and +x is east. The origin is the center of the Great Room's floor; every floor top is at y 0.
3. Every wall is 0.2 m thick and stands outside the room's interior bounds, so the interior sizes are clear sizes. Floors and ceilings are 0.2 m slabs below the floor top and above the ceiling height.
4. Every floor, wall, ceiling, frame and door part is a primitive on layer `Environment` with a collider, except where a rule says otherwise. Walls and ceilings cast shadows (`docs/specs/15-lighting.md` rule 3.1.4).
5. Floors use `Grid.mat`; walls and ceilings use `Wall.mat` (`#B5B5B5`), the playground's materials.

### 3.2 Rooms

| Room id | Display name | Interior x | Interior z | Ceiling |
|---|---|---|---|---|
| `house-entry` | `Entry` | -1.9812 to 1.9812 (13 ft) | -12.4968 to -9.144 (11 ft) | 6.096 m (20 ft) |
| `house-great-room` | `Great Room` | -13.4112 to 13.4112 (88 ft) | -9.144 to 9.144 (60 ft) | 6.096 m (20 ft) |

1. The entry sits south of the Great Room, centered on it. Its side walls run from its front wall to the Great Room's south wall.
2. The Great Room's south wall is open across the entry's full width (x -1.9812 to 1.9812) from floor to ceiling, so the entry and the Great Room are one space with no doorway, lintel or step between them. The floor and ceiling run unbroken through the opening.
3. The ceilings of both rooms are at 6.096 m.

### 3.3 The Front Doors and the Window Above Them

1. The entry's front wall holds the front doorway: 8 ft wide (x -1.2192 to 1.2192) and 10 ft high (3.048 m).
2. Two door leaves, `FrontDoorWest` and `FrontDoorEast`, fill it, each 1.2192 m wide, 3.048 m high and 0.08 m thick, centered in the wall at z -12.5968, with `Door.mat`. Each has a vertical pull, 0.03 by 0.45 by 0.03 m in `Frame.mat`, centered at y 1.1 and 0.12 m from the meeting edge, on the inside face, without a collider.
3. The front doors are fixed geometry, not `DoorStation`s. They stay closed, take no focus prompt and block the player.
4. `FrontWindow` sits above the doors, 8 ft wide (x -1.2192 to 1.2192), from 11 ft (3.3528 m) to 18 ft (5.4864 m). Its glass is `Glass.mat`, 0.02 m thick at the wall's center plane, with no collider and no shadow. Its frame is `Frame.mat`, 0.06 m bars 0.1 m deep: a sill, a head, two jambs and one center mullion, casting shadows, with no collider.
5. The front wall is built as `FrontWallWest` and `FrontWallEast` beside the door and window, full height; `FrontWallMiddle` between the door head and the window sill; and `FrontWallTop` above the window.

### 3.4 The North Windows

1. Three windows, `NorthWindowWest`, `NorthWindowCenter` and `NorthWindowEast`, span the Great Room's north wall in its upper half: each 28 ft wide (8.5344 m), from a sill at 10 ft (3.048 m) to a head at 19 ft (5.7912 m), separated by 1 ft (0.3048 m) piers and set 1 ft from each side wall. Their x ranges are -13.1064 to -4.572, -4.2672 to 4.2672, and 4.572 to 13.1064.
2. The north wall is built as `WallNorthLower` below the sills across the full wall, `WallNorthUpper` above the heads, and `WallNorthPier1` to `WallNorthPier4` from west to east: the two end returns and the two piers between the windows.
3. Each window's glass is `Glass.mat`, 0.02 m thick at the wall's center plane, with no collider and no shadow. Each frame is `Frame.mat`, 0.06 m bars 0.1 m deep: a sill, a head, two jambs and three mullions dividing the window into four equal panes, casting shadows, with no collider.
4. The windows look north to the sun in the north-west, so sunlight enters through them and falls across the Great Room's floor.

### 3.5 Daylight and Spawn

1. The house's root `Lighting` is `PlaygroundBuilder.BuildSun`'s: the same sun, sky, ambient light and post-processing `Volume` as the playground.
2. The player spawns in the entry at (0, 0, -11.7), facing north toward the Great Room.

### 3.6 The Level

1. `HouseLevel.asset` is level `house`, display name `House`, save slot `house`, with the two rooms of rule 3.2, the playground's starting tool (tweezers) and container (the small bag), and 0 starting coins.
2. `HouseBalance.asset` references the same player, hair world, equipment, container, economy and market assets as `PlaygroundBalance` until `22-balance-simulator.md` tunes the house.
3. The house has no zone registry and no door registry, so its session has no zones and no doors, and the HUD shows `Clean 100%`.
4. `GameRoot.consumers` binds every `IGameRootConsumer` under the roots `Player`, `Hud`, `PauseMenu` and `Audio`, in that order.

### 3.7 Recessed Lights

1. The Great Room has 48 recessed downlights, `GreatRoomDownlight01` to `GreatRoomDownlight48`, in six rows of eight: rows at z -7.62, -4.572, -1.524, 1.524, 4.572 and 7.62 (south row first), columns at x -11.7348, -8.382, -5.0292, -1.6764, 1.6764, 5.0292, 8.382 and 11.7348 (west first), each 0.02 m below the ceiling at y 6.076.
2. The entry has one, `EntryDownlight`, at (0, 6.076, -10.8204).
3. Each is the playground's downlight: a 0.2 m `Emissive.mat` trim disc that casts no shadow and a child spot light pointing straight down, warm white `#FFD9A8`, realtime, no shadows, spot angle 100, inner angle 60, range 9 and intensity 10.
4. No component switches, dims or animates a light (`docs/specs/15-lighting.md` rule 3.3.2).

### 3.8 Entry Furniture

1. Each piece is furniture of `docs/specs/14-furniture.md` rule 3.1: fixed, one `BoxCollider` on layer `Environment`, collider-less parts, labeled by its root name and `FurnitureAuthoring.Label`, written as `Assets/Prefabs/Furniture/<Name>.prefab` and placed under the root `Furniture`. Each kind is its own prefab, so a Blender model replaces one kind without touching the others.

| Kind | Prefab | Size (x, y, z) | Parts | Material |
|---|---|---|---|---|
| `BENCH` | `Bench` | 1.2192 by 0.4572 by 0.4064 m (4 ft long, 18 in high, 16 in deep) | A 0.05 m seat on two 0.05 m solid end panels | `Wood.mat` |
| `SHOE` | `Shoe` | 0.28 by 0.1 by 0.1 m | A sole slab 0.28 by 0.03 by 0.1 and an upper 0.18 by 0.07 by 0.09 m at the heel end | `Fabric.mat` |
| `COAT_RACK` | `CoatRack` | 0.9144 by 0.14 by 0.12 m (3 ft) | A 0.9144 by 0.14 by 0.025 m board against the wall and four 0.03 by 0.03 by 0.1 m hooks, evenly spaced, angled 20 degrees up | `DarkWood.mat` |

2. The bench's and the coat rack's local +z points away from the wall they stand against; a shoe's toe points along its local +x. The local origin is at the floor (bench, shoe) or at the board's back center (coat rack). Each placed piece's `FurnitureAuthoring.Label` is its root name (`docs/specs/14-furniture.md` rule 3.1.3).
3. `EntryBench` stands against the entry's west wall, its long side along z, centered at (-1.7780, 0, -10.8204), facing east.
4. Four shoes, `EntryShoe1` to `EntryShoe4`, sit on the floor under the bench in two pairs, toes pointing east, at z -11.22, -11.08, -10.56 and -10.42, x -1.75. A shoe's collider lies inside the bench's.
5. `EntryCoatRack` hangs on the entry's west wall above the bench, its board's back center at (-1.9812, 1.6764, -10.8204) (5.5 ft high), facing east. Its collider stops the focus ray; the player cannot reach it.

### 3.9 Baseboards and Crown Molding

1. Every wall of the house has a baseboard along the floor and crown molding along the ceiling, on the room side, in `Frame.mat`, with no collider, so they never block the player or the focus ray. They cast shadows.
2. A baseboard is a box 0.1334 m high (5.25 in) and 0.019 m deep (0.75 in) against the wall.
3. Crown molding is a wedge whose cross-section is a right triangle with a 0.1 m leg down the wall and a 0.1 m leg along the ceiling; its hypotenuse faces the room. It is one mesh, `Assets/Art/Generated/House/Crown.asset`, 1 m long along local x, scaled along x to each run's length.
4. Runs are straight and stop at openings: the baseboard stops at the front doorway and at the opening between the entry and the Great Room; the crown runs the full length of each wall above the windows and the front door, and stops at the opening between the rooms. Runs meet square at inside corners and end square at the outside corners where the entry's side walls meet the Great Room's south wall.
5. Each run is a child of the root `Trim`, named `<Room>Baseboard<Wall>` or `<Room>Crown<Wall>` with a numbered suffix when a wall has more than one run (for example `GreatRoomBaseboardSouth1`), and holds `TrimAuthoring` with its kind and room id.

## 4. Types

`Golden.Runtime` gains the trim identity and three furniture kinds; neither changes any rule:

```csharp
// Scripts/Runtime/Furniture/FurnitureKind.cs: appends BENCH, SHOE, COAT_RACK after DRESSER.

// Scripts/Runtime/Architecture/TrimKind.cs
namespace Golden.Runtime.Architecture
{
    public enum TrimKind { BASEBOARD, CROWN }
}

// Scripts/Runtime/Architecture/TrimAuthoring.cs
namespace Golden.Runtime.Architecture
{
    public sealed class TrimAuthoring : MonoBehaviour
    {
        public TrimKind Kind { get; }
        public string RoomId { get; }
        internal void Configure(TrimKind kind, string roomId);
    }
}
```

The Editor builders:

```csharp
// Scripts/Editor/HouseBuilder.cs
namespace Golden.Editor
{
    public static class HouseBuilder
    {
        public const string ScenePath = "Assets/Scenes/House/House.unity";
        public const string LevelPath = "Assets/Config/House/HouseLevel.asset";
        public const string BalancePath = "Assets/Config/House/HouseBalance.asset";
        public const string GeneratedFolder = "Assets/Art/Generated/House";
        public const string EntryRoom = "house-entry";
        public const string GreatRoom = "house-great-room";

        [MenuItem("Golden/Rebuild House")]
        public static void Rebuild();
    }

    // Scripts/Editor/HouseFurniture.cs: writes the three prefabs and places rule 3.8's pieces under the root Furniture.
    internal static class HouseFurniture
    {
        internal static void Build(Scene scene);
    }

    // Scripts/Editor/HouseTrim.cs: builds rule 3.9's runs under the root Trim.
    internal static class HouseTrim
    {
        internal static void Build(Scene scene);
    }
}
```

`PlaygroundBuilder`'s helpers that the house shares are `internal`: `BuildHud`, `BuildPauseMenu`, `BuildAudio`, `BuildSun`, `WirePlayerInstance`, `SetFields`, `Box`, `Shell`, `LitMaterial`, `GridMaterial`, `GlassMaterial`, `FrameMaterial`, `EmissiveMaterial`, `Fixture`, `AddLight`, `Glow`, `Part`, `Hex`, `FurniturePrefab`, `Legs` and `EnvironmentLayer`, and `WireConsumers` takes its root names as a parameter. Their behavior in the playground does not change. `TrimAuthoring.Configure` is internal to `Golden.Runtime`, so `HouseTrim` sets its fields through `SerializedObject`.

## 5. Configuration

| Asset | Field | Type | House value |
|---|---|---|---|
| `HouseLevel` | `levelId` | string | `house` |
| | `displayName` | string | `House` |
| | `saveSlot` | string | `house` |
| | `balanceProfile` | `BalanceProfile` | `HouseBalance` |
| | `rooms` | `RoomEntry[]` | `house-entry` `Entry`, `house-great-room` `Great Room` |
| | `startingEquipment` | `EquipmentConfig` | the playground's tweezers |
| | `startingContainer` | `ContainerConfig` | the playground's small bag |
| | `startingCoins` | float | 0 |
| `HouseBalance` | every field | | the same assets and values as `PlaygroundBalance` |

## 6. Unity Components

None new. The house scene holds:

| Root | Holds |
|---|---|
| `GameRoot` | `GameRoot` (`level` `HouseLevel`, `consumers` per rule 3.6.4, no registries) and `ConfigErrorScreen` (`panelSettings` `GoldenPanelSettings`) |
| `Player` | A `Player.prefab` instance at the spawn of rule 3.5.2 |
| `House` | `Entry` and `GreatRoom`, each holding its floor, walls and ceiling; `GreatRoom/NorthWindowWest`, `NorthWindowCenter` and `NorthWindowEast` and `Entry/FrontWindow`, each holding its glass and frame; `Entry/FrontDoorWest` and `Entry/FrontDoorEast` |
| `Furniture` | `EntryBench`, `EntryShoe1` to `EntryShoe4`, `EntryCoatRack` |
| `Trim` | The baseboard and crown runs of rule 3.9 |
| `Lighting` | `Sun`, `Volume`, the downlights of rule 3.7 |
| `Hud`, `PauseMenu`, `Audio` | As in the playground |

`House.unity` is added to the Editor's scene list after `Playground.unity`, so PlayMode tests load it by name. `BuildPlayer.Development` keeps its scene list.

## 7. Playground

None. The playground does not change; the house is a second consumer of the same code (`docs/standards/game-architecture.md` section 5.5). The owner opens `Assets/Scenes/House/House.unity` and presses Play.

## 8. Tests

| Tier | Class | Cases |
|---|---|---|
| Functional (PlayMode) | `HouseShellTests` | The house scene starts a session for level `house` with rooms `house-entry` and `house-great-room`, no zones and no doors, with no configuration error, and the scene holds no garbage bin or pantry; the player spawns at (0, 0, -11.7) facing north; rays from each room's center meet its walls at the interior bounds of rule 3.2 and its ceiling at 6.096 m; a ray north from the entry at y 4 crosses into the Great Room with nothing between; holding W from the spawn for 3 s carries the player into the Great Room; holding S from the spawn leaves the player in front of the closed front doors; walking into each Great Room wall leaves the player inside the interior bounds; a ray along the sun's reverse direction through each north window's center reaches the sky, and rays the same way through each pier's center and through a point below the sill hit the wall; a ray from the entry toward the front window's center reaches the sky |
| Functional (PlayMode) | `HouseLightTests` | The 48 Great Room downlights and the entry downlight exist at the positions of rule 3.7, as spot lights pointing straight down with range 9, intensity 10 and no shadows, and their trims glow; every light's enabled state, intensity and color are unchanged after 3 s of play |
| Functional (PlayMode) | `HouseFurnitureTests` | `EntryBench`, the four shoes and `EntryCoatRack` exist at the positions of rule 3.8, each with `FurnitureAuthoring` of its kind and label, one `BoxCollider` on layer `Environment` of its size, and no collider on its parts; each is an instance of its own prefab; the player walking west into the bench stops at its front |
| Functional (PlayMode) | `HouseTrimTests` | Every wall has a baseboard and a crown run on its room side, with no gap longer than the openings of rule 3.9.4; every run holds `TrimAuthoring` of its kind and room and has no collider; baseboards are 0.1334 m high and 0.019 m deep with their bottoms at y 0; crown runs touch the ceiling; the player walking along the Great Room's west wall for 3 s is not slowed by the baseboard |

## 9. Legs

### HOUSE-1: The entry and Great Room shell

1. Requires: LIGHT-1, PLR-3, HUD-1, SND-1, DOOR-2.
2. Build: rules 3.1 to 3.6; `HouseBuilder` (section 4) with `Assets/Art/Generated/House/Spandrel.asset` and `ArchGlass.asset`; `House.unity`, `HouseLevel.asset`, `HouseBalance.asset`; the shared `PlaygroundBuilder` helpers made `internal`.
3. Tests: `HouseShellTests`.
4. Done when: `node scripts/unity.mjs verify` passes.
5. Playground check: Open `House.unity` and press Play. The player stands in a small entry with closed double doors behind; walking north through the 8 ft doorway opens into the tall Great Room, where sunlight from the arched window high on the north wall falls on the floor.

### HOUSE-2: Recessed lights

1. Requires: HOUSE-1, LIGHT-2.
2. Build: rule 3.7.
3. Tests: `HouseLightTests`.
4. Done when: `node scripts/unity.mjs verify` passes.
5. Playground check: In `House.unity`, twelve recessed lights glow in the Great Room ceiling and light the floor evenly, and one lights the entry.

### HOUSE-3: The larger Great Room, the open entry and the grand front

1. Requires: HOUSE-2.
2. Build: rules 3.2 to 3.4, 3.5.2 and 3.7 as revised on 2026-12-30; the arched window, its spandrel and arch glass meshes and the doorway between the rooms are removed.
3. Tests: `HouseShellTests` and `HouseLightTests` for the revised rules.
4. Done when: `node scripts/unity.mjs verify` passes.
5. Playground check: Open `House.unity` and press Play. The tall entry opens straight into an 88 by 60 ft Great Room; three wide windows high on the north wall pour sunlight across the floor; grand double doors with a window above them close the entry behind the player.

### HOUSE-4: Entry furniture

1. Requires: HOUSE-3, FURN-1.
2. Build: rule 3.8; `FurnitureKind` values `BENCH`, `SHOE`, `COAT_RACK`; `HouseFurniture`; the `Bench`, `Shoe` and `CoatRack` prefabs.
3. Tests: `HouseFurnitureTests`.
4. Done when: `node scripts/unity.mjs verify` passes.
5. Playground check: In `House.unity`, a bench stands against the entry's west wall with two pairs of shoes under it and a coat rack above it; the player cannot walk through the bench.

### HOUSE-5: Baseboards and crown molding

1. Requires: HOUSE-3.
2. Build: rule 3.9; `TrimKind`, `TrimAuthoring`; `HouseTrim` and `Crown.asset`.
3. Tests: `HouseTrimTests`.
4. Done when: `node scripts/unity.mjs verify` passes.
5. Playground check: In `House.unity`, a baseboard runs along the floor of every wall and crown molding along every ceiling edge; walking along a wall never catches on the trim.

## Appendix: Implementation Progress

1. 2026-12-30, HOUSE-1: `HouseBuilder` builds `House.unity` with `House/GreatRoom` and `House/Entry`, the arched window with its two spandrels and half-disc glass (`Assets/Art/Generated/House/Spandrel.asset`, `ArchGlass.asset`), the closed front doors, the spawn, `HouseLevel.asset` and `HouseBalance.asset`, and adds the scene to the Editor's scene list. The house loads `Grid`, `Wall`, `Door`, `Glass` and `Frame` from `Assets/Art/Placeholder` as they are and wires only the scene's player instance (`PlaygroundBuilder.WirePlayerInstance`), so building the house changes no playground asset. `LevelConfig`'s setters are internal to `Golden.Config`, so `HouseBuilder` writes the level through `SerializedObject`. `PlayerTestSupport.Load(string scene)` loads any scene by name. `HouseShellTests` (7) pass; batch verify: EditMode 381 of 381, coverage lowest 100%, PlayMode 202 of 202, build passes.
2. 2026-12-30, HOUSE-2: Twelve Great Room downlights and the entry downlight under `Lighting`, each the playground's trim disc and spot light, the trims using `Emissive.mat` as it is. `Emissive.mat` had lost `_EMISSION` because URP turns the keyword off unless the emission mode is realtime direct, so `PlaygroundBuilder.EmissiveMaterial` and the committed material now use `RealtimeDirectEmission`, and the playground's fixtures glow again (lesson 28). `HouseLightTests` (2) pass; batch verify: EditMode 381 of 381, coverage lowest 100%, PlayMode 204 of 204, build passes.
3. 2026-12-30, HOUSE-3, HOUSE-4, HOUSE-5: One commit, because the three legs rebuild the same scene. `HouseBuilder` builds the 88 by 60 ft Great Room with its south wall open over the entry's width, the 20 ft entry, the 8 by 10 ft front doors with vertical pulls and `FrontWindow` above them, the three north windows (`Window` builds each frame and pane), and 49 downlights; `Spandrel.asset` and `ArchGlass.asset` are deleted. `HouseFurniture` writes `Bench`, `Shoe` and `CoatRack` prefabs and places them under `Furniture`. `HouseTrim` builds 17 runs under `Trim` from one span table, with the generated `Crown.asset`. The furniture and trim code was written by parallel agents against the revised rules and merged before the first build. House PlayMode tests 19 of 19 pass in the Editor; batch verify: EditMode 381 of 381, coverage lowest 100%, PlayMode 214 of 214, build passes.
