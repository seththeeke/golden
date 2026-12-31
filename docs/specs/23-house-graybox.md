# House Graybox

Status: Approved, 2026-12-30.

Builds the production house, room by room, as primitive geometry that functions in play before any Blender model is layered on. The house is its own scene, `House.unity`, with its own level and balance assets, the same player, HUD, pause menu and audio as the playground, and no new gameplay code. The floor plan is `docs/level-design.excalidraw`, with the top of the drawing north. The house is built like a real house: the shell first, then each component. A tall entry opens north, with no wall between, into the Great Room, an 88 by 60 ft room. Both have 20 ft ceilings. Three wide windows fill the upper half of the Great Room's north wall, and recessed lights fill both ceilings. The entry's front is a pair of grand closed double doors under a window. The entry holds a bench with shoes under it and a coat rack on the wall above it, low-fidelity pieces that Blender models replace. Baseboards and crown molding run around every wall. A stone fireplace with a chimney to the ceiling fills the north wall's center, between tall windows above and lower windows below on each side. A living room on a carpet faces the fireplace: three couches in a U with lamp end tables at its corners, a square coffee table and a long table with stools behind. Four placeholder doors lead off the Great Room, the pantry and the deposit bin stand in its south-west corner, and a placeholder dog greets the player past the entry. Pictures, a painting, a mirror and chandeliers dress the walls and ceilings. West of the Great Room, through a working door, is an open kitchen with an island, appliances and a round table; east of it, through a working door, is the master suite: a bedroom with a king bed, a luxury bathroom and a walk-in closet. The Great Room starts buried in hair, piled to the upper windows on its east side and thinning toward the kitchen door, so the first path leads west.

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
9. `HOUSE-11`: the kitchen (rule 3.18).
10. `HOUSE-12`: the master bedroom, bathroom and closet (rule 3.19).
11. `HOUSE-13`: working doors to the kitchen and the master suite (rule 3.20).
12. `HOUSE-14`: the Great Room's starting hair (rule 3.21).
13. Out of scope: hair outside the Great Room, room unlocks, the garage, the other rooms of the drawing, window and door casings, the house's own balance values (`22-balance-simulator.md`), the release build's scene list, and Blender models (`24-house-dressing.md`).

## 3. Rules

### 3.1 Units and Placement

1. The house is built in meters from feet at 1 ft = 0.3048 m. Every size below is given in feet with its meter value.
2. World +z is north and +x is east. The origin is the floor point on the Great Room's center line (x 0) 9.144 m north of its south wall; every floor top is at y 0.
3. Every wall is 0.2 m thick and stands outside the room's interior bounds, so the interior sizes are clear sizes. Floors and ceilings are 0.2 m slabs below the floor top and above the ceiling height.
4. Every floor, wall, ceiling, frame and door part is a primitive on layer `Environment` with a collider, except where a rule says otherwise. Walls and ceilings cast shadows (`docs/specs/15-lighting.md` rule 3.1.4).
5. Floors use `Grid.mat`; walls and ceilings use `Wall.mat` (`#B5B5B5`), the playground's materials.

### 3.2 Rooms

| Room id | Display name | Interior x | Interior z | Ceiling |
|---|---|---|---|---|
| `house-entry` | `Entry` | -1.9812 to 1.9812 (13 ft) | -12.4968 to -9.144 (11 ft) | 6.096 m (20 ft) |
| `house-great-room` | `Great Room` | -10.668 to 10.668 (70 ft) | -9.144 to 5.4864 (48 ft) | 6.096 m (20 ft) |

1. The entry sits south of the Great Room, centered on it. Its side walls run from its front wall to the Great Room's south wall.
2. The Great Room's south wall (rule 3.16) is open across the entry's full width (x -1.9812 to 1.9812) from floor to ceiling, so the entry and the Great Room are one space with no doorway, lintel or step between them. The floor and ceiling run unbroken through the opening.
3. The ceilings of both rooms are at 6.096 m.

### 3.3 The Front Doors and the Window Above Them

1. The entry's front wall holds the front doorway: 8 ft wide (x -1.2192 to 1.2192) and 10 ft high (3.048 m).
2. Two door leaves, `FrontDoorWest` and `FrontDoorEast`, fill it, each 1.2192 m wide, 3.048 m high and 0.08 m thick, centered in the wall at z -12.5968, with `Door.mat`. Each has a vertical pull, 0.03 by 0.45 by 0.03 m in `Frame.mat`, centered at y 1.1 and 0.12 m from the meeting edge, on the inside face, without a collider.
3. The front doors are fixed geometry, not `DoorStation`s. They stay closed, take no focus prompt and block the player.
4. `FrontWindow` sits above the doors, 8 ft wide (x -1.2192 to 1.2192), from 11 ft (3.3528 m) to 18 ft (5.4864 m). Its glass is `Glass.mat`, 0.02 m thick at the wall's center plane, with no collider and no shadow, behind the solid stop of rule 3.4.4. Its frame is `Frame.mat`, 0.06 m bars 0.1 m deep: a sill, a head, two jambs and one center mullion, casting shadows, with no collider.
5. The front wall is built as `FrontWallWest` and `FrontWallEast` beside the door and window, full height; `FrontWallMiddle` between the door head and the window sill; and `FrontWallTop` above the window.

