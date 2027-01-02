# Room Hair

Status: Approved, 2027-01-01. The room table of rule 3.1 is approved; each room's layout is approved on its own row, in turn.

Every room's starting hair, laid out with the Great Room's layout (docs/specs/23-house-graybox.md rule 3.21) as its blueprint, and the developer panel's `Rooms` commands that set the player down in any room.

## 1. Dependencies

1. `Golden.Core.Hair.HairLayoutPlan`, `HairShore`, `HairDeepening`, `HairTaper`, `HairLane`, `HairGate`, `HairLayoutPile` and `HairLayout.Piles(HairLayoutPlan plan)`, as docs/specs/23-house-graybox.md rule 3.21.2 states them.
2. `Golden.Editor.HouseHair`, which builds the root `HairZones` (docs/specs/23-house-graybox.md rule 3.21).
3. `Golden.Runtime.Player.PlayerMotor.Teleport(Vector3 position)` and `PlayerLook.SetAim(float yawDegrees, float pitchDegrees)`.
4. `Golden.DevTools.Panel.IDevCommand`, `DevContext` and `DevCommandCatalog` (docs/specs/10-hud-and-devtools.md rule 3.3).
5. `Golden.Presentation.Hair.HairRevealer` and `HairRoomVolume` (docs/specs/28-hair-at-scale.md rule 3.1.4).

## 2. Scope

1. The room table: each room's brief and its approval.
2. The kitchen's layout.
3. One landing per room and a developer command per landing.
4. The layouts of the garage, the garden, the pool, the game room, the weight room, the girl's room, the boy's room and the kids' bath.
5. The pool's wet hair and the hair floating on its water.

## 3. Rules

### 3.1 The Room Table

1. Each room's hair is a `HairLayoutPlan` in `HouseHair`, with its own id prefix, its level room, and drapes on named furniture.
2. A row moves from Pending to In review when its layout is built, and from In review to Approved when the owner approves it.

| Room | Brief | Status |
|---|---|---|
| Great Room | An ocean of hair in the east that holds the master bedroom and east hall doors and leads toward the pantry; about half full across the room, thinning toward the kitchen door; extra-large heaps at the west hall door (docs/specs/23-house-graybox.md rule 3.21) | Approved, 2027-01-01 |
| Kitchen | Both lanes beside the island held by hair and cleared to pass; fuller toward the appliances; a large share on and round the table; an easy way in from the Great Room; the wine cellar left clear for Goldie (rule 3.2) | Approved, 2027-01-01 |
| Garage | A good share blocking (rule 3.4); the car mostly covered; the way to the garden door mostly held | In review |
| Garden | Light hair, mostly in small patches in corners and on a few benches (rule 3.5) | In review |
| Pool | Fairly covered; large heaps on one lounger more than the others, a lot on the slide, the diving board and the bar; light hair on the other chairs; some hair by the pool reads as wet, and hair floats on the water (rules 3.6 and 3.12) | In review |
| Game room | Covered heavily, so the player weighs another way round; a long task to get through (rule 3.7) | In review |
| Weight room | A lot of hair, gathered on the equipment; an easy way to the next door (rule 3.8) | In review |
| Girl's room | A lot of hair, hard to move through (rule 3.9) | In review |
| Boy's room | A lot of hair, hard to move through (rule 3.10) | In review |
| Kids' bath | A little hair (rule 3.11) | In review |

### 3.2 The Kitchen

