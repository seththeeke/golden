# House Art

Status: Approved, 2026-12-31.

Draws the whole production house with Blender models and textured surfaces over the graybox of `docs/specs/23-house-graybox.md`. The graybox keeps every collider, material, bound and name its builders and tests rely on; a skin layer draws in its place. Every skin is a child of the root `Skins` with no collider, holding a `ModelSkin` that names the graybox renderers it draws in place of. `HouseBuilder.Rebuild` runs `HouseSkins.Build` last, so every rebuild draws the house the same way. The owner set the look on 2026-12-31: oak hardwood floors with visible plank seams, beige plaster walls, white trim, a white textured ceiling, modern carpets, white brick around the fireplace with a white tile surface, modeled furniture and fixtures, a golden retriever, a dry-erase board with the game's first instructions, a mirror that reads as a mirror, grand white front doors, plain shared interior doors, and grass and bushes outside. On 2026-12-31 the owner extended the look to every room: tile floors in the kitchen and bathrooms, carpet in the bedrooms, cement around the pool, oak everywhere else, grass and gravel in the garden, a fountain with flowing water, and every graybox piece drawn by a Blender model.

## 1. Dependencies

| Leg | Provides | Used as |
|---|---|---|
| `HOUSE-10` | `House.unity` and its roots `House`, `Trim`, `Furniture`, `Decor`, `Exterior`, `Lighting`, `Stations`; every piece's name and pose of `docs/specs/23-house-graybox.md` | The graybox each skin draws over |
| `HOUSE-1` | `HouseBuilder.Rebuild()`, `HouseBuilder.ScenePath` | Runs `HouseSkins.Build` last |
| `ART-1` | `art-source/` conventions, `golden_blender`, `ArtModelImport` | Every model and its import |
| `ART-4` | `Golden/CartoonFur`, `HairTuftCard` | The dog's coat |
| `LIGHT-2` | `PlaygroundBuilder.Hex(int)` | Material colors |

## 2. Scope

1. `ModelSkin` and `HouseSkins`: the skin layer, surface copies with real-size texture tiling, and the material and texture settings.
2. Surfaces: oak floors, plaster walls, a textured ceiling, white window frames, white brick and white tile on the fireplace.
3. Models: white trim; the living room, dining and entry furniture; the fireplace's mantel, tile surround and tools; the pantry; the doors; the light fixtures; the mirror; the wall art and the dry-erase board; the carpets; the golden retriever; grass and bushes.
4. Every other room through the room kits of section 4.12: the kitchen, master suite, kids' wing, halls, game room, gym, garage, pool and garden, and the 17 working doors.
5. Out of scope: hair, animation other than the door panels and the fountain's water, and any change to a collider, a material the graybox tests read, or a gameplay rule.

## 3. Rules

### 3.1 The Skin Layer

1. `ModelSkin` (`Golden.Presentation`) runs in the Editor and in play. Enabled, it enables its own renderers and sets `forceRenderingOff` on each renderer in `replaced`; disabled, it reverses both, so the developer presentation toggle draws the graybox.
2. Every skin sits under the root `Skins` at its graybox piece's world position and rotation, in a group by kind: `SkinSurfaces`, `SkinTrim`, `SkinFireplace`, `SkinFurniture`, `SkinDecor`, `SkinDoors`, `SkinLights`, `SkinStations`, `SkinExterior`; the `Skin` prefix keeps a graybox path such as `Furniture/EntryBench` from matching a skin. A skin holds no collider, so physics, the focus ray and every graybox test see the graybox unchanged.
3. A surface copy is the graybox box's own shape with UVs in world meters divided by the texture's real-world size, so planks, plaster, bricks and tiles keep their real size and run on across neighboring boxes. Its mesh is saved in `Assets/Art/Generated/HouseSkins/`.
4. A model skin instantiates a model prefab from `Assets/Art/Models/` (or `Assets/Art/Characters/` for the dog) with every collider removed.
5. Menu Golden > Art > Apply House Skins rebuilds the skins of `House.unity` and saves it, without rebuilding the graybox.

### 3.2 Surfaces