### 3.4 The North Wall: Windows and Fireplace

1. The north wall's room face is at z 5.4864; the wall is 0.2 m thick.
2. Two high windows, `NorthWindowWest` and `NorthWindowEast`, each 23.5 ft wide (7.1628 m), at x -10.3632 to -3.2004 and 3.2004 to 10.3632, from a sill at 10 ft (3.048 m) to a head at 19 ft (5.7912 m).
3. Two low windows, `NorthLowWindowWest` and `NorthLowWindowEast`, sit directly below them at the same x ranges, from a sill at 2 ft (0.6096 m) to a head at 8 ft (2.4384 m).
4. Each window's glass is `Glass.mat`, 0.02 m thick at the wall's center plane, with no collider and no shadow. Each frame is `Frame.mat`, 0.06 m bars 0.1 m deep: a sill, a head, two jambs and three mullions dividing the window into four equal panes, casting shadows, with no collider. Every window in the house, here and in every later rule, is solid: a child `Opening` holds one BoxCollider on layer `Environment` filling the window's opening through the wall's 0.2 m depth, with no renderer, so the player cannot walk, jump or fall through it. Light and sight pass, since the stop casts no shadow; it is the window's only collider.
5. The north wall is built as `WallNorthBase` below the low sills, `WallNorthBand` between the low heads and the high sills, `WallNorthUpper` above the high heads, a return on each side between the side wall and the windows (`WallNorthReturnWest`, `WallNorthReturnEast`), and `WallNorthCenter`, solid from x -3.2004 to 3.2004, the last three from 0.6096 to 5.7912 m.
6. The fireplace stands against the wall's center, under `GreatRoom/Fireplace`, in `Stone.mat` (`#9E9A94`), with colliders on layer `Environment`:
   1. The base, 15.6 ft wide (x -2.3774 to 2.3774) and 8 ft high (2.4384 m), protrudes 2 ft (to z 4.8768). It is built as `BaseWest` and `BaseEast` beside a 6.5 by 3.5 ft firebox opening (x -0.9906 to 0.9906, up to 1.0668 m) and `BaseLintel` above it. The firebox's back and floor, `Firebox`, are `Soot.mat` (`#1E1A18`), 0.4 m behind the base's face.
   2. `Mantel`, a shelf 16.6 ft wide (x -2.5298 to 2.5298), 0.0762 m thick and 0.7 m deep from the wall, sits on top of the base.
   3. `Chimney`, 7.8 ft wide (x -1.1887 to 1.1887), rises from the base's top to the ceiling and protrudes 16 in (to z 5.08).
   4. `Hearth`, a landing of `Tile.mat` (`#BFB8AE`) 18.2 ft wide (x -2.7737 to 2.7737) and 4 ft deep (z 3.6576 to 4.8768), 0.02 m thick on the floor, with no collider, lies in front of the base.
7. Sunlight enters through all four windows and falls across the Great Room's floor.

### 3.5 Daylight and Spawn

1. The house's root `Lighting` is `PlaygroundBuilder.BuildSun`'s: the same sun, sky, ambient light and post-processing `Volume` as the playground.
2. The player spawns in the entry at (0, 0, -11.7), facing north toward the Great Room.

### 3.6 The Level

1. `HouseLevel.asset` is level `house`, display name `House`, save slot `house`, with the rooms `house-entry` (Entry), `house-great-room` (Great Room), `house-kitchen` (Kitchen), `house-master-bedroom` (Master Bedroom), `house-master-bath` (Master Bathroom) and `house-master-closet` (Master Closet), the playground's starting tool (tweezers) and container (the small bag), and 0 starting coins.
2. `HouseBalance.asset` references the same player, hair world, equipment, container, economy and market assets as `PlaygroundBalance` until `22-balance-simulator.md` tunes the house.
3. The house has a zone registry (rule 3.21) and a door registry (rule 3.20), wired as in the playground: a root `HairZones` holding the zones, a root `HairZoneRegistry`, and a root `Doors` holding `DoorRegistry`.
4. `GameRoot.consumers` binds every `IGameRootConsumer` under the roots `Player`, `HairZoneRegistry`, `Hud`, `Stations`, `Doors`, `PantryPanel`, `PauseMenu` and `Audio`, in that order.

### 3.7 Recessed Lights

1. The Great Room has 24 recessed downlights, `GreatRoomDownlight01` to `GreatRoomDownlight24`, in four rows of six: rows at z -6.858, -3.5052, -0.1524 and 3.2004 (south row first), columns at x -8.382, -5.0292, -1.6764, 1.6764, 5.0292 and 8.382 (west first), each 0.02 m below the ceiling at y 6.076.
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
4. The entry has two downlights, `EntryDownlightWest` and `EntryDownlightEast`, at (-1.1, 6.076, -10.8204) and (1.1, 6.076, -10.8204), on each side of the chandelier (rule 3.14).
5. The house's trilight ambient is brighter than the playground's, sky `#9AA0A8`, equator `#8A8276`, ground `#4A4238`, standing in for the light a real room bounces onto its ceiling and upper walls.
6. Two wall lights, `ChimneyLightWest` and `ChimneyLightEast`, hang on the north wall on each side of the chimney at (-2.0, 3.6576, 5.3864) and (2.0, 3.6576, 5.3864): each a 0.15 by 0.3 by 0.2 m `Frame.mat` box with a `HouseEmissive.mat` disc on its underside and a child spot light pointing straight down, warm white, spot angle 80, inner angle 50, range 6, intensity 5, no shadows.

