# Furniture

Status: Approved, 2026-12-30.

Builds furniture: fixed objects that block the player and that hair can lie on. Four placeholder pieces, a couch, a chair, a coffee table and a dresser, are reusable prefabs labeled by name; the owner skins them later. Hair on furniture is a new zone shape, `DRAPE`, collected like a pile but shown as a fur blanket that settles over the piece's shape and hangs over its edges, thinning as hair is collected. The blanket's shape is simulated once, as cloth, when the Editor builds the scene; nothing simulates while the game runs. Draped hair never blocks movement, because the furniture under it already does.

## 1. Dependencies

| Leg | Provides | Used as |
|---|---|---|
| `HAIR-1` | `HairZoneShape { PILE, CARPET }`, `HairWorld.IsBlocking(ZoneId)`, `HairZoneDefinition(ZoneId Id, RoomId RoomId, Vector3 Center, double RadiusMeters, double InitialHair, HairZoneShape Shape)` | Rule 3.2 |
| `HAIR-2` | `HairZoneAuthoring`, `HairZoneRegistry` (collection colliders on layer `Hair`, blockers on layer `HairBlocker`), `PlaygroundBuilder` `Piles` table | Drape zones |
| `HAIR-3` | `HairPileVisual`, `HairCarpetVisual`, `HairVisuals.asset`, `Hair.mat` | `HairDrapeVisual` |
| `ART-5` | `Golden/CartoonFur` with wind and edge fade, `HairWispCard.png`, `DrapeFur.mat` (`docs/specs/25-art-pipeline.md` sections 4.5 and 5) | The drape's clumps |
| `HAIR-1` | `StableHash.Fnv1a32(string)`, `SeededRandom(uint)` with `NextDouble()` | The tuft scatter |
| `DOOR-2` | The north room, x from -10 to 10 and z from 10.5 to 24.5 | Placement |

## 2. Scope

1. `FURN-1`: `FurnitureAuthoring`, `FurnitureKind`, the four prefabs, and the north room's furniture.
2. `FURN-2`: `HairZoneShape.DRAPE`, `HairDrapeVisual`, drape zones on the couch, the coffee table and the dresser.
3. `FURN-3`: the cloth drape of rule 3.3, replacing `FURN-2`'s slab, fringe and spheres.
4. Out of scope: moving furniture, floor piles settling against furniture, final furniture art (`24-house-dressing.md`, Phase 3), lamps (`docs/specs/15-lighting.md`).

## 3. Rules

### 3.1 Furniture

1. A piece of furniture is fixed in place: static, never moved by the player or by physics.
2. Each piece has one `BoxCollider` on layer `Environment` covering its whole footprint up to its tallest part, so the player cannot walk into, onto or through it, and the focus and collection rays stop at it.
3. Each piece is labeled: its root object is named by its kind (`Couch`, `Chair`, `CoffeeTable`, `Dresser`), and `FurnitureAuthoring.Label` holds the same text.

### 3.2 Draped Hair

1. `DRAPE` is a zone shape for hair lying on furniture. `HairWorld.IsBlocking` is false for a `DRAPE` zone whatever its hair, so it never publishes `ZoneBlocked` or `ZoneUnblocked`.
2. A `DRAPE` zone's center is the middle of the surface it lies on, and its radius covers that surface. Collection targets it like any zone: its collection collider on layer `Hair` sits on the surface, so the crosshair fills over it.
3. `HairZoneRegistry` builds no blocker for a `DRAPE` zone.
4. `HairZoneAuthoring` gains `surface`, the `FurnitureAuthoring` the hair lies on; a `DRAPE` zone without one is a config problem `<zone>: a DRAPE zone needs a surface` at `GameRoot` load.

### 3.3 Drape Visual