| Graybox | Surface | Texture size | Look |
|---|---|---|---|
| `House/*/Floor` | `OakFloor` | 2.4 m | Honey oak planks 0.15 m wide, 0.9 to 2.1 m long, along x, soft grain, dark seams |
| `House/*/Wall*`, `House/Entry/FrontWall*` | `Plaster` | 2.0 m | Beige `#E3D8C6` plaster, faint mottling |
| `House/*/Ceiling` | `Ceiling` | 1.5 m | White `#F2F0EA`, fine orange-peel texture |
| Window sills, heads, jambs and mullions | `TrimWhite` | | White `#F4F2EC` semi-gloss |
| `Fireplace/BaseWest`, `BaseEast`, `BaseLintel`, `Chimney` | `WhiteBrick` | 0.8 m | White painted brick in running bond, recessed mortar |
| `Fireplace/Hearth` | `WhiteTile` | 0.6 m | Glossy white 0.15 m square tiles, grey grout |

1. Textures are written by `art-source/housesurfaces/build.py` to `Assets/Art/Textures/House/`, each `<Name>_Albedo.png` and `<Name>_Normal.png`; materials are URP Lit in `Assets/Art/Materials/House/`.

### 3.3 Every Room's Surfaces

1. Every room under `House` other than the Great Room and the entry draws its `Floor` in its room's surface, every `Wall*` in `Plaster` and its `Ceiling` in `Ceiling`, as surface copies under `Skins/SkinRoomSurfaces`:

| Rooms | Floor surface | Texture size | Look |
|---|---|---|---|
| `Kitchen` | `FloorTile` | 1.2 m | Warm greige porcelain tiles 0.6 m square, faint stone clouding, light grout |
| `MasterBath`, `KidsBath` | `BathTile` | 1.2 m | White marble-look tiles 0.3 m square with soft grey veins |
| `MasterBedroom`, `KidBoy`, `KidGirl` | `BedroomCarpet` | 1.0 m | Oatmeal plush carpet with a fine loop texture |
| `Pool` | `PoolDeck` | 3.0 m | Smooth pale cement with trowel swirls and saw-cut joints every 1.5 m |
| `Garage` | `Concrete` | 2.4 m | The front walk's light grey concrete |
| Every other room | `OakFloor` | 2.4 m | The Great Room's oak |

2. The garage keeps concrete, the floor a car stands on; every other room without a listed surface is oak.

## 4. Models

### 4.1 Textures

`art-source/housesurfaces/build.py` also writes `CarpetLiving`, `CarpetDining`, `Lawn`, `GrassCard` and `LeafCard`.

### 4.2 Trim

`art-source/housetrim/build.py` writes `Baseboard` (5.25 in high, 0.75 in deep, a rounded top cap) and `CrownMolding` (an ogee face inside the graybox crown's 0.1 by 0.1 m triangle), each 1 m along x; each trim skin scales its model along x to its run's length.

### 4.3 Furniture

Each model has its graybox prefab's frame (origin on the floor, its collider's size and facing), so it replaces every placed instance of that prefab:

| Prefab | Model | Look |
|---|---|---|
| `LivingCouch` | `LivingSofa` | A low modern sofa in warm grey fabric: rounded arms and back, three seat and three back cushions, mustard and terracotta pillows, walnut legs |
| `EndTable` | `EndTable` | A walnut top on slim black metal legs, a pale oak shelf with two books |
| `Lamp` | `TableLamp` | A sage ceramic base, a brass stem and finial, a linen drum shade |
| `SquareCoffeeTable` | `CoffeeTable` | A walnut slab on block legs, a pale oak shelf, a tray, a clay bowl and a stack of books |
| `LongTable` | `ConsoleTable` | A dark walnut top on black metal frames, a white vase |
| `Stool` | `BarStool` | A round cognac seat on four splayed black legs with a footrest ring |
| `DiningTable` | `DiningTable` | An oak top with an apron on tapered legs, a linen runner and three vases |
| `DiningChair` | `DiningChair` | An oak chair with a slatted, raked back and a slate upholstered seat |
| `Bench` | `EntryBench` | An oak bench with a sage cushion, a lower shelf and a woven basket |
| `Shoe` | `Sneaker` | A navy sneaker on a white sole |
| `CoatRack` | `CoatRack` | A walnut board with brass hooks holding a navy coat, a mustard scarf, a green cap and a red dog leash |

### 4.4 Fireplace