### 3.11 Door Placeholders

1. Door openings stand in the Great Room's side walls where the floor plan's doors are: the kitchen (west wall, z -5.5, near the pantry), `DoorWestHall` (west wall, z 2.57), the master bedroom (east wall, z -3.91) and `DoorEastHall` (east wall, z 3.05). `DoorWestHall` and `DoorEastHall` are closed placeholders; the kitchen and master bedroom openings hold working doors (rule 3.20).
2. Each is a 3 by 8 ft opening (0.9144 m wide along z, 2.4384 m high) through its wall, filled by a fixed leaf 0.05 m thick in `Door.mat` centered in the wall, with a pull in `Frame.mat` on the room side, and a casing of three 0.08 m `Frame.mat` bars (two sides and a head) 0.02 m proud of the wall's room face, without colliders. The leaf blocks the player and the focus ray. None is a `DoorStation`.
3. Baseboards stop at each opening; crown molding runs over it.

### 3.12 Pantry and Deposit Bin

1. `Stations` holds the playground's `GarbageBin.prefab` and `Pantry.prefab`, unchanged, with the pantry's `PantryPanel`, wired as in the playground. Both stand in the south-west corner facing north: the pantry 0.05 m from the west and south walls, and the bin against the south wall 0.3 m east of the pantry. The progress appendix records their positions.
2. The house's balance profile is the playground's, so the pantry's items, prices and bin payouts are the playground's.

### 3.13 Living Room Furniture

1. The living room faces the fireplace under the root `Furniture`, each piece furniture of rule 3.8.1, with its own prefab. Its pieces are half again the playground's in footprint; seat and table heights stay at human scale.

| Kind | Prefab | Size (x, y, z) | Material |
|---|---|---|---|
| `COUCH` | `LivingCouch` | 3.3 by 0.9 by 1.35 m, the playground couch's parts at 1.5 times its length and depth | `Fabric.mat` |
| `END_TABLE` | `EndTable` | 0.9 by 0.55 by 0.9 m | `Wood.mat` |
| `LAMP` | `Lamp` | 0.45 by 0.975 by 0.45 m: a base, a stem and a shade | `Frame.mat` base and stem, `LampShade.mat` (`#E8DCC0`) shade |
| `COFFEE_TABLE` | `SquareCoffeeTable` | 1.6 by 0.425 by 1.6 m | `Wood.mat` |
| `LONG_TABLE` | `LongTable` | 3.3 by 0.9144 by 0.6 m (counter height) | `DarkWood.mat` |
| `STOOL` | `Stool` | 0.5 by 0.6604 by 0.5 m (26 in seat) | `DarkWood.mat` |

2. The couches form a U open to the fireplace: `CouchSouth` at (0, 0, -2.4) facing north; `CouchWest` at (-2.7, 0, 0.2) facing east; `CouchEast` at (2.7, 0, 0.2) facing west.
3. `EndTableWest` and `EndTableEast` stand in the U's two corners at (-2.7, 0, -2.4) and (2.7, 0, -2.4), each with a lamp (`LampWest`, `LampEast`) centered on its top.
4. `CoffeeTable` stands in the U's middle at (0, 0, 0.2).
5. `LongTable` stands directly behind `CouchSouth`, its length matching the couch's, at (0, 0, -3.675); `Stool1` to `Stool4` stand on its south side at x -1.2, -0.4, 0.4 and 1.2, z -4.3.
6. Every piece stands on the carpet (rule 3.14).

### 3.14 Dressing