1. The drape's shape is a cloth sheet that `DrapeCloth.Settle` simulates once, when `PlaygroundBuilder` builds the scene:
   1. The sheet is a grid of particles over the surface's top rectangle grown by 0.25 m on every side, spaced 0.05 m or less (the count per side is `ceil(length / 0.05) + 1`), in the top's rotation.
   2. Its obstacles are the scene's meshes whose renderer bounds meet the sheet's reach (the grown rectangle, from the floor to 0.5 m above the top), each an upright oriented box from its mesh bounds and transform, grown by 0.01 m, and the floor at y = 0.
   3. A particle above an obstacle whose top rises more than 0.48 m above the surface's top is cut: it does not move, and links and tufts that touch it are dropped. Walls and the dresser's table lamp cut the sheet; the couch's back and arms carry it.
   4. The sheet starts flat, 0.15 m above the highest grown obstacle top under a particle that is not cut, so no particle starts inside an obstacle.
   5. Verlet integration: gravity 9.81 m/s², velocity damping 0.02 per step, 240 steps of 1/60 s. Each step runs 6 passes of distance constraints, structural (grid neighbors) and shear (diagonals) at full stiffness and bend (two apart) at 0.3, then pushes every particle out of every obstacle: up through the top when the particle was above the top at the start of the step, else through the nearest face.
   6. A particle pushed up out of a top, or off the floor, rests: while it keeps touching, its x and z stay where they were at the start of the step (static friction). A particle that touched any obstacle in a step keeps no velocity into the next.
   7. The same inputs give the same sheet.
2. `DrapeFur.Build` covers the settled sheet with clumps of hair, the floor piles' hair balls, and returns one mesh:
   1. Clumps are scattered by area over the triangles of grid cells whose four corners are not cut, 60 per square meter of sheet, rounded down, from `SeededRandom(StableHash.Fnv1a32(zoneId))`. Their count is the `tuftCount` of rule 3.3.4.
   2. A clump is four square wisp cards, each three rows of two vertices (two quads), facing seeded directions through points 0.18 of its size from its center. Its size is 0.13 m times 0.7 to 1.3, and each card 0.85 to 1.15 of that. Its center sits 0.38 of its size above the sheet along the sheet's normal. One clump in about six (0.16) is loose: 1.35 times larger, centered 0.75 of its size above the sheet.
   3. Vertex colors follow `docs/specs/25-art-pipeline.md` section 4.4.5 by a vertex's height above the sheet, `t = clamp01(dot(p - root, normal) / size + 0.25)`: R (occlusion) `0.68 + 0.32 x t`, G (thinness) `0.45 + 0.5 x t`, B (wind sway) `t` times 0.85 on a loose clump and 0.12 on the rest. Normals point 0.6 along the sheet's normal and 0.4 away from the card's center. UVs map the whole `HairWispCard` texture onto each card.
   4. A clump is 24 vertices and 48 indices, laid out in scatter order, so the first `n` clumps are the first `48 x n` indices.
3. The builder saves the mesh as `Assets/Art/Placeholder/Drapes/<zoneId>.asset` and gives `HairDrapeVisual` the mesh, its clump count and `Assets/Art/Placeholder/Drapes/DrapeFur.mat`.
4. `HairDrapeVisual` draws, under the zone, a child `Drape` with a copy of the mesh, casting and receiving shadows. It shows `ceil(tuftCount x f)` clumps, where `f` is the displayed fraction eased as in `docs/specs/04-hair-world.md` rule 3.8.1, by setting the drawn index count to `48 x shown`; it changes the mesh only when that count changes. The mesh bounds stay those of the full drape.
5. The collection collider is a box over the top from 0.01 m above the top to 0.05 m above the higher of the top and the furniture's collider, so the crosshair reaches it first: 0.05 m thick on the coffee table and the dresser, and from y 0.46 to 0.96 on the couch, whose back and arms rise above its seat.
6. At `f` below the clean epsilon the drape hides; `ZonesRefilled` shows it again at full.

## 4. Types