1. `Mantel` draws the graybox mantel: a white painted shelf with a rounded edge and a cove molding under it along the base's face.
2. A white tile surround 0.3 m wide and 0.012 m proud frames the firebox opening on the base's face, as three `WhiteTile` boxes with no graybox under them.
3. `FireLogs`: three split oak logs on an iron grate in the firebox.
4. `FireplaceTools` draws the graybox stand: an iron stand with a brass knob holding a poker, a shovel, a brush and tongs.

### 4.5 Carpets

`Decor/Carpet` and `Decor/DiningRug` draw their whole design once over their own size: `CarpetLiving`, a cream field in a charcoal frame with mustard, terracotta and charcoal arcs and a sage block; `CarpetDining`, a slate blue field with cream and pale blue bands.

### 4.6 Doors

1. `FrontDoor` draws each front leaf and its pull: a grand white raised-panel leaf with stiles and rails, three panels on each face, a brass kick plate and a 0.9 m brass bar pull on both faces near the meeting edge. `FrontDoorEast` mirrors it in x.
2. `InteriorDoor` is shared by the four side-wall doors: a plain white two-panel leaf, a satin nickel lever on both faces and the white casing on the room side. Doors on the east wall mirror it in x.

### 4.7 Light Fixtures

1. `Downlight` draws each recessed light's trim: a smooth white bezel flush with the ceiling around a glowing lens.
2. `WallSconce` draws each chimney light: a brass cylinder on a black wall plate, glowing at both ends.
3. `EntryChandelier`: a brass rod, hub, eight curved arms, a 0.9 m lower ring with candle cups and candles, a 0.6 m upper ring and a ceiling canopy; no glow, as the graybox has none.
4. `RingChandelier` draws each of the five ring chandeliers: a black 3.6 m ring on three cables from ceiling canopies, with 24 bulbs hanging on brass sockets.
5. Each glow material (`DownlightLens`, `SconceGlow`, `BulbGlow`) has the recessed lights' emission, `#FFE2B8` at intensity 0.5. The graybox lights stay, so the house's lighting does not change.

### 4.8 Mirror, Art and the Dry-Erase Board

1. `MirrorFrame` draws the entry mirror's frame: an antique brass molding swept along its sides, bottom and arch. The mirror's arch face is drawn again 0.006 m forward in `MirrorGlass` (metallic 1, smoothness 0.98).
2. `EntryMirrorProbe`, a box-projected reflection probe over the entry, is baked last from every skin, which `HouseSkins` marks reflection-probe static, and used as a custom cubemap, so the mirror shows the entry, its bench, coat rack and doors.
3. Each picture is an oak gallery frame with a cream mat around an original image painted by `art-source/wallart/build.py`: `FireplacePainting`, a cartoon golden retriever portrait; `PictureWest1`, hills under a sun; `PictureWest2`, a mid-century geometric; `PictureEast1`, a seascape; `PictureEast2`, a botanical; `PictureEast3`, three arches.
4. `PictureSouth1`, the picture between the dog and the bin, becomes `DryEraseBoard`: an aluminum-framed whiteboard with a tray, two markers and an eraser, written in marker: `Welcome home!`, `1.  Clean up the fur`, `2.  Make sure to throw it away  ->  bin`, `3.  There are more tools in the pantry` and `- the management (not the dog)`. The writing is rendered with a hand font into its texture, the title 0.3 m and each line 0.2 m tall, so it reads from across the entry; no font ships with the game.

### 4.9 Pantry

`Pantry` is a sage shaker pantry in two objects, one material each, because `InteractableHighlight` tints one color per renderer: `Body`, the carcass, toe kick, crown cap and two tall recessed-panel doors; and `Handles`, two brass bar pulls and a brass name plate. `Pantry.prefab`'s `Body` and `DoorLine` draw them in place, keeping their names and file IDs, so the playground and the house share the model.

### 4.10 The Golden Retriever