1. The plan: prefix `house-kt-heap-`, room `house-kitchen`, x -30.48 to -10.87, z -9.144 to -1.4 (the north wall's cabinet fronts), spacing 2.0 m, seed 2028, 72 hair per square meter at depth 1, base fill 0.5.

| Part | Value | Purpose |
|---|---|---|
| Shore | Direction +z, from z -6.0 to -2.6, waving 0.6 m every 5.0 m | Full toward the appliances |
| Deepening | Direction +z, from z -5.5 to -3.0, scale 1.6 | Taller toward the appliances |
| Taper | At (-13.2, -7.5), 1.4 to 3.2 m, scale 1.7 | More round the table |
| Lane | (-10.4, -5.5) to (-16.5, -5.5), 0.9 m each side | The way in from the Great Room |
| Lane | (-23.6, -5.0) to (-19.4, -5.0), 0.8 m each side | The island stands clear of heaps |
| Lane | (-15.0, -2.5) to (-11.8, -2.5), 2.0 m each side | The wine cellar stands clear |

| Gate | Center | Radius (m) | Depth | Purpose |
|---|---|---|---|---|
| `house-kt-pile-island-north` | (-21.5, -2.8) | 1.55 | 1.6 | Holds the lane north of the island |
| `house-kt-pile-island-south` | (-21.5, -7.7) | 1.6 | 1.5 | Holds the lane south of the island |
| `house-kt-pile-table` | (-13.2, -7.6) | 1.3 | 1.3 | The heap under the table |

2. Cover: the kitchen is 40% to 70% under heaps; the floor north of the island and west of x -17 is at least 70% under heaps; the cellar's floor (x > -15.9, z > -4.4) and the way in are bare; within 1.6 m of the table's center is at least 60% under heaps. Each lane beside the island has a line across it with no gap of the player's width.
3. The kitchen table carries the drape `house-kt-drape-kitchentable` at 360 hair per square meter of top, twice a Great Room drape.

### 3.3 Landings

1. The root `RoomLandings` holds one `RoomLanding` per row of rule 3.3.2, named for its room, a step past the door a player first meets, facing into the room, and clear of every heap by the player's radius.
2. The landings:

| Room | Point (x, z) | Facing (yaw) |
|---|---|---|
| `house-great-room` | (0, -8.6) | 0 |
| `house-kitchen` | (-11.7, -5.5) | 270 |
| `house-garage` | (-31.5, -6.0) | 270 |
| `house-garden` | (-39.0, 3.5) | 0 |
| `house-pool` | (-22.2, 14.6) | 0 |
| `house-game-room` | (-20.0, 11.6) | 90 |
| `house-gym` | (9.75, 14.4) | 0 |
| `house-kid-girl` | (17.5, 14.4) | 0 |
| `house-kid-boy` | (26.0, 5.2) | 0 |
| `house-kids-bath` | (34.3, 11.5) | 90 |
| `house-master-bedroom` | (12.5, -3.91) | 90 |
| `house-master-bath` | (24.0, -2.6) | 90 |
| `house-master-closet` | (24.0, -7.0) | 90 |
| `house-hall-west` | (-12.8, 2.57) | 270 |
| `house-hall-pool` | (-22.2, 4.6) | 0 |
| `house-hall-east` | (12.5, 3.05) | 90 |
| `house-hall-north` | (12.0, 12.1) | 90 |
| `house-hall-kids` | (21.55, 5.0) | 0 |

3. The developer panel's `Rooms` section holds one `Go to <room>` button per landing, in the table's order. A button moves the player to the landing at rest, facing its yaw, level, whatever the doors and the hair; the room's hair then draws, as it does for any room the player stands in. In a scene with no landing for the room, the panel logs the failure.

### 3.4 to 3.11 The Other Rooms

1. Every plan below uses spacing 2.0 m and 72 hair per square meter at depth 1, and lives in `HouseRoomPlans`. Drape densities: light 90, usual 180, heavy 360 and very heavy 540 hair per square meter of top. A way in runs from each room's first door to past its landing (rule 3.3).

| Rule | Room | Prefix | Interior (x; z) | Seed | Base fill | Shore | Deepening | Tapers |
|---|---|---|---|---|---|---|---|---|
| 3.4 | `house-garage` | `house-ga-` | -43.0 to -30.68; -9.144 to 2.5 | 2029 | 0.55 | +z from -3.0 to 0.5, 0.5 m every 5.0 m | +z from -3.0 to 0.0, 1.4 | None |
| 3.5 | `house-garden` | `house-gd-` | -51.0 to -35.2; 2.7 to 29.7 | 2036 | 0 | None | None | None |
| 3.6 | `house-pool` | `house-pl-` | -35.0 to -19.0; 13.8 to 29.7 | 2030 | 0.6 | None | None | None |
| 3.7 | `house-game-room` | `house-gm-` | -20.8 to 6.4; 6.6 to 13.4 | 2031 | 0.85 | None | +x from -18.0 to -12.0, 1.6 | None |
| 3.8 | `house-gym` | `house-gy-` | -1.4 to 12.0; 13.6 to 21.2 | 2032 | 0.25 | None | None | Scale 3.0, 0.8 to 2.4 m, at (0.9, 19.6), (5.1, 19.85), (8.3, 19.9), (0.0, 16.8) and (4.6, 14.15) |
| 3.9 | `house-kid-girl` | `house-kg-` | 15.4 to 33.3; 13.6 to 21.0 | 2033 | 0.75 | None | +x from 18.0 to 22.0, 1.4 | None |
| 3.10 | `house-kid-boy` | `house-kb-` | 24.2 to 33.3; 4.4 to 13.4 | 2034 | 0.75 | None | +z from 5.5 to 8.0, 1.4 | None |
| 3.11 | `house-kids-bath` | `house-kk-` | 33.5 to 39.5; 9.6 to 17.2 | 2035 | 0.2 | None | None | None |

2. Lanes:

| Room | Lane | Half width (m) | Purpose |
|---|---|---|---|
| Garage | (-30.5, -6.0) to (-32.6, -6.0) | 0.7 | The way in from the kitchen |
| Pool | (-30.5, z) to (-23.5, z) for z 20.0, 21.75 and 23.5 | 0.75 | The water stays bare |
| Pool | (-22.2, 13.8) to (-22.2, 15.8) | 0.6 | The way in from the pool hall |
| Game room | (-20.9, 11.6) to (-19.3, 11.6) | 0.6 | The way in from the pool hall |
| Weight room | (9.75, 13.6) to (8.2, 15.6) to (2.0, 15.6) to (0.4, 13.6) | 0.7 | The easy way from the north hall door to the game room door |
| Girl's room | (17.5, 13.6) to (17.5, 15.2) | 0.6 | The way in from the north hall |
| Boy's room | (26.0, 4.4) to (26.0, 6.0) | 0.6 | The way in from the east hall |
| Kids' bath | (33.5, 11.5) to (34.8, 11.5) and (33.5, 15.3) to (34.8, 15.3) | 0.6 | The ways in from both bedrooms |

3. Gates:

| Gate | Center | Radius (m) | Depth | Purpose |
|---|---|---|---|---|
| `house-ga-pile-car-south` | (-36.8, -6.7) | 1.8 | 1.3 | Buries the car |
| `house-ga-pile-car-north` | (-36.8, -4.6) | 1.8 | 1.3 | Buries the car |
| `house-ga-pile-garden-door` | (-39.0, 1.3) | 1.6 | 1.6 | Holds the way to the garden door |
| `house-gd-pile-north-west` | (-49.2, 25.6) | 0.9 | 0.8 | A corner patch |
| `house-gd-pile-south-west` | (-49.1, 4.6) | 1.0 | 0.8 | A corner patch |
| `house-gd-pile-north-east` | (-37.0, 27.8) | 1.0 | 0.8 | A corner patch |
| `house-gd-pile-south-east` | (-37.0, 7.2) | 0.9 | 0.8 | A corner patch |
| `house-pl-pile-lounger` | (-30.05, 16.0) | 1.2 | 1.8 | The heaped lounger |
| `house-pl-pile-slide` | (-23.6, 25.2) | 1.3 | 1.5 | The slide |
| `house-pl-pile-slide-ladder` | (-22.3, 26.4) | 1.0 | 1.8 | The slide's ladder |
| `house-pl-pile-diving-board` | (-33.0, 21.75) | 1.3 | 1.5 | The diving board |
| `house-pl-pile-bar` | (-21.8, 28.0) | 1.4 | 1.5 | The bar |
| `house-gm-pile-gym-door` | (0.4, 12.2) | 1.6 | 1.8 | Holds the game room's door to the weight room |
| `house-gy-pile-squat-rack` | (0.9, 19.6) | 1.3 | 1.6 | The squat rack |

4. Drapes, each id the room prefix, `drape-` and the piece's name in lower case:

| Room | Root | Very heavy | Heavy | Usual | Light |
|---|---|---|---|---|---|
| Garden | `Garden` | None | None | `BenchWestNook`, `BenchNorthWalk`, `BenchSouthNook` | None |
| Pool | `PoolFurniture` | `PoolLounger2`, `PoolSlide`, `PoolDivingBoard`, `PoolBarCounter` | None | None | `PoolLounger1`, `PoolLounger3`, `PoolLounger4`, `PoolChair1` to `PoolChair4` |
| Game room | `GameRoomFurniture` | None | `PoolTable`, `PingPongTable`, `SectionalMain`, `SectionalReturn`, `LoungeCoffeeTable` | None | None |
| Weight room | `GymFurniture` | `GymBench`, `GymTreadmill1`, `GymTreadmill2`, `GymRower`, `GymElliptical`, `GymExerciseBike`, `GymDumbbellRack` | None | None | None |
| Girl's room | `KidGirlFurniture` | `GirlBed` | `CraftTable` | None | None |
| Boy's room | `KidBoyFurniture` | `BoyBed` | `BoyDesk` | None | None |

5. Cover, the share of each interior under heaps: the garage 70% to 95%, with the car's footprint (x -37.8 to -35.8, z -7.9 to -3.4) at least 90% and the way to the garden door held; the garden 0.5% to 5%; the pool 50% to 75%, with its water (x -31.0 to -23.0, z 19.5 to 24.0) at most 2%; the game room at least 80%, with the door to the weight room held; the weight room 25% to 55%, with its way between doors clear of hair by the player's radius; each bedroom 65% to 95%; the kids' bath 5% to 30%.

### 3.12 Wet and Floating Hair

1. Every pool heap is as wet as `HairWetness.Of` gives for its center and radius beside the water (x -31.0 to -23.0, z 19.5 to 24.0) with a reach of 1.5 m: 1 where the heap reaches the water, falling to 0 as its edge lies 1.5 m away. Every other heap is dry. Wet fur is darker (its color times 1 less 0.55 times the wetness), lies flatter (its shell height times 1 less 0.35 times the wetness), lets little light through (its translucency times 1 less 0.8 times the wetness) and glints with a tight highlight as strong as it is wet. Wetness changes only the look; collecting, blockers and hair counts are as for a dry heap.
2. Fourteen clumps of 40 loose strands each, 0.08 to 0.22 m long, float on the water. Each rides the surface 4 mm above the wave height at its point, drifts no faster than 0.15 m/s on a slow looping path, turns 3 degrees a second, and keeps its center 0.3 m inside the water's edge. The clumps are no hair zone: no tool collects them and they count toward no total. They share `FloatingHair.mat`, URP Lit in the hair's root color (hex 6B4420) at smoothness 0.75, drawn on both faces, and hide while presentation is hidden.

## 4. Types

### 4.1 RHAIR-1, Golden.Runtime

```csharp
public sealed class RoomLanding : MonoBehaviour
{
    public string RoomId { get; }
    internal void Configure(string room);
    public void Land(PlayerMotor motor, PlayerLook? look);
}
```

### 4.2 RHAIR-1, Golden.DevTools

```csharp
public sealed class GoToRoomCommand : IDevCommand
{
    public const string RoomsGroup = "Rooms";
    public GoToRoomCommand(string room, string label);
    public string Room { get; }
}
```

### 4.3 RHAIR-3, Golden.Core and Golden.Presentation

```csharp
public static class HairWetness
{
    public static double Of(double x, double z, double radius, double minX, double maxX, double minZ, double maxZ, double reach);
}

public sealed class PoolFloatingHair : MonoBehaviour
{
    public const float EdgeMargin = 0.3f;
    public const float RideHeight = 0.004f;
    public const float MaxDriftSpeed = 0.15f;
    internal void Configure(int clumpCount, int strands, int randomSeed, Material? strandMaterial);
    internal Transform[] Clumps { get; }
}
```

`HairPileVisual` carries its wetness and sends it to the shell shader in its instance's second data value, which no other shader reads. `PoolWater` exposes its rectangle's `Size`.

### 4.4 RHAIR-1 to RHAIR-3, Golden.Editor

1. `HouseHair.KitchenPlan`, the plan of rule 3.2.1, and the room list `HouseHair` builds from: room, plan, furniture root, drape prefix and drapes.
2. `HouseLandings.Build(Scene scene)`, run after `HouseHair.Build`, and its table of rule 3.3.2.
3. `HouseRoomPlans`: the plans of rules 3.4 to 3.11 and their room list, which `HouseHair` builds after its own.
4. `HouseHair` sets each pool heap's wetness (rule 3.12.1); `HousePool` puts `PoolFloatingHair` on the water with `FloatingHair.mat` (rule 3.12.2).

## 5. Configuration

The plans live in `HouseHair` beside the Great Room's, as docs/specs/23-house-graybox.md rule 3.21.3 places them.

## 6. Unity Components

1. `RoomLanding` reads its transform and writes the player's position and aim through `PlayerMotor.Teleport` and `PlayerLook.SetAim`.
2. `PoolFloatingHair` reads `PoolWater`'s surface height and writes only its clumps' transforms.

## 7. Playground

The playground has no landings; its `Rooms` buttons log that the scene has no landing.

## 8. Tests

| Tier | Test | Checks |
|---|---|---|
| Functional (PlayMode) | `HouseSkinTests` | The floating clumps draw themselves, as the water does, with no skin |
| Unit (EditMode) | `HairWetnessTests` | Rule 3.12.1: a heap reaching the water is soaked, wetness falls with its edge's distance, a heap past the reach is dry, a reach that is not positive is refused |
| Functional (PlayMode) | `HouseRoomHairTests` | Rule 3.12: each pool heap's wetness, every other heap dry, fourteen clumps on the water riding its surface and drifting no faster than the limit; rules 3.4 to 3.11: every room's zones and cover, the buried car, the bare water, the held doors and the weight room's clear way; rule 3.2: the kitchen's zones, the held lanes, the cover, the clear cellar and way in; rule 3.3: one landing per command, each in its room and clear of every heap, and `Go to Kitchen` sets the player down facing west with the kitchen's hair drawn |
| Functional (PlayMode) | `HouseHairTests` | The Great Room's own zones, with other rooms' zones beside them |
| Functional (PlayMode) | `DevPanelTests` | The panel's sections end with `Rooms` |

## 9. Legs

### RHAIR-1: Kitchen and landings

1. Requires: `HOUSE-20`.
2. Build: rules 3.1 to 3.3; `RoomLanding`, `GoToRoomCommand`, `HouseLandings`, the kitchen plan and the room list in `HouseHair`.
3. Tests: `HouseRoomHairTests`; `HouseHairTests` counts the Great Room's zones only.
4. Done when: every gate passes and the kitchen row is In review.
5. Playground check: the developer panel shows the `Rooms` section.

### RHAIR-2: The other rooms

1. Requires: `RHAIR-1`.
2. Build: rules 3.4 to 3.11; `HouseRoomPlans`.
3. Tests: `HouseRoomHairTests` for rules 3.4 to 3.11.
4. Done when: every gate passes and each row of rule 3.1 but the pool's wet and floating hair is In review.
5. Playground check: unchanged.

### RHAIR-3: Wet and floating hair

1. Requires: `RHAIR-2`.
2. Build: rule 3.12.
3. Tests: rule 3.12's tests.
4. Done when: every gate passes and the pool row is In review in full.
5. Playground check: unchanged.

## Appendix: Implementation Progress

1. 2027-01-01, RHAIR-1: the kitchen and the landings, built for the owner's review. The kitchen holds 22 heaps and 6,820 hair in them, 53% of its floor under heaps, with the table's drape beside them. The landings of the east hall, the master bedroom and the west hall stand 0.8 m to 1.1 m past their doors, clear of the Great Room's gate heaps that reach through the wall. Batch verify: EditMode 1,019 of 1,019, coverage lowest 96.43%, PlayMode 507 of 507, build and smoke pass.
2. 2027-01-01, RHAIR-2: the kitchen row approved by the owner; the other eight rooms laid out for review. The garden's corner patches stand inside its hedge border, on the paths; the slide's drape covers only its 0.7 m platform, so a second gate heap stands at its ladder. Batch verify: EditMode 1,019 of 1,019, coverage lowest 96.43%, PlayMode 509 of 509, build and smoke pass.
3. 2027-01-01, RHAIR-3: 23 of the pool's heaps are wet, from 0.09 to 1.0; fourteen clumps float on the water. The first wet look, darkening by 0.45 with a faint glint, read too weakly from the deck and was strengthened to rule 3.12.1's values. `HouseSkinTests` lets the floating clumps draw with no skin, as the water does. Batch verify: EditMode 1,023 of 1,023, coverage lowest 96.43%, PlayMode 511 of 511, build and smoke pass.
4. 2027-01-01, the owner found heaps a hand vacuum would not take when aimed at them. A heap's target stood at `max(0.2, 0.6 x radius)`, built for the playground's low heaps, while the house's heaps, three times as dense, stand up to several meters: aimed high, the ray passed over the target, and an area tool measured from the heap's center on the floor. docs/specs/04-hair-world.md rule 3.6.2.1 now raises each heap's target to its drawn peak, and docs/specs/05-collection-and-equipment.md rule 3.3.4.2 counts the aimed zone within range for area tools. `HouseRoomHairTests` aims three quarters of the way up every heap; `CollectionTargetingTests` covers the area rule. Batch verify: EditMode 1,026 of 1,026, coverage lowest 96.43%, PlayMode 512 of 512, build and smoke pass.
