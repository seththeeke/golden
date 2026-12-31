# House Graybox

Status: Approved, 2026-12-30.

Builds the production house, room by room, as primitive geometry that functions in play before any Blender model is layered on. The house is its own scene, `House.unity`, with its own level and balance assets, the same player, HUD, pause menu and audio as the playground, and no new gameplay code. The floor plan is `docs/level-design.excalidraw`, with the top of the drawing north. The house is built like a real house: the shell first, then each component. A tall entry opens north, with no wall between, into the Great Room, an 88 by 60 ft room. Both have 20 ft ceilings. Three wide windows fill the upper half of the Great Room's north wall, and recessed lights fill both ceilings. The entry's front is a pair of grand closed double doors under a window. The entry holds a bench with shoes under it and a coat rack on the wall above it, low-fidelity pieces that Blender models replace. Baseboards and crown molding run around every wall. A stone fireplace with a chimney to the ceiling fills the north wall's center, between tall windows above and lower windows below on each side. A living room on a carpet faces the fireplace: three couches in a U with lamp end tables at its corners, a square coffee table and a long table with stools behind. Four placeholder doors lead off the Great Room, the pantry and the deposit bin stand in its south-west corner, and a placeholder dog greets the player past the entry. Pictures, a painting, a mirror and chandeliers dress the walls and ceilings. The house has no hair yet.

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
6. `HOUSE-6`: rules 3.4 and 3.10 to 3.12 as revised on 2026-12-31: the fireplace, the lower windows, the four door placeholders, the pantry and deposit bin, the stronger sunlight and the softer recessed lights.
7. `HOUSE-7`: the living room furniture (rule 3.13).
8. `HOUSE-8`: the dressing (rule 3.14).
9. Out of scope: hair zones, working doors to other rooms, the other rooms of the drawing, window and door casings, the house's own balance values (`22-balance-simulator.md`), the release build's scene list, and Blender models (`24-house-dressing.md`).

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

### 3.4 The North Wall: Windows and Fireplace

1. Two high windows, `NorthWindowWest` and `NorthWindowEast`, sit in the north wall's upper half: each 28 ft wide (8.5344 m), from a sill at 10 ft (3.048 m) to a head at 19 ft (5.7912 m), at x -13.1064 to -4.572 and 4.572 to 13.1064.
2. Two low windows, `NorthLowWindowWest` and `NorthLowWindowEast`, sit directly below them at the same x ranges, from a sill at 2 ft (0.6096 m) to a head at 8 ft (2.4384 m).
3. Each window's glass is `Glass.mat`, 0.02 m thick at the wall's center plane, with no collider and no shadow. Each frame is `Frame.mat`, 0.06 m bars 0.1 m deep: a sill, a head, two jambs and three mullions dividing the window into four equal panes, casting shadows, with no collider.
4. The north wall is built as `WallNorthBase` below the low sills, `WallNorthBand` between the low heads and the high sills, `WallNorthUpper` above the high heads, and on each side a return between the side wall and the windows (`WallNorthReturnWest`, `WallNorthReturnEast`) from 0.6096 to 5.7912 m; between the windows the wall is solid from x -4.572 to 4.572 (`WallNorthCenter`) from 0.6096 to 5.7912 m.
5. The fireplace stands against the wall's center, under `GreatRoom/Fireplace`, in `Stone.mat` (`#9E9A94`), with colliders on layer `Environment`:
   1. The base, 12 ft wide (x -1.8288 to 1.8288) and 8 ft high (2.4384 m), protrudes 2 ft (to z 8.5344). It is built as `BaseWest` and `BaseEast` beside a 5 by 3.5 ft firebox opening (x -0.762 to 0.762, up to 1.0668 m) and `BaseLintel` above it. The firebox's back and floor, `Firebox`, are `Soot.mat` (`#1E1A18`), 0.4 m behind the base's face.
   2. `Mantel`, a shelf 13 ft wide (x -1.9812 to 1.9812), 0.0762 m thick and 0.7 m deep from the wall, sits on top of the base.
   3. `Chimney`, 6 ft wide (x -0.9144 to 0.9144), rises from the base's top to the ceiling and protrudes 16 in (to z 8.7376).
   4. `Hearth`, a landing of `Tile.mat` (`#BFB8AE`) 14 ft wide (x -2.1336 to 2.1336) and 4 ft deep (z 7.3152 to 8.5344), 0.02 m thick on the floor, with no collider, lies in front of the base.