```csharp
// Scripts/Runtime/Furniture/FurnitureKind.cs, namespace Golden.Runtime.Furniture
public enum FurnitureKind { COUCH, CHAIR, COFFEE_TABLE, DRESSER }

// Scripts/Runtime/Furniture/FurnitureAuthoring.cs
public sealed class FurnitureAuthoring : MonoBehaviour
{
    [SerializeField] private FurnitureKind kind;
    [SerializeField] private string label = "";
    [SerializeField] private Vector3 topCenterLocal;   // the surface hair lies on, in local space
    [SerializeField] private Vector2 topSize;           // x by z, meters
    public FurnitureKind Kind { get; }
    public string Label { get; }
    public (Vector3 Center, Vector2 Size, Quaternion Rotation) Top { get; }   // world space
}

// Scripts/Presentation/Hair/HairDrapeVisual.cs, namespace Golden.Presentation.Hair: binds like HairPileVisual.
public sealed class HairDrapeVisual : MonoBehaviour, IGameRootConsumer
{
    [SerializeField] private string zoneId;
    [SerializeField] private HairVisualConfig? config;
    [SerializeField] private Mesh? drapeMesh;
    [SerializeField] private int tuftCount;
    [SerializeField] private Material? furMaterial;
    public float DisplayedFraction { get; }
    public int TuftCount { get; }
    public int ShownTufts { get; }          // ceil(TuftCount x displayed), 0 when hidden
    public bool IsShown { get; }
    internal void Configure(string zoneId, HairVisualConfig config, Mesh? drapeMesh, int tuftCount, Material? furMaterial);
}

// Scripts/Presentation/Hair/DrapeCloth.cs
public readonly struct DrapeBox { public DrapeBox(Vector3 center, Vector3 halfSize, Quaternion rotation); }
internal static class DrapeCloth
{
    public const float Overhang = 0.25f, Spacing = 0.05f, DropHeight = 0.15f, MaxRise = 0.48f, Inflate = 0.01f;
    public const int Steps = 240, Passes = 6;
    // A grid of columns x rows world positions, row-major; live is false where the sheet is cut.
    public static Vector3[] Settle(Vector3 topCenter, Vector2 topSize, Quaternion topRotation, IReadOnlyList<DrapeBox> obstacles, out int columns, out int rows, out bool[] live);
}

// Scripts/Presentation/Hair/DrapeFur.cs
internal static class DrapeFur
{
    public const float Density = 60f, ClumpSize = 0.13f;
    public const int CardsPerClump = 4, VerticesPerTuft = 24, IndicesPerTuft = 48;
    public static Mesh Build(Vector3[] sheet, bool[] live, int columns, int rows, string zoneId, out int tuftCount);
}
```

`HairZoneShape` appends `DRAPE` after `CARPET`.

## 5. Configuration

Prefabs in `Assets/Prefabs/Furniture/`, built by `PlaygroundBuilder` from boxes without colliders under the root, each root holding one `BoxCollider` (rule 3.1.2), `FurnitureAuthoring`, and `isStatic` true. Sizes in meters, x by y by z, the front facing local -z:

| Prefab | Parts | Collider | Top (center, size) | Material |
|---|---|---|---|---|
| `Couch` | `Seat` (2.2, 0.45, 0.9) at y 0.225; `Back` (2.2, 0.45, 0.2) on the back edge from y 0.45; `ArmLeft`, `ArmRight` (0.2, 0.2, 0.9) on the seat's ends from y 0.45 | (2.2, 0.9, 0.9) | (0, 0.45, -0.1), (1.8, 0.7) | `Fabric.mat` `#5B7C99` |
| `Chair` | `Seat` (0.5, 0.05, 0.5) at y 0.45; four `Leg`s (0.04, 0.45, 0.04); `Back` (0.5, 0.5, 0.05) on the back edge from y 0.47 | (0.5, 0.97, 0.5) | (0, 0.475, 0), (0.5, 0.5) | `Wood.mat` `#8D6E63` |
| `CoffeeTable` | `Top` (1.2, 0.05, 0.6) at y 0.4; four `Leg`s (0.05, 0.4, 0.05) | (1.2, 0.425, 0.6) | (0, 0.425, 0), (1.2, 0.6) | `Wood.mat` |
| `Dresser` | `Body` (1.2, 1.0, 0.5); three `Drawer` lines (1.1, 0.01, 0.01) on the front at y 0.3, 0.6, 0.85 | (1.2, 1.0, 0.5) | (0, 1.0, 0), (1.2, 0.5) | `DarkWood.mat` `#6D4C41`, lines `Letter.mat` |

The north room's furniture, a root `Furniture` holding one instance of each:

| Piece | Position | Yaw |
|---|---|---|
| `Couch` | (-6, 0, 23.95) | 0, facing south |
| `CoffeeTable` | (-6, 0, 22.35) | 0 |
| `Chair` | (-8.4, 0, 22.2) | 90, facing east |
| `Dresser` | (9.75, 0, 19) | -90, facing west |

`FURN-2` drape zones, in room `north-room`, added to the builder's zone table with their surface:

| Zone | Surface | Radius | Hair |
|---|---|---|---|
| `pg-drape-couch` | `Couch` | 1.0 m | 80 |
| `pg-drape-table` | `CoffeeTable` | 0.6 m | 30 |
| `pg-drape-dresser` | `Dresser` | 0.6 m | 40 |

Total playground hair becomes 1,270.

## 6. Unity Components

| Component | Assembly | File | Does |
|---|---|---|---|
| `FurnitureAuthoring` | `Golden.Runtime` | `Scripts/Runtime/Furniture/FurnitureAuthoring.cs` | Holds the kind, label and top surface |
| `HairDrapeVisual` | `Golden.Presentation` | `Scripts/Presentation/Hair/HairDrapeVisual.cs` | Rule 3.3.4 and 3.3.6: reads the zone's remaining fraction, draws the baked drape and sets how many tufts show |
| `DrapeCloth`, `DrapeFur` | `Golden.Presentation` | `Scripts/Presentation/Hair/DrapeCloth.cs`, `DrapeFur.cs` | Rules 3.3.1 and 3.3.2, called by `PlaygroundBuilder`; plain math with no scene |

## 7. Playground

`FURN-1` adds the root `Furniture` and the prefabs; `FURN-2` adds the three drape zones under `HairZones`, each with `HairDrapeVisual`.

## 8. Tests

| Tier | Class | Cases |
|---|---|---|
| Unit (EditMode) | `DrapeZoneTests` | A `DRAPE` zone never blocks at full or empty hair and publishes no `ZoneBlocked` or `ZoneUnblocked`; it is collected and counts toward cleanliness like a pile |
| Functional (PlayMode) | `FurnitureTests` | The four pieces exist under `Furniture` named and labeled by kind, static, each with one `Environment` box collider; walking into each for 2 s leaves the player outside its collider; a ray down onto the coffee table stops at y 0.425 |
| Functional (PlayMode) | `DrapeTests` | The three drape zones load in `north-room` with no blocker; the crosshair fills aimed at the couch drape; tweezer clicks take hair from it; a full drape shows every tuft, and after half its hair is removed it shows `ceil(0.5 x TuftCount)` within 1 s with the drawn index count `48 x ShownTufts`; clearing it hides the visual; a `DRAPE` zone without a surface is a config problem |
| Functional (PlayMode) | `DrapeClothTests` | A sheet over a lone 1.2 by 0.6 m table top at y 0.425 settles with its middle within 0.02 m above the top and a particle on every side's edge hanging at least 0.15 m below it; no particle ends inside an obstacle; an obstacle rising 0.5 m cuts the sheet and one rising 0.4 m carries it, the sheet resting on its top; two settles give the same positions; the couch drape's tuft roots include some over the seat (y below 0.6) and some over the back (y above 0.85); `DrapeFur.Build` gives `floor(60 x area)` clumps, 24 vertices and 48 indices each, every vertex with R at least 0.6 and G at least 0.45 |
| Functional (PlayMode) | `HairZoneLoadTests` changes | Twelve zones holding 1,270 hair |

## 9. Legs

### FURN-1: Furniture

1. Requires: DOOR-2.
2. Build: section 4 `FurnitureKind` and `FurnitureAuthoring` following rule 3.1; the prefabs and placement of section 5.
3. Tests: `FurnitureTests`.
4. Done when: `node scripts/unity.mjs verify` passes.
5. Playground check: Walk into the north room; the couch, coffee table, chair and dresser stand in place and block you.

### FURN-2: Hair on furniture