1. Every golden retriever model lives in `art-source/goldenretriever/` and `Assets/Art/Characters/GoldenRetriever/`, kept apart from every other model so the character grows by itself; `art-source/goldenretriever/README.md` states its rules.
2. `GoldenRetriever` draws `Decor/Dog`, facing its +z: a smooth body fused from volumes, separate floppy `Ears` a shade darker, feathered `Fur` tuft cards on the chest, belly, legs, ears, back and plumed tail, glossy `Eyes`, a black `Nose`, a dark `Mouth` and a red `Collar` with a brass tag. The coat (`DogCoat`, `#DDB06A`) and feathering (`DogFeather`, `#EDC487`, the `HairTuftCard` texture) use `Golden/CartoonFur`, so the dog and its hair piles read as the same fur.
3. The dog pants in a smile: `Jaw`, its origin at the jaw hinge, hangs 20 degrees open with a long pink tongue (`DogTongue`, `#E07A86`) fused into it as a second material, lying on its floor and hanging past its tip.
4. `Tail`, its plume of fur included, has its origin at the tail base.
5. `HouseSkins` draws the model at `HouseHanging.DogScale` (1.4), the graybox dog's scale, and adds `DogIdle`: the tail wags 32 degrees each way at 2.6 Hz, lifting 6 degrees at each end of a swing, and the jaw pants 0 to 7 degrees further open at 2.2 Hz. `DogIdle` moves only the model and restores its rest pose when disabled.

### 4.11 Garden

1. `Exterior/Ground` draws as `Lawn` (4 m texture) and `Exterior/FrontWalk` as `Concrete`, light grey with expansion joints every 1.2 m (2.4 m texture).
2. Grass: 36 patches of `GrassPatchA` to `GrassPatchD`, each 4 by 4 m of 420 grass clumps (two crossed `GrassCard` quads 0.18 to 0.32 m tall), in the front yard clear of the walk and the entry (centers at x ±4.3, ±8.3, ±12.3 and z -11.6 to -23.6) and outside the north windows (x -10 to 10, z 7.8 and 11.8). They cast no shadows.
3. Bushes: `BushA` to `BushC`, a dark puffy body under `LeafCard` tufts, draw the 16 shrubs at each shrub's center, its height times 0.95 and 0.7 of their width so their leaves stay clear of the wall, and six more stand outside the north windows at z 7.2.
4. Grass and bush leaves use `Golden/CartoonFur` with green shade and glow colors, so sunlight glows through them from behind.

### 4.12 Room Kits

