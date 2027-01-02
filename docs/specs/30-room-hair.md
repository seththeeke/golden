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
4. Out of scope until their rows are laid out: the garage, the garden, the pool, the game room, the weight room, the girl's room, the boy's room and the kids' bath, and the pool's wet and floating hair.

## 3. Rules

### 3.1 The Room Table

1. Each room's hair is a `HairLayoutPlan` in `HouseHair`, with its own id prefix, its level room, and drapes on named furniture.
2. A row moves from Pending to In review when its layout is built, and from In review to Approved when the owner approves it.

| Room | Brief | Status |
|---|---|---|
| Great Room | An ocean of hair in the east that holds the master bedroom and east hall doors and leads toward the pantry; about half full across the room, thinning toward the kitchen door; extra-large heaps at the west hall door (docs/specs/23-house-graybox.md rule 3.21) | Approved, 2027-01-01 |
| Kitchen | Both lanes beside the island held by hair and cleared to pass; fuller toward the appliances; a large share on and round the table; an easy way in from the Great Room; the wine cellar left clear for Goldie (rule 3.2) | In review |
| Garage | A good share blocking; the car mostly covered; the way to the garden door mostly held | Pending |
| Garden | Light hair, mostly in small patches in corners and on a few benches | Pending |
| Pool | Fairly covered; large heaps on one lounger more than the others, a lot on the slide, the diving board and the bar; light hair on the other chairs; some hair by the pool reads as wet, and hair floats on the water | Pending |
| Game room | Covered heavily, so the player weighs another way round; a long task to get through | Pending |
| Weight room | A lot of hair, gathered on the equipment; an easy way to the next door | Pending |
| Girl's room | A lot of hair, hard to move through | Pending |
| Boy's room | A lot of hair, hard to move through | Pending |
| Kids' bath | A little hair | Pending |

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

### 4.3 RHAIR-1, Golden.Editor

1. `HouseHair.KitchenPlan`, the plan of rule 3.2.1, and the room list `HouseHair` builds from: room, plan, furniture root, drape prefix and drapes.
2. `HouseLandings.Build(Scene scene)`, run after `HouseHair.Build`, and its table of rule 3.3.2.

## 5. Configuration

The plans live in `HouseHair` beside the Great Room's, as docs/specs/23-house-graybox.md rule 3.21.3 places them.

## 6. Unity Components

1. `RoomLanding` reads its transform and writes the player's position and aim through `PlayerMotor.Teleport` and `PlayerLook.SetAim`.

## 7. Playground

The playground has no landings; its `Rooms` buttons log that the scene has no landing.

## 8. Tests

| Tier | Test | Checks |
|---|---|---|
| Functional (PlayMode) | `HouseRoomHairTests` | Rule 3.2: the kitchen's zones, the held lanes, the cover, the clear cellar and way in; rule 3.3: one landing per command, each in its room and clear of every heap, and `Go to Kitchen` sets the player down facing west with the kitchen's hair drawn |
| Functional (PlayMode) | `HouseHairTests` | The Great Room's own zones, with other rooms' zones beside them |
| Functional (PlayMode) | `DevPanelTests` | The panel's sections end with `Rooms` |

## 9. Legs

### RHAIR-1: Kitchen and landings

1. Requires: `HOUSE-20`.
2. Build: rules 3.1 to 3.3; `RoomLanding`, `GoToRoomCommand`, `HouseLandings`, the kitchen plan and the room list in `HouseHair`.
3. Tests: `HouseRoomHairTests`; `HouseHairTests` counts the Great Room's zones only.
4. Done when: every gate passes and the kitchen row is In review.
5. Playground check: the developer panel shows the `Rooms` section.

### RHAIR-2 onward

Each later leg lays out one Pending row of rule 3.1 from its brief, in the table's order, with its own rule, tests and landing check, and moves its row to In review.

## Appendix: Implementation Progress

1. 2027-01-01, RHAIR-1: the kitchen and the landings, built for the owner's review. The kitchen holds 22 heaps and 6,820 hair in them, 53% of its floor under heaps, with the table's drape beside them. The landings of the east hall, the master bedroom and the west hall stand 0.8 m to 1.1 m past their doors, clear of the Great Room's gate heaps that reach through the wall. Batch verify: EditMode 1,019 of 1,019, coverage lowest 96.43%, PlayMode 507 of 507, build and smoke pass.