1. Requires: FURN-1, HAIR-3.
2. Build: `HairZoneShape.DRAPE` following rule 3.2; `HairDrapeVisual` following rule 3.3; the drape zones of section 5.
3. Tests: `DrapeZoneTests`, `DrapeTests`, the `HairZoneLoadTests` changes.
4. Done when: `node scripts/unity.mjs verify` passes.
5. Playground check: Hair lies over the couch, the coffee table and the dresser and hangs over their edges; pluck it and watch the layer thin until the furniture is bare.

### FURN-3: Cloth drape

1. Requires: FURN-2, ART-4.
2. Build: `DrapeCloth` and `DrapeFur` following rules 3.3.1 and 3.3.2; `HairDrapeVisual` following rules 3.3.4 to 3.3.6, replacing the slab, fringe and spheres; `PlaygroundBuilder` bakes and saves the three drape meshes (rule 3.3.3).
3. Tests: `DrapeClothTests`, the `DrapeTests` changes.
4. Done when: `node scripts/unity.mjs verify` passes.
5. Playground check: Fur lies over the couch seat, arms and back, the coffee table and the dresser, and hangs down their sides. Pluck it and watch it thin tuft by tuft until the furniture is bare.

## Appendix: Implementation Progress

1. 2026-12-30, FURN-1, FURN-2: FURN-1: `FurnitureKind`, `FurnitureAuthoring`, the `Couch`, `Chair`, `CoffeeTable` and `Dresser` prefabs in `Assets/Prefabs/Furniture` (static, one `Environment` box collider each, parts without colliders), and the root `Furniture` in the north room. FURN-2: `HairZoneShape.DRAPE`, never blocking; `HairZoneAuthoring.surface`, a drape target collider and no blocker (`BlockerCollider` is null for a drape); the `a DRAPE zone needs a surface` problem from `HairZoneRegistry`; `HairDrapeVisual` with layer, fringe and tufts; `pg-drape-couch`, `pg-drape-table` and `pg-drape-dresser` (1,270 hair in all). Rule 3.3.2 now lifts the couch target above its back. `DrapeZoneTests`, `FurnitureTests`, `DrapeTests` and the zone and HUD test updates pass; EditMode 381 of 381, PlayMode 182 of 182 in the Editor.
2. 2026-12-31, FURN-3: `DrapeCloth` settles each drape sheet once in `PlaygroundBuilder`, against every scene mesh in reach, as upright boxes. `DrapeFur` covers it in crossed-strip tufts drawn with the pile `HairFur.mat`. The three meshes are saved in `Assets/Art/Placeholder/Drapes`, and the whole playground rebuild, bakes included, takes about 6 s. While building, the leg added three rules: the sheet starts above the highest obstacle it can land on; a particle that starts a step above a box leaves it through its top; and a particle resting on a top keeps its place (static friction). Before those rules, the dresser's sheet slid off past the wall, and sheets slid off narrow tops. The cut limit is 0.48 m, measured on obstacles that are not grown, so the couch back (0.45 m) carries the sheet and the table lamp (0.5 m) cuts a hole. `HairDrapeVisual` no longer builds the slab, fringe and spheres; it changes the drawn index count only when the shown tuft count changes. `DrapeClothTests` (5) and the `DrapeTests` changes pass. The house scene is rebuilt after the playground (lesson 32). Batch verify: EditMode 381 of 381, coverage lowest 100%, PlayMode 272 of 272 after rebasing on HART-5, build passes.
3. 2026-12-31, ART-5 (`docs/specs/25-art-pipeline.md`): the drape's crossed strips became clumps of hair balls, four wisp cards each at 160 per square meter, in their own `DrapeFur.mat` with wind; the sheet, the cut, the thinning and the tests' checks are unchanged, and `TheFurHas160ClumpsPerSquareMeterOfTwentyFourVerticesAndFortyEightIndices` takes the new counts.
4. 2027-01-01, HFX-1 (`docs/specs/28-hair-at-scale.md`): the drape's fur is shell fur on its settled cloth, with sparse strays of 60 clumps per square meter 0.13 m across on `HairTuftCard`; the tufts taken are those nearest the tool; the test is `TheFurHas60ClumpsPerSquareMeterOfTwentyFourVerticesAndFortyEightIndices`.
