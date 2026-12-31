# Furniture

Status: Approved, 2026-12-30.

Builds furniture: fixed objects that block the player and that hair can lie on. Four placeholder pieces, a couch, a chair, a coffee table and a dresser, are reusable prefabs labeled by name; the owner skins them later. Hair on furniture is a new zone shape, `DRAPE`, collected like a pile but shown as a fur layer that covers the piece's top and hangs over its edges, thinning as hair is collected. Draped hair never blocks movement, because the furniture under it already does.

## 1. Dependencies

| Leg | Provides | Used as |
|---|---|---|
| `HAIR-1` | `HairZoneShape { PILE, CARPET }`, `HairWorld.IsBlocking(ZoneId)`, `HairZoneDefinition(ZoneId Id, RoomId RoomId, Vector3 Center, double RadiusMeters, double InitialHair, HairZoneShape Shape)` | Rule 3.2 |
| `HAIR-2` | `HairZoneAuthoring`, `HairZoneRegistry` (collection colliders on layer `Hair`, blockers on layer `HairBlocker`), `PlaygroundBuilder` `Piles` table | Drape zones |
| `HAIR-3` | `HairPileVisual`, `HairCarpetVisual`, `HairVisuals.asset`, `Hair.mat` | `HairDrapeVisual` |
| `DOOR-2` | The north room, x from -10 to 10 and z from 10.5 to 24.5 | Placement |

## 2. Scope

1. `FURN-1`: `FurnitureAuthoring`, `FurnitureKind`, the four prefabs, and the north room's furniture.
2. `FURN-2`: `HairZoneShape.DRAPE`, `HairDrapeVisual`, drape zones on the couch, the coffee table and the dresser.
3. Out of scope: moving furniture, final furniture art (`24-house-dressing.md`, Phase 3), lamps (`docs/specs/15-lighting.md`).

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

1. `HairDrapeVisual` reads the surface's top rectangle (its `FurnitureAuthoring.Top`, in world space) and builds, under the zone, in `Hair.mat`:
   1. `Layer`: a slab over the whole top, 0.03 m larger than the top on every side, of thickness `0.06 * sqrt(f)` m, where `f` is the zone's remaining fraction.
   2. `Fringe`: four skirts, one per top edge, hanging down from the slab's edge by `0.25 * f` m, 0.015 m thick.
   3. `Tufts`: 12 small flattened spheres scattered on the slab by a fixed seed of the zone id, scaled by `f`.
2. The collection collider is a box over the slab from 0.01 m above the top to 0.05 m above the higher of the top and the furniture's collider, so the crosshair reaches it first: 0.05 m thick on the coffee table and the dresser, and from y 0.46 to 0.96 on the couch, whose back and arms rise above its seat.
3. At `f` below the clean epsilon the visual hides; `ZonesRefilled` shows it again at full.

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
public sealed class HairDrapeVisual : MonoBehaviour { }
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
| `HairDrapeVisual` | `Golden.Presentation` | `Scripts/Presentation/Hair/HairDrapeVisual.cs` | Rule 3.3: reads the zone's remaining fraction and the surface's top, builds and resizes the fur layer |

## 7. Playground

`FURN-1` adds the root `Furniture` and the prefabs; `FURN-2` adds the three drape zones under `HairZones`, each with `HairDrapeVisual`.

## 8. Tests

| Tier | Class | Cases |
|---|---|---|
| Unit (EditMode) | `DrapeZoneTests` | A `DRAPE` zone never blocks at full or empty hair and publishes no `ZoneBlocked` or `ZoneUnblocked`; it is collected and counts toward cleanliness like a pile |
| Functional (PlayMode) | `FurnitureTests` | The four pieces exist under `Furniture` named and labeled by kind, static, each with one `Environment` box collider; walking into each for 2 s leaves the player outside its collider; a ray down onto the coffee table stops at y 0.425 |
| Functional (PlayMode) | `DrapeTests` | The three drape zones load in `north-room` with no blocker; the crosshair fills aimed at the couch drape; tweezer clicks take hair from it; the layer thins and the fringe shortens as `f` falls; clearing it hides the visual; a `DRAPE` zone without a surface is a config problem |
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

## Appendix: Implementation Progress

1. 2026-12-30, FURN-1, FURN-2: FURN-1: `FurnitureKind`, `FurnitureAuthoring`, the `Couch`, `Chair`, `CoffeeTable` and `Dresser` prefabs in `Assets/Prefabs/Furniture` (static, one `Environment` box collider each, parts without colliders), and the root `Furniture` in the north room. FURN-2: `HairZoneShape.DRAPE`, never blocking; `HairZoneAuthoring.surface`, a drape target collider and no blocker (`BlockerCollider` is null for a drape); the `a DRAPE zone needs a surface` problem from `HairZoneRegistry`; `HairDrapeVisual` with layer, fringe and tufts; `pg-drape-couch`, `pg-drape-table` and `pg-drape-dresser` (1,270 hair in all). Rule 3.3.2 now lifts the couch target above its back. `DrapeZoneTests`, `FurnitureTests`, `DrapeTests` and the zone and HUD test updates pass; EditMode 381 of 381, PlayMode 182 of 182 in the Editor.
