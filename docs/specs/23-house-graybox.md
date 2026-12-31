# House Graybox

Status: Approved, 2026-12-30.

Builds the production house, room by room, as primitive geometry that functions in play before any Blender model is layered on. The house is its own scene, `House.unity`, with its own level and balance assets, the same player, HUD, pause menu and audio as the playground, and no new gameplay code. The floor plan is `docs/level-design.excalidraw`, with the top of the drawing north. This revision builds the first two rooms like a real house is framed: the shell first, then each component. A small entry hall leads north into the Great Room, a 44 by 30 ft room with a 20 ft ceiling, an arched window high on its north wall and recessed lights in its ceiling. The entry's front is a pair of closed double doors. The house has no hair, no garbage bin, no pantry and no doors to other rooms yet.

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

## 2. Scope

1. `HOUSE-1`: `House.unity`, `HouseLevel.asset`, `HouseBalance.asset`, `HouseBuilder`, and the shell of the entry and the Great Room: floors, walls, ceilings, the doorway between them, the arched window, the closed front doors and the spawn.
2. `HOUSE-2`: the recessed lights of the entry and the Great Room.
3. Out of scope: hair zones, the garbage bin and the pantry, doors to other rooms, the other rooms of the drawing, furniture, the house's own balance values (`22-balance-simulator.md`), the release build's scene list, and Blender models (`24-house-dressing.md`).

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
| `house-entry` | `Entry` | -1.9812 to 1.9812 (13 ft) | -8.1248 to -4.772 (11 ft) | 3.048 m (10 ft) |
| `house-great-room` | `Great Room` | -6.7056 to 6.7056 (44 ft) | -4.572 to 4.572 (30 ft) | 6.096 m (20 ft) |

1. The entry sits south of the Great Room, centered on it, its north edge against the Great Room's south wall.
2. The Great Room's south wall rises the full 6.096 m; the entry's ceiling slab meets it on its south face.

### 3.3 The Doorway and the Front Doors

1. A doorway joins the entry to the Great Room through the Great Room's south wall: 8 ft wide (x -1.2192 to 1.2192) and 9 ft high (2.7432 m), with no door. The wall above it is a lintel to the full ceiling height.
2. The entry's south wall holds the front doorway: 6 ft wide (x -0.9144 to 0.9144) and 8 ft high (2.4384 m), the drawing's two-door spawn opening.
3. Two door leaves, `FrontDoorWest` and `FrontDoorEast`, fill the front doorway, each 0.9144 m wide, 2.4384 m high and 0.06 m thick, centered in the wall at z -8.2248, with `Door.mat`. Each has a 0.12 by 0.03 by 0.03 m handle in `Frame.mat` at y 1.0, 0.1 m from the meeting edge, on the inside face, without a collider.
4. The front doors are fixed geometry, not `DoorStation`s. They stay closed, take no focus prompt and block the player.

### 3.4 The Arched Window

1. One window, `ArchWindow`, is centered on the Great Room's north wall at x 0: 12 ft wide (x -1.8288 to 1.8288). Its sill is at 10 ft (3.048 m); its sides rise straight to the spring line at 13 ft (3.9624 m); a half-circle of radius 6 ft (1.8288 m), centered at (0, 3.9624) on the wall, closes it at a crown of 19 ft (5.7912 m).
2. The wall around it is built as pieces: `WallNorthLower` below the sill across the full wall; `WallNorthWest` and `WallNorthEast` beside the window from the sill to the ceiling; `WallNorthTop` above the crown; and `SpandrelWest` and `SpandrelEast`, the two curved pieces between the half-circle and the window's bounding rectangle. Each spandrel is a mesh extruded through the wall's 0.2 m from a fan of the rectangle's outer top corner to 16 points on the quarter arc, saved as `Assets/Art/Generated/House/Spandrel.asset`, with a `MeshCollider` and shadows on; the east spandrel is the west one mirrored.
3. The glass is `Glass.mat`, 0.02 m thick at the wall's center plane: a rectangle from the sill to the spring line and a half-disc mesh of 32 segments above it, `Assets/Art/Generated/House/ArchGlass.asset`. The glass casts no shadow and has no collider.
4. The frame is `Frame.mat`, 0.06 m bars 0.1 m deep: a sill bar, two jambs from the sill to the spring line, a transom at the spring line, a center mullion from the sill to the crown, and the arch as 16 straight bars along the half-circle. The frame casts shadows and has no collider.
5. The window looks north to the sun in the north-west, so sunlight enters through it and falls on the Great Room's floor.

### 3.5 Daylight and Spawn

1. The house's root `Lighting` is `PlaygroundBuilder.BuildSun`'s: the same sun, sky, ambient light and post-processing `Volume` as the playground.
2. The player spawns in the entry at (0, 0, -7.4), facing north toward the Great Room.

### 3.6 The Level

1. `HouseLevel.asset` is level `house`, display name `House`, save slot `house`, with the two rooms of rule 3.2, the playground's starting tool (tweezers) and container (the small bag), and 0 starting coins.
2. `HouseBalance.asset` references the same player, hair world, equipment, container, economy and market assets as `PlaygroundBalance` until `22-balance-simulator.md` tunes the house.
3. The house has no zone registry and no door registry, so its session has no zones and no doors, and the HUD shows `Clean 100%`.
4. `GameRoot.consumers` binds every `IGameRootConsumer` under the roots `Player`, `Hud`, `PauseMenu` and `Audio`, in that order.