1. Each dressing piece is a root under `Decor`, named as below, holding `DecorAuthoring` with its kind and room id, built of primitives so a Blender model replaces it kind by kind. Floor-standing pieces (the fireplace tools and the dog) hold one `BoxCollider` on layer `Environment` around their parts; the others hold no collider. Parts have no colliders and cast shadows.
2. `Carpet` (`CARPET`): 24 by 24 ft (7.3152 m square) and 0.015 m thick, centered at (0, 0, -1.2), in `Carpet.mat` (`#7A5C4A`). `DiningRug` (`CARPET`): 12 by 17 ft (3.6576 by 5.1816 m), 0.015 m thick, centered at (-7.0, 0, -0.6), in `DiningRug.mat` (`#4E5B6E`).
3. `FireplacePainting` (`PAINTING`): 6 by 4.5 ft (1.8288 by 1.3716 m) and 0.05 m deep, on the chimney's face centered at y 4.2672 (14 ft), with a 0.06 m `Frame.mat` border and a `Canvas.mat` (`#6E8B74`) face.
4. `EntryMirror` (`MIRROR`): an arch-topped mirror filling most of the entry's east wall, opposite the bench: 8 ft wide (2.4384 m), centered at z -10.8204, its bottom 0.15 m above the floor, its straight sides rising to 12 ft (3.6576 m) and a half-round top of radius 1.2192 m reaching 16 ft (4.8768 m). Its face is one mesh, `Assets/Art/Generated/House/MirrorArch.asset`, in `Mirror.mat` (`#C9D3D8`, smoothness 0.95, metallic 1), 0.04 m from the wall, inside a 0.08 m `Frame.mat` border that follows the sides, the bottom and the arch.
5. `EntryChandelier` (`CHANDELIER`): hangs from the entry ceiling's center (0, 6.096, -10.8204) on a 1.2 m rod; two tiers of rings (0.9 and 0.6 m across) with eight arms, in `Frame.mat`, with no light and no emission.
6. `RingChandelier1` to `RingChandelier5` (`RING_CHANDELIER`), mirrored about x 0: over the living room at (0, -0.6); over the dining table at (-7.0, -0.6) and its twin at (7.0, -0.6); over the pantry and bin corner at (-7.8, -7.0) and its twin at (7.8, -7.0); each a 3.6 m ring (radius 1.8 m) in `Frame.mat` hung 2.4 m below the ceiling by three cables, carrying 24 `HouseEmissive.mat` bulbs and one point light at the ring's center: warm white, range 10, intensity 4, no shadows.
7. `FireplaceTools` (`FIREPLACE_TOOLS`): a stand 0.3 by 0.8 by 0.3 m on the floor east of the base and clear of the hearth at (2.95, 0, 4.6), with a base plate, a post, a top bar and three hanging tools, in `Frame.mat`.
8. `Dog` (`DOG`): a placeholder dog of boxes (body, head, snout, ears, four legs, tail), at `HouseHanging.DogScale` (1.4) times its unit size, about 1.26 m long and 0.91 m high, in `DogCoat.mat` (`#C8914A`), standing past the entry on the left at (-2.8, 0, -8.2), facing south-east toward the player coming in.
9. Pictures (`PICTURE`), `Picture<Wall><n>`: framed rectangles 0.04 m deep in a 0.08 m `Frame.mat` border with a `Canvas.mat` face, 1.8 to 3.0 m wide and 1.2 to 1.8 m high, centered 1.9 m above the floor, hung where the walls are bare: on the Great Room's west wall between its two doors, on its east wall between and beside the doors, and on its south wall's west half below the high window, at least 0.3 m from any door casing, window or wall end. The progress appendix lists each one's position and size.

### 3.15 Dining

1. The dining set stands west of the living room under the root `Furniture`, each piece furniture of rule 3.8.1 with its own prefab, on its own rug (rule 3.14):

| Kind | Prefab | Size (x, y, z) | Material |
|---|---|---|---|
| `DINING_TABLE` | `DiningTable` | 1.1 by 0.76 by 2.7 m, a top on four legs | `Wood.mat` |
| `DINING_CHAIR` | `DiningChair` | 0.45 by 0.95 by 0.45 m, a 0.46 m seat on four legs with a back | `DarkWood.mat` |

2. `DiningTable` stands at (-7.0, 0, -0.6), its length north to south, so its heads face the north windows and the entry.
3. Eight chairs face the table: `DiningChairWest1` to `DiningChairWest3` at x -7.9 and `DiningChairEast1` to `DiningChairEast3` at x -6.1, each set at z -1.5, -0.6 and 0.3 (south first); `DiningChairNorth` at (-7.0, 0, 1.1) and `DiningChairSouth` at (-7.0, 0, -2.3).

### 3.16 The South Wall

1. The Great Room's south wall, under `GreatRoom`, runs from each side wall to the entry opening (x -1.9812 to 1.9812), its room face at z -9.144.
2. Its east half holds a high window, `SouthWindowEast`, and a low window, `SouthLowWindowEast`, mirroring the north wall's (rule 3.4): x 3.2004 to 10.3632, the high one from 3.048 to 5.7912 m and the low one from 0.6096 to 2.4384 m.
3. Its west half, the pantry's side, holds a high window only, `SouthWindowWest`, at x -10.3632 to -3.2004, from 3.048 to 5.7912 m.
4. The windows are built as rule 3.4.4's, and the wall around them as solid slabs with colliders.

### 3.17 Outside the House

1. Everything outside sits under the root `Exterior`, each piece holding `DecorAuthoring` with room id `outside`, built of primitives with no colliders, so the windows look out onto it and Blender replaces it kind by kind. `DecorKind` gains `GROUND`, `SHRUB` and `WALKWAY`.
2. `Ground` (`GROUND`): 120 by 120 m, 0.1 m thick, its top at y -0.02, centered at (0, -0.07, -3.5), in `Ground.mat` (`#6B8A4E`).
3. `FrontWalk` (`WALKWAY`): 8 ft wide (x -1.2192 to 1.2192), from the front doors to z -20.7, 0.03 m thick on the ground, in `Concrete.mat` (`#A8A49C`).
4. Shrubs (`SHRUB`), each two or three overlapping spheres about 1.0 to 1.3 m tall in `Foliage.mat` (`#3E6B34`): `ShrubWest1` to `ShrubWest7` and `ShrubEast1` to `ShrubEast7` along the front of the Great Room at z -10.1, every 1.2 m from x -3.0 to -10.2 and 3.0 to 10.2; and `ShrubEntryWest` and `ShrubEntryEast` beside the entry's front corners at (-2.9, 0, -12.2) and (2.9, 0, -12.2).