6. Sunlight enters through all four windows and falls across the Great Room's floor.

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
2. The entry's downlights are those of rule 3.10.4.
3. Each is the playground's downlight: a 0.2 m `Emissive.mat` trim disc that casts no shadow and a child spot light pointing straight down, warm white `#FFD9A8`, realtime, no shadows, with the angles, range, intensity and trim of rule 3.10.2.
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
4. Runs are straight and stop at openings: the baseboard stops at the front doorway and at the opening between the entry and the Great Room; the crown runs the full length of each wall above the windows, doors and the front door, and stops at the opening between the rooms and at the chimney; the baseboard also stops at the fireplace base. Runs meet square at inside corners and end square at the outside corners where the entry's side walls meet the Great Room's south wall.
5. Each run is a child of the root `Trim`, named `<Room>Baseboard<Wall>` or `<Room>Crown<Wall>` with a numbered suffix when a wall has more than one run (for example `GreatRoomBaseboardSouth1`), and holds `TrimAuthoring` with its kind and room id.

### 3.10 Daylight, Recessed Lights and Bloom

1. The house's sun is the playground's sun turned lower and toward the room: rotation (24, 160, 0), intensity 2.6, so light through the high windows reaches the room's middle.
2. The recessed lights spread wider and softer: every downlight's spot angle is 170 and inner angle 150, range 10 and intensity 6, so each lights the top of the walls with no bright scallops. Their trims use `HouseEmissive.mat`, emission `#FFE2B8` at HDR intensity 0.5 (the color times 2^0.5).
3. The house's global volume uses `Assets/Config/House/HouseVolume.asset`, a copy of the playground's profile with bloom threshold 1.4 and intensity 0.15.
5. The house's trilight ambient is brighter than the playground's, sky `#9AA0A8`, equator `#8A8276`, ground `#4A4238`, standing in for the light a real room bounces onto its ceiling and upper walls.
4. The entry has two downlights, `EntryDownlightWest` and `EntryDownlightEast`, at (-1.1, 6.076, -10.8204) and (1.1, 6.076, -10.8204), on each side of the chandelier (rule 3.14).

### 3.11 Door Placeholders

1. Four closed door placeholders stand in the Great Room's side walls where the floor plan's doors are: `DoorKitchen` (west wall, z -0.8), `DoorWestHall` (west wall, z 5.5), `DoorMasterBedroom` (east wall, z -2.6) and `DoorEastHall` (east wall, z 6.1).
2. Each is a 3 by 8 ft opening (0.9144 m wide along z, 2.4384 m high) through its wall, filled by a fixed leaf 0.05 m thick in `Door.mat` centered in the wall, with a pull in `Frame.mat` on the room side, and a casing of three 0.08 m `Frame.mat` bars (two sides and a head) 0.02 m proud of the wall's room face, without colliders. The leaf blocks the player and the focus ray. None is a `DoorStation`.
3. Baseboards stop at each opening; crown molding runs over it.

### 3.12 Pantry and Deposit Bin

1. `Stations` holds the playground's `GarbageBin.prefab` and `Pantry.prefab`, unchanged, with the pantry's `PantryPanel`, wired as in the playground. The bin stands at (-8.03, 0, -7.62) and the pantry at (-10.18, 0, -7.66), the floor plan's diamond and ellipse, both facing north into the room.
2. The house's balance profile is the playground's, so the pantry's items, prices and bin payouts are the playground's.

### 3.13 Living Room Furniture

1. The living room faces the fireplace under the root `Furniture`, each piece furniture of rule 3.8.1, with its own prefab:

| Kind | Prefab | Size (x, y, z) | Material |
|---|---|---|---|
| `COUCH` | `Couch` (the playground's) | 2.2 by 0.9 by 0.9 m | `Fabric.mat` |
| `END_TABLE` | `EndTable` | 0.6 by 0.55 by 0.6 m | `Wood.mat` |
| `LAMP` | `Lamp` | 0.3 by 0.65 by 0.3 m: a base, a stem and a shade | `Frame.mat` base and stem, `LampShade.mat` (`#E8DCC0`) shade |
| `COFFEE_TABLE` | `SquareCoffeeTable` | 1.0668 by 0.425 by 1.0668 m (3.5 ft square) | `Wood.mat` |
| `LONG_TABLE` | `LongTable` | 2.2 by 0.9144 by 0.4 m (counter height) | `DarkWood.mat` |
| `STOOL` | `Stool` | 0.35 by 0.6604 by 0.35 m (26 in seat) | `DarkWood.mat` |

2. The couches form a U open to the fireplace: `CouchSouth` at (0, 0, -0.6) facing north; `CouchWest` at (-1.55, 0, 0.95) facing east; `CouchEast` at (1.55, 0, 0.95) facing west.
3. `EndTableWest` and `EndTableEast` stand in the U's two corners at (-1.55, 0, -0.6) and (1.55, 0, -0.6), each with a lamp (`LampWest`, `LampEast`) centered on its top.
4. `CoffeeTable` stands in the U's middle at (0, 0, 0.95).
5. `LongTable` stands directly behind `CouchSouth`, its length matching the couch's, at (0, 0, -1.3); `Stool1` to `Stool3` stand on its south side at x -0.7, 0 and 0.7, z -1.75.
6. Every piece stands on the carpet (rule 3.14).

### 3.14 Dressing

1. Each dressing piece is a root under `Decor`, named as below, holding `DecorAuthoring` with its kind and room id, built of primitives so a Blender model replaces it kind by kind. Floor-standing pieces (the fireplace tools and the dog) hold one `BoxCollider` on layer `Environment` around their parts; the others hold no collider. Parts have no colliders and cast shadows.
2. `Carpet` (`CARPET`): 20 by 16 ft (6.096 by 4.8768 m) and 0.015 m thick, centered at (0, 0, 0.5), in `Carpet.mat` (`#7A5C4A`).
3. `FireplacePainting` (`PAINTING`): 4.5 by 3.5 ft (1.3716 by 1.0668 m) and 0.05 m deep, on the chimney's face centered at y 4.2672 (14 ft), with a 0.06 m `Frame.mat` border and a `Canvas.mat` (`#6E8B74`) face.
4. `EntryMirror` (`MIRROR`): 2 by 5.5 ft (0.6096 by 1.6764 m), its bottom 0.15 m above the floor, on the entry's east wall opposite the bench, centered at z -10.8204, a `Mirror.mat` (`#C9D3D8`, smoothness 0.95, metallic 1) face in a 0.05 m `Frame.mat` border, 0.04 m deep.
5. `EntryChandelier` (`CHANDELIER`): hangs from the entry ceiling's center (0, 6.096, -10.8204) on a 1.2 m rod; two tiers of rings (0.9 and 0.6 m across) with eight arms, in `Frame.mat`, with no light and no emission.
6. `RingChandelier1` to `RingChandelier4` (`RING_CHANDELIER`): at x -6.7056 and 6.7056, z -3.048 and 3.048 (south-west first, then south-east, north-west, north-east), each a 1.2 m ring in `Frame.mat` hung 2.4 m below the ceiling by three cables, carrying 12 `HouseEmissive.mat` bulbs and one point light at the ring's center: warm white, range 8, intensity 3, no shadows.
7. `FireplaceTools` (`FIREPLACE_TOOLS`): a stand 0.3 by 0.8 by 0.3 m on the floor east of the base at (2.25, 0, 8.3), with a base plate, a post, a top bar and three hanging tools, in `Frame.mat`.
8. `Dog` (`DOG`): a placeholder dog of boxes (body, head, snout, ears, four legs, tail), about 0.9 m long and 0.65 m high, in `DogCoat.mat` (`#C8914A`), standing past the entry on the left at (-2.8, 0, -8.2), facing south-east toward the player coming in.
9. Pictures (`PICTURE`), `Picture<Wall><n>`: framed rectangles 0.03 m deep in a 0.05 m `Frame.mat` border with a `Canvas.mat` face, centered 1.6 m above the floor (5.25 ft), hung where the walls are bare: on the Great Room's west and east walls between and beside the doors, and on its south wall on each side of the entry opening, at least 0.3 m from any door casing, window or wall end. The progress appendix lists each one's position and size.

## 4. Types

`Golden.Runtime` gains the trim identity and three furniture kinds; neither changes any rule:

```csharp
// Scripts/Runtime/Furniture/FurnitureKind.cs: appends BENCH, SHOE, COAT_RACK after DRESSER, then END_TABLE, LAMP, LONG_TABLE, STOOL.

// Scripts/Runtime/Architecture/DecorKind.cs: CARPET, PAINTING, PICTURE, MIRROR, CHANDELIER, RING_CHANDELIER, FIREPLACE_TOOLS, DOG.
// Scripts/Runtime/Architecture/DecorAuthoring.cs: Kind, RoomId and internal Configure(DecorKind, string), as TrimAuthoring.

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

    // Scripts/Editor/HouseLiving.cs: writes rule 3.13's prefabs and places the living room under the root Furniture, after HouseFurniture.
    internal static class HouseLiving
    {
        internal static void Build(Scene scene);
    }

    // Scripts/Editor/HouseDecor.cs: builds rule 3.14's pieces under the root Decor, and the ring chandeliers' lights.
    internal static class HouseDecor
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
| `Stations` | `GarbageBin`, `Pantry` (rule 3.12) |
| `PantryPanel` | The pantry's UIDocument and `PantryPanel` |
| `Decor` | Rule 3.14's pieces |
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
| Functional (PlayMode) | `HouseLightTests` | The 48 Great Room downlights and the two entry downlights exist at the positions of rules 3.7 and 3.10, as spot lights pointing straight down with the angles, range and intensity of rule 3.10.2 and no shadows, and their trims glow; the sun and the volume's bloom hold rule 3.10's values; every light's enabled state, intensity and color are unchanged after 3 s of play |
| Functional (PlayMode) | `HouseFurnitureTests` | `EntryBench`, the four shoes and `EntryCoatRack` exist at the positions of rule 3.8, each with `FurnitureAuthoring` of its kind and label, one `BoxCollider` on layer `Environment` of its size, and no collider on its parts; each is an instance of its own prefab; the player walking west into the bench stops at its front |
| Functional (PlayMode) | `HouseFireplaceTests` | The fireplace's parts hold rule 3.4.5's bounds with colliders on `Environment`; a ray north into the firebox opening reaches the firebox; the hearth lies on the floor with no collider; the chimney reaches the ceiling; sunlight passes each of the four windows and stops at the center wall |
| Functional (PlayMode) | `HouseDoorTests` | The four door placeholders stand in their walls at rule 3.11's positions, each leaf blocks the focus ray and the player, and the casings and pulls hold no collider |
| Functional (PlayMode) | `HouseStationTests` | The garbage bin and the pantry stand at rule 3.12's positions facing north with their station components, the pantry's panel exists, and focusing the bin shows its prompt |
| Functional (PlayMode) | `HouseLivingTests` | Every piece of rule 3.13 exists at its position and facing with `FurnitureAuthoring` of its kind and its root name as label, one `BoxCollider` of its size on layer `Environment`, and collider-less parts; each lamp's collider rests on its end table's top; the player walking north from the entry stops at the stools |
| Functional (PlayMode) | `HouseDecorTests`, `HouseHangingTests` | Every piece of rule 3.14 exists at its position with `DecorAuthoring` of its kind and room; only the fireplace tools and the dog hold a collider; the four ring chandeliers each hold one point light of range 8 and intensity 3 with no shadows, and the entry chandelier none; the painting lies on the chimney's face; every picture lies on a wall face clear of doors and windows; the player walking into the dog stops |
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

### HOUSE-6: Fireplace, lower windows, doors, stations and light

1. Requires: HOUSE-5.
2. Build: rules 3.4, 3.10, 3.11 and 3.12; `Stone.mat`, `Soot.mat`, `Tile.mat`, `HouseEmissive.mat`, `HouseVolume.asset`; trim runs broken at the doors and around the fireplace base.
3. Tests: `HouseShellTests`, `HouseLightTests` and `HouseTrimTests` for the revised rules; the house holds the garbage bin and the pantry.
4. Done when: `node scripts/unity.mjs verify` passes.
5. Playground check: In `House.unity`, a stone fireplace rises to the ceiling between tall and low windows; sunlight reaches the room's middle; four closed doors line the side walls; the pantry and the bin stand in the south-west corner and work as in the playground.

### HOUSE-7: Living room furniture

1. Requires: HOUSE-6.
2. Build: rule 3.13; `FurnitureKind` values `END_TABLE`, `LAMP`, `LONG_TABLE`, `STOOL`; `HouseLiving`; its prefabs.
3. Tests: `HouseLivingTests`.
4. Done when: `node scripts/unity.mjs verify` passes.
5. Playground check: three couches in a U face the fireplace around a square coffee table, with lamps on the corner end tables and a long table with stools behind.

### HOUSE-8: Dressing

1. Requires: HOUSE-6.
2. Build: rule 3.14; `DecorKind`, `DecorAuthoring`; `HouseDecor`.
3. Tests: `HouseDecorTests`.
4. Done when: `node scripts/unity.mjs verify` passes.
5. Playground check: a carpet under the living room, a painting over the mantel, pictures on the walls, a mirror and an unlit chandelier in the entry, four ring chandeliers glowing over the Great Room, fireplace tools by the hearth, and a dog waiting left of the entry.

## Appendix: Implementation Progress

1. 2026-12-30, HOUSE-1: `HouseBuilder` builds `House.unity` with `House/GreatRoom` and `House/Entry`, the arched window with its two spandrels and half-disc glass (`Assets/Art/Generated/House/Spandrel.asset`, `ArchGlass.asset`), the closed front doors, the spawn, `HouseLevel.asset` and `HouseBalance.asset`, and adds the scene to the Editor's scene list. The house loads `Grid`, `Wall`, `Door`, `Glass` and `Frame` from `Assets/Art/Placeholder` as they are and wires only the scene's player instance (`PlaygroundBuilder.WirePlayerInstance`), so building the house changes no playground asset. `LevelConfig`'s setters are internal to `Golden.Config`, so `HouseBuilder` writes the level through `SerializedObject`. `PlayerTestSupport.Load(string scene)` loads any scene by name. `HouseShellTests` (7) pass; batch verify: EditMode 381 of 381, coverage lowest 100%, PlayMode 202 of 202, build passes.
2. 2026-12-30, HOUSE-2: Twelve Great Room downlights and the entry downlight under `Lighting`, each the playground's trim disc and spot light, the trims using `Emissive.mat` as it is. `Emissive.mat` had lost `_EMISSION` because URP turns the keyword off unless the emission mode is realtime direct, so `PlaygroundBuilder.EmissiveMaterial` and the committed material now use `RealtimeDirectEmission`, and the playground's fixtures glow again (lesson 28). `HouseLightTests` (2) pass; batch verify: EditMode 381 of 381, coverage lowest 100%, PlayMode 204 of 204, build passes.
3. 2026-12-30, HOUSE-3, HOUSE-4, HOUSE-5: One commit, because the three legs rebuild the same scene. `HouseBuilder` builds the 88 by 60 ft Great Room with its south wall open over the entry's width, the 20 ft entry, the 8 by 10 ft front doors with vertical pulls and `FrontWindow` above them, the three north windows (`Window` builds each frame and pane), and 49 downlights; `Spandrel.asset` and `ArchGlass.asset` are deleted. `HouseFurniture` writes `Bench`, `Shoe` and `CoatRack` prefabs and places them under `Furniture`. `HouseTrim` builds 17 runs under `Trim` from one span table, with the generated `Crown.asset`. The furniture and trim code was written by parallel agents against the revised rules and merged before the first build. House PlayMode tests 19 of 19 pass in the Editor; batch verify: EditMode 381 of 381, coverage lowest 100%, PlayMode 214 of 214, build passes.
4. 2026-12-31, HOUSE-6, HOUSE-7, HOUSE-8: One commit, because the three legs rebuild the same scene; six parallel agents wrote `HouseNorthWall`, `HouseSideWalls` with the `HouseTrim` breaks, `HouseLighting` and `HouseStations`, `HouseLiving`, `HouseDecor`, and `HouseHanging`, and `HouseBuilder` calls each. `Couch.prefab` faces local -z (`docs/specs/14-furniture.md`), so `CouchSouth`, `CouchWest` and `CouchEast` stand at yaw 180, -90 and 90 to face the fireplace. `HouseVolume.asset` copies each playground override into its own sub-asset so the two profiles share none. After the first captures, the downlights' cones widened to 170 and 150 and rule 3.10.5's ambient was added, because at 150 and 110 the upper walls and the ceiling still fell into a dark band. House PlayMode tests 50 of 50 pass in the Editor; batch verify: EditMode 381 of 381, coverage lowest 100%, PlayMode 245 of 245, build passes. The pictures (Great Room, centers at y 1.6; west and east walls give z, the south wall x):

| Picture | Wall | Along | Width by height (m) |
|---|---|---|---|
| `PictureWest1` | West | -5.0 | 1.5 by 1.0 |
| `PictureWest2` | West | 2.35 | 1.2 by 0.9 |
| `PictureWest3` | West | 7.6 | 0.8 by 1.0 |
| `PictureEast1` | East | -6.1 | 1.5 by 1.0 |
| `PictureEast2` | East | 1.75 | 1.2 by 0.9 |
| `PictureEast3` | East | 7.9 | 0.6 by 0.8 |
| `PictureSouth1` | South | -6.0 | 1.5 by 1.0 |
| `PictureSouth2` | South | -3.3 | 0.8 by 1.0 |
| `PictureSouth3` | South | 3.3 | 0.8 by 1.0 |
| `PictureSouth4` | South | 6.0 | 1.5 by 1.0 |