### 3.7 Recessed Lights

1. The Great Room has twelve recessed downlights, `GreatRoomDownlight01` to `GreatRoomDownlight12`, in rows of four at z -3.048, 0 and 3.048 (south row first), x -5.0292, -1.6764, 1.6764 and 5.0292 (west first), each 0.02 m below the ceiling at y 6.076.
2. The entry has one, `EntryDownlight`, at (0, 3.028, -6.4484).
3. Each is the playground's downlight: a 0.2 m `Emissive.mat` trim disc that casts no shadow and a child spot light pointing straight down, warm white `#FFD9A8`, realtime, no shadows, spot angle 100 and inner angle 60. Great Room lights have range 9 and intensity 10; the entry light has range 5 and intensity 4.
4. No component switches, dims or animates a light (`docs/specs/15-lighting.md` rule 3.3.2).

## 4. Types

None in `Golden.Core`, `Golden.Config` or `Golden.Runtime`. `HouseBuilder` is an Editor builder:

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
}
```

`PlaygroundBuilder`'s helpers that the house shares become `internal`: `BuildHud`, `BuildPauseMenu`, `BuildAudio`, `BuildSun`, `WirePlayer`, `SetFields`, `Box`, `Shell`, `LitMaterial`, `GridMaterial`, `GlassMaterial`, `FrameMaterial`, `EmissiveMaterial`, `Fixture`, `AddLight`, `Glow`, `Part`, `Hex` and `EnvironmentLayer`, and `WireConsumers` takes its root names as a parameter. Their behavior in the playground does not change.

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
| `House` | `Entry` and `GreatRoom`, each holding its floor, walls and ceiling; `GreatRoom/ArchWindow` holding the glass and frame; `Entry/FrontDoorWest` and `Entry/FrontDoorEast` |
| `Lighting` | `Sun`, `Volume`, the downlights of rule 3.7 |
| `Hud`, `PauseMenu`, `Audio` | As in the playground |

`House.unity` is added to the Editor's scene list after `Playground.unity`, so PlayMode tests load it by name. `BuildPlayer.Development` keeps its scene list.

## 7. Playground

None. The playground does not change; the house is a second consumer of the same code (`docs/standards/game-architecture.md` section 5.5). The owner opens `Assets/Scenes/House/House.unity` and presses Play.

## 8. Tests

| Tier | Class | Cases |
|---|---|---|
| Functional (PlayMode) | `HouseShellTests` | The house scene starts a session for level `house` with rooms `house-entry` and `house-great-room`, no zones and no doors, with no configuration error, and the scene holds no garbage bin or pantry; the player spawns at (0, 0, -7.4) facing north; rays from each room's center meet its walls at the interior bounds of rule 3.2 and its ceiling at its ceiling height; holding W from the spawn for 3 s carries the player through the doorway into the Great Room; holding S from the spawn leaves the player in front of the closed front doors; walking into each Great Room wall for 2 s leaves the player inside the interior bounds; a ray along the sun's reverse direction through the window's center at y 3.5 reaches the sky, and so does one through (0, 5.5) inside the arch; rays the same way through (1.6, 5.6) in the east spandrel, through (3.0, 3.5) beside the window and through (0, 2.0) below the sill hit the wall |
| Functional (PlayMode) | `HouseLightTests` | The twelve Great Room downlights and the entry downlight exist at the positions of rule 3.7, as spot lights pointing straight down with their ranges, intensities and no shadows; every light's enabled state, intensity and color are unchanged after 3 s of play |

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

## Appendix: Implementation Progress

1. 2026-12-30, HOUSE-1: `HouseBuilder` builds `House.unity` with `House/GreatRoom` and `House/Entry`, the arched window with its two spandrels and half-disc glass (`Assets/Art/Generated/House/Spandrel.asset`, `ArchGlass.asset`), the closed front doors, the spawn, `HouseLevel.asset` and `HouseBalance.asset`, and adds the scene to the Editor's scene list. The house loads `Grid`, `Wall`, `Door`, `Glass` and `Frame` from `Assets/Art/Placeholder` as they are and wires only the scene's player instance (`PlaygroundBuilder.WirePlayerInstance`), so building the house changes no playground asset. `LevelConfig`'s setters are internal to `Golden.Config`, so `HouseBuilder` writes the level through `SerializedObject`. `PlayerTestSupport.Load(string scene)` loads any scene by name. `HouseShellTests` (7) pass; batch verify: EditMode 381 of 381, coverage lowest 100%, PlayMode 202 of 202, build passes.
2. 2026-12-30, HOUSE-2: Twelve Great Room downlights and the entry downlight under `Lighting`, each the playground's trim disc and spot light, the trims using `Emissive.mat` as it is. `Emissive.mat` had lost `_EMISSION` because URP turns the keyword off unless the emission mode is realtime direct, so `PlaygroundBuilder.EmissiveMaterial` and the committed material now use `RealtimeDirectEmission`, and the playground's fixtures glow again (lesson 28). `HouseLightTests` (2) pass; batch verify: EditMode 381 of 381, coverage lowest 100%, PlayMode 204 of 204, build passes.