### 3.18 The Kitchen

1. The kitchen, room `house-kitchen`, lies west of the Great Room: interior x -30.48 to -10.868 and z -9.144 to -0.6096 (64 by 28 ft), floor at y 0, a 12 ft (3.6576 m) ceiling. Its east wall is the Great Room's west wall; its other walls, floor and ceiling are 0.2 m slabs under `House/Kitchen`, with the Great Room's materials, on layer `Environment`.
2. The kitchen's south wall, on the house's front, holds three windows like the Great Room's lower windows (`Window`, `Glass.mat`, `Frame.mat`): `KitchenWindow1` to `KitchenWindow3`, each 8 ft wide, from 3.5 ft (1.0668 m) to 8.5 ft (2.5908 m), centered at x -27.0, -20.7 and -14.4.
3. `DoorGarage`, a closed placeholder built like `DoorWestHall` (rule 3.11.2), stands in the kitchen's west wall at z -6.0.
4. Furniture, built by `HouseKitchen` as `HouseFurniture`-style prefabs in `Assets/Prefabs/House/` with one `Environment` box collider each and collider-less parts, under a root `KitchenFurniture`:
   1. A cabinet run along the north wall: base cabinets 3 ft high (0.9144 m) and 2 ft deep (0.6096 m) with a 0.04 m counter in `Stone.mat`, upper cabinets 0.35 m deep from 1.4 m to 2.3 m, from x -29.8 to -17.0, broken by appliances set into it: `Fridge` (0.9144 by 2.1336 by 0.75 m, two doors), `Range` (0.762 m wide, four burners, an oven door, a hood above it to 2.3 m), `Dishwasher` (0.6096 m, in the base run) and `Sink` (a basin in the counter under a gooseneck faucet).
   2. A tall pantry-style cabinet column and a wall oven pair at the run's west end.
   3. `Island` at (-21.5, 0, -5.0): 3.6576 by 0.9144 by 1.2192 m (12 by 3 by 4 ft) with a counter overhang of 0.3 m on its south side, a prep sink, and four `Stool`s along the south side.
   4. `KitchenTable`: a round table 1.2192 m (4 ft) across and 0.76 m high at (-14.4, 0, -6.0), with six `DiningChair`s evenly around it facing its center.
   5. Dishware on the range, cold: a pot with a lid on one front burner and a pan on one back burner, collider-less. No burner glows.
   6. A coffee bar on the counter between the sink and the range: a coffee maker, a canister set and a fruit bowl; a runner rug under the island in `Fabric`-style cloth; two pendant lights over the island hanging from the ceiling without light sources.
5. Kitchen recessed lights: downlights as rule 3.7 on a grid of 4 by 2 m inside the room, at least 0.6 m from every wall, under `Lighting/Kitchen`.
6. Kitchen pieces use `DecorAuthoring` or `FurnitureAuthoring` with room `house-kitchen`, and names a Blender skin replaces later.

### 3.19 The Master Suite

1. The master bedroom, room `house-master-bedroom`, lies east of the Great Room: interior x 10.868 to 23.0 and z -9.144 to -1.8288 (about 40 by 24 ft), a 12 ft ceiling, built as rule 3.18.1 under `House/MasterBedroom`. Its west wall is the Great Room's east wall.
2. The bathroom, room `house-master-bath`, interior x 23.2 to 32.3 and z -4.4 to 0.7; the walk-in closet, room `house-master-closet`, interior x 23.2 to 32.3 and z -9.144 to -5.2; both 12 ft high, under `House/MasterBath` and `House/MasterCloset`. The bedroom's east wall, x 23.0 to 23.2, holds their doors.
3. The bedroom's south wall, on the house's front, holds two windows like rule 3.18.2, 8 ft wide, from 3 ft to 8 ft, centered at x 14.0 and 19.9.
4. Bedroom furniture under a root `MasterFurniture`: a king bed (`KingBed`, 1.9304 by 2.1336 m mattress at 0.6 m, a headboard 1.4 m high) against the north wall centered at x 16.9, two `Nightstand`s with lamps beside it, two `Dresser`-style long dressers (1.8 by 0.9 by 0.5 m) on the west and east walls, a seating area at the foot of the bed (a loveseat and two armchairs around a small round table), and three pictures as rule 3.14.9 on the bedroom walls.
5. Bathroom: a freestanding tub centered in the room, two walk-in showers (glass walls in `Glass.mat`, a tiled floor tray and a rain head each) at the room's east end, a double vanity with two sinks and a mirror on the north wall, a second single vanity on the south wall, a toilet in its own nook with a placeholder door, and towel bars.
6. Closet: an island in the middle (1.8 by 0.9 by 0.9 m, a stone top, drawers), shelving around the walls in bays of varying shelf heights and widths, and hanging sections, each a rod with a row of hanging clothes blocks, built into the shelving.
7. Doors between the bedroom and the bath and closet are working doors (rule 3.20): `house-door-master-bath` at z -2.6 and `house-door-master-closet` at z -7.0, in the bedroom's east wall.
8. Recessed lights as rule 3.18.5 in each of the three rooms, under `Lighting/MasterBedroom`, `Lighting/MasterBath` and `Lighting/MasterCloset`.