1. A room kit is every graybox piece of one part of the house, written for Blender by menu Golden > Art > Export Room Kits (`HouseRoomKits`) to `art-source/roomkits/kits/<Kit>.json`. A piece is a direct child of a kit's sources; a room's floors, walls and ceilings belong to rule 3.3. Each piece lists its parts (unit cube, cylinder or sphere, graybox material, and the matrix into the piece's position and rotation); pieces with the same parts share one type, named after the first piece without its trailing digits.
2. A merged graybox mesh (the wine cellar's bottles) is written as one cylinder per connected piece of it, so Blender turns each bottle.
3. `art-source/roomkits/build.py -- --kit <Kit>` writes one model per type to `Assets/Art/Models/Rooms/<Kit>/<Type>.fbx` and the kit's `.blend`. Every part is rebuilt at its exact size by its material's family (`art-source/roomkits/kitstyle.py`):

| Family | Graybox materials | Rebuilt as |
|---|---|---|
| Hard | Woods, metals, stone, tile, paint and plastics | Rounded edges up to 8 mm (4 mm on architecture), smooth round parts |
| Soft | Fabrics, curtains, rugs, leather, towels | Pillowy edges up to 60 mm |
| Flat | Glass, mirrors, screens, paintings, water | No bevel; a painting's canvas maps one image edge to edge |
| Leaf | `Foliage`, `Hedge` | A cluster of lumpy leafy balls filling the part |
| Bottle | `Bottle*` | A turned bottle with shoulder and neck |
| Shade | `LampShade` | An open tapered drum |

4. Box-projected UVs run at each texture's real size; a recessed light's glowing disc gets a white trim ring. `art-source/roomkits/details.py` replaces the parts of chosen types with a hand-built design, most of them in `art-source/roomkits/handmade.py`:

| Type | Design |
|---|---|
| `SportsCar` | A body lofted through 96 monotone-curve sections with rounded ends, fenders rising over round wheel arches and a hood dipping between them; a tinted `CarGlass` cabin under a painted roof; headlights and a full-width tail light as flush strips of the body surface; a slim wing, mirrors, intakes and exhausts; rounded tires on open five-spoke rims |
| `BeanBag` | A slumped fabric sack, wide at its base, its seat sagging and its back pushed up, with soft wrinkles |
| `BoyBed`, `GirlBed` | An oak frame on tapered legs, a mattress, a draped duvet with a folded-back sheet, two plump pillows and an accent cushion against a channel-tufted headboard with a star |
| `BoyNightstand`, `BoyDresser`, `GirlDresser`, `BoyDesk`, `GirlDesk` | Oak cases on tapered legs with shaker drawer fronts and round knobs, the top drawers in the room's color |
| `BoyDeskChair`, `GirlDeskChair` | A cushioned seat, turned legs, round posts and a curved backrest |
| `BoyLamp` | A turned ceramic base and a tapered linen drum shade |
| `BoyRug`, `GirlRug` | A rounded rug: a soft border, a field in the room's color, an inner band and a star |
| `BoyCloset` | The case with three bypass shaker doors in hero blue with white rails and steel bar pulls |
5. Every kit model's materials keep the graybox material names and remap to the shared kit materials in `Assets/Art/Materials/House/Kit/` (`ArtModelImport`). `HouseSkins` sets each from its graybox material with the finish of `HouseSkins.KitLooks`: oak and walnut grain, woven fabric, leather, brushed metal, white marble counters, white tile, warm white painted frames and trim, and glowing screens, neon, tail lights and fixtures.
6. `HouseSkins` draws every piece of each kit in `HouseRoomKits.Drawn` under `Skins/SkinRooms/<Kit>` with its type's model, in place of the parts it was built from. The pool's `PoolWater` stays the graybox's, because its simulation draws it. A kit whose pieces no longer match its export stops the build with the piece's path.
7. A door panel's skin follows the panel (`ModelSkin.Follow`), so it slides with it, and joins the door's `InteractableHighlight`, so aiming at a door lightens the model.
8. Each working door's `Panel` draws `Panel` of the `Doors` kit: a honey oak shaker pocket door, raised stiles and rails on both faces and round brass edge pulls. Oak rather than white, because the highlight blends toward white.

### 4.13 Garden and Fountain

1. Every `Hedge` part, the border, the maze and the topiaries, is a clipped hedge: a near-black green `HedgeBody` inset 6 cm under crossed `HedgeLeaves` cards, 90 per square meter of its faces, lying back over the surface like clipped leaves, both in `Golden/CartoonFur` with the bushes' green and sunlit glow.
2. Each garden piece is its own type, exported with the boxes of every wall, door, bench and other solid within 0.6 m of it (`HouseRoomKits` blockers). A leaf card with any point, sampled along its length, within 3 cm of a blocker is not placed, so no leaf enters the pool, the garage or a bench.
3. `Garden/Lawn` draws as `Gravel` (1 m texture), the walks of the whole maze; over it the fountain plaza is a lawn parterre 6.4 by 8.4 m, with a gravel square 5 m around the fountain and a gravel walk 1.8 m wide through it north to south.
4. `Fountain` (`details.fountain`) keeps the graybox's stone tiers; its basin water, both bowls brimming, a sheet of water falling from each bowl's lip and a jet over the finial draw in `FountainWater`, `Golden/FlowingWater` (`Assets/Art/Shaders/FlowingWater.shader`): see-through aqua with two layers of procedural ripples and foam scrolling down each sheet at `HouseSkins.FountainFlowSpeed`, 1.2 UV repeats per second, so the water pours and the pools shimmer.

## 5. Configuration

None. Colors, textures and smoothness are art values in the materials of `Assets/Art/Materials/House/` and of each model's `Materials` folder.

## 6. Unity Components

| Component | Assembly | File | Does |
|---|---|---|---|
| `ModelSkin` | `Golden.Presentation` | `Scripts/Presentation/Skins/ModelSkin.cs` | Rule 3.1.1; `Replaced`, `IsShowing`, `Follow`, internal `Configure(Renderer[])` and `ConfigureFollow(Transform)` |
| `DogIdle` | `Golden.Presentation` | `Scripts/Presentation/Characters/DogIdle.cs` | Section 4.10.5; `TailWagDegrees`, `JawOpenDegrees`, internal `Configure(Transform, Transform)` |
| `HouseSkins` | `Golden.Editor` | `Scripts/Editor/HouseSkins*.cs` | Builds every skin of sections 3 and 4 under `Skins`; `Build(Scene)`, `ApplyToHouse()` |
| `HouseRoomKits` | `Golden.Editor` | `Scripts/Editor/HouseRoomKits.cs` | Section 4.12; `Kits`, `Drawn`, `ExportAll()`, `Collect(Scene, string)` |

## 7. Playground

None. The playground does not change.

## 8. Tests

| Tier | Class | Cases |
|---|---|---|
| Functional (PlayMode) | `HouseSkinTests` | Every skin under `Skins` shows, draws with enabled renderers, holds no collider, and hides each graybox renderer it replaces; disabling a skin draws its graybox again; every floor, wall and ceiling of the entry and the Great Room is skinned; the golden retriever's model is at the dog's scale, its jaw holds the tongue, and within 1 s its tail wags more than 20 degrees and its jaw pants more than 4 degrees |
| Functional (PlayMode) | `HouseSkinTests` (whole house) | Every renderer under each modeled path (`/Doors`, each modeled room and furniture root) draws through a skin; every room's floor, walls and ceiling are skinned and each floor draws its rule 3.3 surface; a door skin follows its sliding panel and lightens with the door's highlight; the fountain's water uses `Golden/FlowingWater` with a flow speed above 0 and the garden ground draws `Gravel` |
| Functional (PlayMode) | Every house test of `docs/specs/23-house-graybox.md` | Unchanged; they pass with the skins drawn |

## 9. Legs

### HART-1: Skin layer, surfaces and trim

1. Requires: `HOUSE-10`, `ART-4`.
2. Build: rules 3.1 and 3.2; section 4.2; `ModelSkin`; `HouseSkins`; the `HouseBuilder.Rebuild` call; `ArtModelImport` converts an imported material's color from linear to sRGB.
3. Tests: `HouseSkinTests`.
4. Done when: `node scripts/unity.mjs verify` passes.
5. Playground check: open `House.unity` and press Play. Oak floors with visible plank lines, beige walls, white trim and window frames, a white ceiling, and a white brick fireplace on a white tile hearth.

### HART-2: Furniture, fireplace and carpets

1. Requires: `HART-1`.
2. Build: sections 4.3 to 4.5; one `art-source/<model>/build.py` per model with `common/golden_shapes.py`.
3. Tests: `HouseSkinTests`.
4. Done when: `node scripts/unity.mjs verify` passes.
5. Playground check: the living room, dining set and entry show their modeled furniture on modern rugs; the fireplace has a white mantel, a white tile surround, logs and a tool stand.

### HART-3: Doors, fixtures, mirror and art

1. Requires: `HART-2`.
2. Build: sections 4.6 to 4.8.
3. Tests: `HouseSkinTests`.
4. Done when: `node scripts/unity.mjs verify` passes.
5. Playground check: grand white front doors with brass pulls; white interior doors; smooth downlights, brass sconces and chandeliers; a brass-framed mirror that reflects the entry; framed art, a dog portrait over the mantel, and the dry-erase board's instructions beside the bin.

### HART-4: Pantry, golden retriever and garden

1. Requires: `HART-3`.
2. Build: sections 4.9 to 4.11; `art-source/pantry/`, `art-source/goldenretriever/` with its README, `art-source/garden/`; the `Concrete` texture; `Pantry.prefab` changed in place; `PlaygroundBuilder.PantryPrefab`; `ArtModelImport` also configures `Assets/Art/Characters`; `golden_blender.export_fbx` takes a `folder`; `Pantry.mat` and `PantryTrim.mat` removed; `docs/specs/08-pantry-and-upgrades.md` section 6.
3. Tests: `HouseSkinTests`.
4. Done when: `node scripts/unity.mjs verify` passes.
5. Playground check: a sage shaker pantry with brass pulls stands by the bin; a fluffy golden retriever greets the player past the entry; the windows look out on grass and leafy bushes over a lawn and a concrete walk.

### HART-5: A bigger, panting golden retriever

1. Requires: `HART-4`.
2. Build: section 4.10.3 to 4.10.5; the larger board writing of section 4.8.4; `HouseHanging.DogScale` and rule 3.14.8 of `docs/specs/23-house-graybox.md`.
3. Tests: `HouseSkinTests`, `HouseHangingTests`.
4. Done when: `node scripts/unity.mjs verify` passes.
5. Playground check: past the entry a larger golden retriever pants with its mouth open and tongue out while its tail wags; the dry-erase board reads from the door.

### HART-6: Room kits, every room's surfaces and the doors

1. Requires: `HART-5`, `HOUSE-19`.
2. Build: rule 3.3; section 4.12; `HouseRoomKits`; `art-source/roomkits/`; the whole-house textures of `art-source/housesurfaces/build.py`; `ModelSkin.Follow`; the `Doors` and `GreatRoom` kits (the doorway casings, window glass and firebox the earlier legs left).
3. Tests: `HouseSkinTests`.
4. Done when: `node scripts/unity.mjs verify` passes.
5. Playground check: open `House.unity` and press Play. Every room has its floor, plaster walls and white ceiling; the doors are oak shaker pocket doors that slide open and lighten when aimed at.

### HART-7: The kitchen

1. Requires: `HART-6`.
2. Build: the `Kitchen` kit: cabinets, appliances, island, stools, table and chairs, wine cellar, chandelier, the counter pieces and pictures; the kit paintings.
3. Tests: `HouseSkinTests`.
4. Done when: `node scripts/unity.mjs verify` passes.
5. Playground check: the kitchen has oak and walnut cabinetry, marble counters, steel appliances, turned wine bottles and framed paintings on a tile floor.

### HART-8: The master suite

1. Requires: `HART-7`.
2. Build: the `MasterSuite` kit: bedroom, bath and closet.
3. Tests: `HouseSkinTests`.
4. Done when: `node scripts/unity.mjs verify` passes.
5. Playground check: a carpeted bedroom with a soft king bed, a marble-tiled bath and an oak closet of folded and hanging clothes.

### HART-9: The kids' wing

1. Requires: `HART-8`.
2. Build: the `KidsWing` kit: the boy's room, the girl's room and art studio, and the shared bath.
3. Tests: `HouseSkinTests`.
4. Done when: `node scripts/unity.mjs verify` passes.

### HART-10: The halls

1. Requires: `HART-9`.
2. Build: the `Halls` kit: runners, consoles with candles, trinkets and vases, pictures and the dog-bedroom door.
3. Tests: `HouseSkinTests`.
4. Done when: `node scripts/unity.mjs verify` passes.

### HART-11: The game room

1. Requires: `HART-10`.
2. Build: the `GameRoom` kit.
3. Tests: `HouseSkinTests`.
4. Done when: `node scripts/unity.mjs verify` passes.

### HART-12: The gym

1. Requires: `HART-11`.
2. Build: the `Gym` kit.
3. Tests: `HouseSkinTests`.
4. Done when: `node scripts/unity.mjs verify` passes.

### HART-13: The garage

1. Requires: `HART-12`.
2. Build: the `Garage` kit.
3. Tests: `HouseSkinTests`.
4. Done when: `node scripts/unity.mjs verify` passes.

### HART-14: The pool room

1. Requires: `HART-13`.
2. Build: the `Pool` kit; the pool's simulated water keeps drawing itself.
3. Tests: `HouseSkinTests`.
4. Done when: `node scripts/unity.mjs verify` passes.

### HART-15: The garden and its fountain

1. Requires: `HART-14`.
2. Build: the `Garden` kit and section 4.13.
3. Tests: `HouseSkinTests`.
4. Done when: `node scripts/unity.mjs verify` passes.

### HART-16: The owner's first walkthrough

1. Requires: `HART-15`.
2. Build: the hand-built designs of rule 4.12.4; rules 4.13.1 and 4.13.2.
3. Tests: `HouseSkinTests`.
4. Done when: `node scripts/unity.mjs verify` passes.
5. Playground check: a smooth sports car in the garage; sack bean bags in the game room; a furnished boy's room; thick hedges that stop at the pool and garage walls and at every bench.

## Appendix: Implementation Progress

1. 2026-12-31, HART-1: `ModelSkin`; `HouseSkins` with surface copies (UVs from world meters, every triangle wound to face its box face's outward normal), the trim models and the fireplace brick and tile; `HouseBuilder.Rebuild` calls `HouseSkins.Build` after the stations. Every graybox house test passes unchanged with the skins drawn.
2. 2026-12-31, HART-2: twelve furniture and fireplace models, 228 to 2,536 triangles each; the mantel, logs, tile surround and both carpets. A box's top face runs u along -x, so a rug's texture offset starts from its east edge.
3. 2026-12-31, HART-3: doors, four fixtures, the mirror frame and probe, six pictures and the board. A baked reflection probe renders only reflection-probe static objects, so the first bake showed only sky. A UV quad's u runs along -x, because Unity mirrors Blender's x.
4. 2026-12-31, HART-4: `Pantry` 1,884, `GoldenRetriever` 21,494, each `GrassPatch` 3,360 and each `Bush` 3,680 triangles. A bush's leaves reach about 0.95 of its width from its center, so the first bushes poked through the walls; they are now 0.7 wide and the north row stands at z 7.2.
5. 2026-12-31, HART-5: `GoldenRetriever` 26,954 triangles. A tongue parented to the jaw exported off the jaw's frame and drew under the floor, so the tongue is fused into the jaw as a second material.
6. 2026-12-31, HART-6: 11 room kits exported (1 to 77 types each); every room's floor, walls and ceiling drawn; the 17 pocket doors at 1,364 triangles, sliding with their panels and lightening with their highlight; the Great Room's casings, window glass and firebox. A merged mesh of 600 wine bottles wrote a 44 MB kit, so merged meshes are written as one cylinder per connected piece.
7. 2026-12-31, HART-7: the `Kitchen` kit, 30 types and 215,268 triangles, the wine cellar 102,416 of them in about 600 turned bottles at 8 sides each; `art-source/roomkits/art.py` paints the 12 kit canvases (hills, seascape, color fields, geometric, botanical, sunset, mountains, circles, stripes, meadow, arches, harbor), and `HouseSkins` picks one per piece from its path.
8. 2026-12-31, HART-8: the `MasterSuite` kit, 44 types and 99,492 triangles: the bedroom's king bed, bench, nightstands, lamps, dressers, sofa, armchairs, rug and curtains; the bath's tub, showers, vanities, mirrors, toilet nook and towels; the closet's island and its 18 bays of hanging, folded and shelved clothes and shoes.
9. 2026-12-31, HART-9: the `KidsWing` kit, 77 types and 120,188 triangles: the boy's hero room, the girl's room and its art studio with easels, supply shelves, yarn baskets and posters, and the shared bath.
10. 2026-12-31, HART-10: the `Halls` kit, 15 types and 8,824 triangles, shared by all five halls: runners, walnut consoles with candles, trinkets and vases, 43 pictures each with its own painting, and the dog-bedroom door.
11. 2026-12-31, HART-11: the `GameRoom` kit, 32 types and about 58,000 triangles: drinks fridge, kitchenette, pool table and lamp, cue rack, pinball machines, arcade cabinets, ping-pong table, sectional, bean bags, console stand and TV; the posters' flat sheets draw kit paintings (`details.poster`).
12. 2026-12-31, HART-12: the `Gym` kit, 17 types and 28,252 triangles: squat rack, plate tree, dumbbell rack, bench, treadmills, elliptical, bike, rower, cable machine, towel shelf, water fountain, mirror, mats and the window doors, on oak.
13. 2026-12-31, HART-13: the `Garage` kit, 11 types and about 30,000 triangles: the garage door, shelving, cabinets, bins, workbench, pegboard and both bikes; the sports car is hand-built (`details.sports_car`), a body lofted through 49 rounded sections with wheel arches cut by its floor line, a glass canopy and five-spoke wheels, keeping the graybox's lights, wing, splitter and exhausts.
14. 2026-12-31, HART-14: the `Pool` kit, 25 types and 31,588 triangles: the window walls, diving board, slide, loungers, chairs, side tables, bins, bar, bar shelves and stools; the basin's walls and floors in pale aqua `PoolTile` (`details.pool_basin`). The six pool deck boxes are all named `Floor`, and their surface meshes first shared one asset, so the lawn showed through; a surface copy of a box whose siblings share its name now adds the sibling index to its mesh name (lesson 34).
15. 2026-12-31, HART-15: the `Garden` kit, 6 types and 294,628 triangles, nearly all leaf cards; the first hedges at 26 cards per square meter showed their smooth body, so they carry 55 larger cards. The kit models export vertex colors as linear data for the fur shader. With this leg every graybox renderer of the house draws through a skin, except the pool's simulated water.
16. 2026-12-31, HART-16: the owner's walkthrough. The car took four rounds: Catmull-Rom body lines overshot their keys into ripples, so they are monotone cubics; the arches cut a body only 5 cm thick over each wheel, so the fenders rise over the wheels; boxed headlights read as stuck-on tiles, so the lights are strips of the body surface. Hedges stood flush against the 0.2 m pool and garage walls, and a 0.3 m leaf card could step across one with no vertex inside it, so the blocker test samples along each card. The garden is 578,140 triangles, nearly all hedge leaves.