### 3.20 Working Doors

1. The house's working doors are `DoorStation`s as `docs/specs/13-doors.md` rule 3.4, under the root `Doors`, each a 3 by 8 ft panel (0.9144 by 2.4384 by 0.05 m, `Door.mat`) in its opening that slides along the wall into the wall beside it:

| Door | Name | From | To | Center | Blocked by |
|---|---|---|---|---|---|
| `house-door-kitchen` | Kitchen Door | `house-great-room` | `house-kitchen` | (-10.768, 0, -5.5) | `house-gr-kitchen-door` |
| `house-door-master` | Master Bedroom Door | `house-great-room` | `house-master-bedroom` | (10.768, 0, -3.91) | none |
| `house-door-master-bath` | Bathroom Door | `house-master-bedroom` | `house-master-bath` | (23.1, 0, -2.6) | none |
| `house-door-master-closet` | Closet Door | `house-master-bedroom` | `house-master-closet` | (23.1, 0, -7.0) | none |

2. Each keeps the casing of rule 3.11.2 on both faces. `HouseSideWalls` builds the kitchen and master bedroom openings without leaves.

### 3.21 The Great Room's Starting Hair

1. The Great Room starts buried. Every zone is in room `house-great-room` under the root `HairZones`, built by `HouseHair`. Piles hold `round(24 x pi x radius²)` hair, the playground's density; `22-balance-simulator.md` retunes the amounts.
2. The east side holds the most hair, rising toward the north-east corner, so the hall to the dog's bedroom is the least inviting way; the kitchen door is held shut by one small pile, so the first open path leads west:

| Zone | Shape | Center (x, z) | Radius | Purpose |
|---|---|---|---|---|
| `house-gr-drift-northeast` | `PILE` | (5.7, 0.55) | 4.9 | The drift reaching the upper windows, over the east hall door and the east couch |
| `house-gr-pile-master` | `PILE` | (8.3, -4.6) | 2.3 | Blocks the master bedroom door |
| `house-gr-pile-southeast` | `PILE` | (7.6, -7.4) | 1.7 | The south-east corner |
| `house-gr-pile-west-hall` | `PILE` | (-9.0, 2.6) | 1.6 | Blocks the west hall door |
| `house-gr-pile-dining-north` | `PILE` | (-6.5, 2.9) | 2.5 | North of the dining table, over its end chairs |
| `house-gr-pile-hearth` | `PILE` | (-2.0, 3.6) | 1.7 | On the hearth's west half |
| `house-gr-kitchen-door` | `PILE` | (-9.9, -5.5) | 0.7 | The small pile holding the kitchen door |

3. `DRAPE` zones lie on the living room's three couches, its coffee table and long table, and the dining table, each with radius covering its top and `round(60 x top area)` hair, baked as `docs/specs/14-furniture.md` rule 3.3 into `Assets/Art/Placeholder/Drapes/<zone>.asset`.
4. From the spawn, the path west along the south wall to the pantry, the bin and the kitchen door's pile stays clear of every blocker.

## 4. Types

`Golden.Runtime` gains the trim identity and three furniture kinds; neither changes any rule:

```csharp
// Scripts/Runtime/Furniture/FurnitureKind.cs: appends BENCH, SHOE, COAT_RACK after DRESSER, then END_TABLE, LAMP, LONG_TABLE, STOOL, then DINING_TABLE, DINING_CHAIR.

// Scripts/Runtime/Architecture/DecorKind.cs: CARPET, PAINTING, PICTURE, MIRROR, CHANDELIER, RING_CHANDELIER, FIREPLACE_TOOLS, DOG, GROUND, SHRUB, WALKWAY.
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

    // Scripts/Editor/HouseDining.cs: writes rule 3.15's prefabs and places the dining set under the root Furniture, after HouseLiving.
    internal static class HouseDining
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
| Functional (PlayMode) | `HouseDoorTests` | The two door placeholders stand in their walls at rule 3.11's positions, each leaf blocks the focus ray and the player, and the casings and pulls hold no collider; with hair off, each working door of rule 3.20 opens on E and lets the player through |
| Functional (PlayMode) | `HouseKitchenTests`, `HouseMasterSuiteTests`, `HouseHairTests` | Legs `HOUSE-11`, `HOUSE-12` and `HOUSE-14` |
| Functional (PlayMode) | `HouseStationTests` | The garbage bin and the pantry stand at rule 3.12's positions facing north with their station components, the pantry's panel exists, and focusing the bin shows its prompt |
| Functional (PlayMode) | `HouseLivingTests` | Every piece of rule 3.13 exists at its position and facing with `FurnitureAuthoring` of its kind and its root name as label, one `BoxCollider` of its size on layer `Environment`, and collider-less parts; each lamp's collider rests on its end table's top; the player walking north from the entry stops at the stools |
| Functional (PlayMode) | `HouseSouthWallTests` | The south wall's three windows exist at rule 3.16's bounds, with glass and frames without colliders; a ray south through each window's center reaches the outside; the west half has no low window |
| Functional (PlayMode) | `HouseExteriorTests` | The ground, the front walk and the 16 shrubs exist at rule 3.17's positions with `DecorAuthoring` of their kinds and room `outside`, and none holds a collider; a ray from inside through the south low window's center hits nothing before the ground's plane |
| Functional (PlayMode) | `HouseDiningTests` | The dining table and its eight chairs exist at rule 3.15's positions, each chair facing the table, with `FurnitureAuthoring` of its kind and its root name as label and one collider of its size on `Environment`; the table stands on `DiningRug` |
| Functional (PlayMode) | `HouseDecorTests`, `HouseHangingTests` | Every piece of rule 3.14 exists at its position with `DecorAuthoring` of its kind and room; only the fireplace tools and the dog hold a collider; the four ring chandeliers each hold one point light of range 10 and intensity 4 with no shadows, and the entry chandelier none; the painting lies on the chimney's face; every picture lies on a wall face clear of doors and windows; the player walking into the dog stops |
| Functional (PlayMode) | `HouseTrimTests` | Every wall has a baseboard and a crown run on its room side, with no gap longer than the openings of rule 3.9.4; every run holds `TrimAuthoring` of its kind and room and has no collider; baseboards are 0.1334 m high and 0.019 m deep with their bottoms at y 0; crown runs touch the ceiling; the player walking along the Great Room's west wall for 2.5 s is not slowed by the baseboard |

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

### HOUSE-9: The smaller Great Room, the larger pieces and the dining set

1. Requires: HOUSE-8.
2. Build: rules 3.2, 3.4, 3.7, 3.10, 3.11 to 3.15 as revised on 2026-12-31; `FurnitureKind` values `DINING_TABLE` and `DINING_CHAIR`; `HouseDining`; `LivingCouch`, `DiningTable`, `DiningChair`; `MirrorArch.asset`; `DiningRug.mat`.
3. Tests: every house test for the revised rules, and `HouseDiningTests`.
4. Done when: `node scripts/unity.mjs verify` passes.
5. Playground check: In `House.unity`, the Great Room is 70 by 48 ft; a wider fireplace with a lit wall light on each side of its chimney; larger furniture spread on a larger carpet; a dining table with eight chairs on its own rug to the west; three-times-wider ring chandeliers; larger art; and an arch-topped mirror filling the entry's east wall.

### HOUSE-10: South windows, the front yard, a fifth chandelier and the corner stations

1. Requires: HOUSE-9.
2. Build: rules 3.11, 3.12, 3.14.6, 3.14.9, 3.16 and 3.17 as revised on 2026-12-31; `HouseSouthWall`; `HouseExterior`; `DecorKind` values `GROUND`, `SHRUB`, `WALKWAY`.
3. Tests: `HouseSouthWallTests`, `HouseExteriorTests`, and the house tests the revision touches.
4. Done when: `node scripts/unity.mjs verify` passes.
5. Playground check: In `House.unity`, the south wall's windows look out onto a lawn and shrubs; five ring chandeliers hang in a mirrored pattern; the pantry and bin sit in the south-west corner with the kitchen door beside them; two pictures hang between the west wall's doors.

### HOUSE-11: The kitchen

1. Requires: HOUSE-10.
2. Build: rule 3.18; `HouseKitchen`; the kitchen's room in `HouseLevel.asset`.
3. Tests: `HouseKitchenTests`: the shell's interior bounds by rays, the three windows reach the sky, every furniture piece of rule 3.18.4 exists in room `house-kitchen` with one collider on its root, the range shows no light, the six chairs face the table, and the downlights stand inside the room.
4. Done when: `node scripts/unity.mjs verify` passes.
5. Playground check: Open the kitchen door and walk in: a long open kitchen with a cabinet run, fridge, range with pots, island with stools and a round table with six chairs, lit by recessed lights, with windows on the front.

### HOUSE-12: The master suite

1. Requires: HOUSE-10.
2. Build: rule 3.19; `HouseMasterSuite`; the three rooms in `HouseLevel.asset`.
3. Tests: `HouseMasterSuiteTests`: each room's interior bounds by rays, the bedroom windows reach the sky, the king bed, nightstands, dressers, seating area, tub, two showers, vanities, closet island, shelving and hanging sections exist in their rooms, and the downlights stand inside each room.
4. Done when: `node scripts/unity.mjs verify` passes.
5. Playground check: Through the master door: a bedroom with a king bed and a seating area, a bathroom with a centered tub and two showers, and a closet with an island ringed by shelves and hanging clothes.

### HOUSE-13: Working doors

1. Requires: HOUSE-11, HOUSE-12, DOOR-2.
2. Build: rule 3.20; `HouseDoors`; `HouseSideWalls` without the two leaves; rule 3.6 as revised.
3. Tests: `HouseDoorTests` as revised: the two placeholders stay fixed; with hair off, each working door shows `E  Open door`, opens on E and lets the player walk through.
4. Done when: `node scripts/unity.mjs verify` passes.
5. Playground check: With hair off, open each door and walk from the Great Room into the kitchen and through the bedroom into the bath and closet.

### HOUSE-14: The Great Room's starting hair

1. Requires: HOUSE-13, HAIR-4, FURN-3.
2. Build: rule 3.21; `HouseHair`.
3. Tests: `HouseHairTests`: the zones of rule 3.21.2 and the drapes load in `house-great-room`; the drift's full pile stands at least 3.0 m tall; the kitchen door is `BLOCKED_BY_HAIR` until `house-gr-kitchen-door` is cleared and then opens; walking from the spawn to the bin and to the kitchen door's pile meets no blocker. The house tests that walk or cast rays through the Great Room run with hair off.
4. Done when: `node scripts/unity.mjs verify` passes.
5. Playground check: Press Play in `House.unity`: hair is heaped to the upper windows on the east; the way west to the bin and the kitchen door is open; the kitchen door says `Blocked by hair` until its small pile is plucked.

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
5. 2026-12-31, HOUSE-9: Nine parallel agents revised the shell (`HouseBuilder`, `HouseSideWalls`), the trim, the north wall and fireplace, the lights and stations, the living room (`LivingCouch` replaces the playground couch in the house), the dining set (`HouseDining`), the carpets, painting and pictures, the arch-topped mirror (`HouseMirror`, `MirrorArch.asset`), and the ring chandeliers. `FireplaceTools` moved to x 2.95 so its base plate clears the hearth. The mirror reflects the sky: no reflection probe captures the room. The pictures, centered at y 1.9 (west and east walls give z, the south wall x):

| Picture | Wall | Along | Width by height (m) |
|---|---|---|---|
| `PictureWest1` | West | -5.5 | 3.0 by 1.8 |
| `PictureWest2` | West | 0.05 | 2.4 by 1.5 |
| `PictureEast1` | East | -6.8 | 3.0 by 1.8 |
| `PictureEast2` | East | -1.6 | 2.0 by 1.4 |
| `PictureEast3` | East | 1.0 | 2.0 by 1.4 |
| `PictureSouth1` | South | -4.8 | 3.0 by 1.8 |
| `PictureSouth2` | South | 4.2 | 2.4 by 1.5 |
| `PictureSouth3` | South | 8.0 | 3.0 by 1.8 |

House PlayMode tests 58 of 58 pass in the Editor; batch verify: EditMode 381 of 381, coverage lowest 100%, PlayMode 253 of 253, build passes.
6. 2026-12-31, HOUSE-10: Four parallel agents added `HouseSouthWall`, `HouseExterior`, the kitchen door's move with the west pictures, and the corner stations with the five mirrored rings. The pantry stands at (-10.018, 0, -8.794) and the bin at (-8.784, 0, -8.76), measured from the pantry's 1.2 by 0.6 m body and the bin lid's 0.334 m radius. `PictureSouth1` is 1.5 m high, so its top stays 0.3 m below the south high window. The pictures, centered at y 1.9:

| Picture | Wall | Along | Width by height (m) |
|---|---|---|---|
| `PictureWest1` | West | -2.93 | 3.0 by 1.8 |
| `PictureWest2` | West | 0.3 | 2.4 by 1.5 |
| `PictureEast1` | East | -6.8 | 3.0 by 1.8 |
| `PictureEast2` | East | -1.6 | 2.0 by 1.4 |
| `PictureEast3` | East | 1.0 | 2.0 by 1.4 |
| `PictureSouth1` | South | -4.8 | 3.0 by 1.5 |

House PlayMode tests 67 of 67 pass in the Editor; batch verify: EditMode 381 of 381, coverage lowest 100%, PlayMode 262 of 262, build passes.

2026-12-31, HOUSE-11 to HOUSE-14, built together with HAIR-4:
1. The kitchen (`HouseKitchen`) and master suite (`HouseMasterSuite` for the shells, bedroom and lights; `HouseMasterBathCloset` for the bath and closet). Rule 3.18.5's "4 by 2 m" grid is spacing, giving 20 downlights in the kitchen and 12, 4 and 4 in the bedroom, bath and closet; the house holds 74 lights. `FurnitureAuthoring` has no room, so the kitchen's and bedroom's furniture is checked against its room by bounds; the bath and closet use `DecorAuthoring` only. New prefabs are `Assets/Prefabs/House/Kitchen*.prefab` and the master suite's; `Steel.mat` and five `ClosetFabric*.mat` are new placeholders.
2. Working doors (`HouseDoors`): the Great Room's kitchen and master openings are `OpeningKitchen` and `OpeningMasterBedroom`, leafless, with casings on both faces, so the skin's door pass leaves them alone. Each door turns 90 degrees about y so its panel slides along its wall.
3. Starting hair (`HouseHair`): the seven piles of rule 3.21.2 hold 1810, 399, 218, 193, 471, 218 and 37 hair; the six drapes 170, 170, 170, 154, 119 and 178. The drift's model stands 3.04 m. `PlaygroundBuilder.DrapeObstacles` skips the roots `HairZones` and `Skins`.
4. Every house window gained its solid `Opening` stop (rule 3.4.4) through `PlaygroundBuilder.WindowStop`; the window tests assert it and their sight rays pass it.
5. House PlayMode tests 102 of 102 and hair PlayMode tests 30 of 30 pass in the Editor; batch verify: EditMode 381 of 381, coverage lowest 100%, PlayMode 307 of 307, build passes.
