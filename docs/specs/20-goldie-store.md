# Goldie Store

Status: In progress, 2027-01-01. Pivotal to the campaign. On 2027-01-01 the owner asked for the first spots to be built with the best information at hand: the kitchen and the garage, Goldie's head following the player, and her blinking. Section 4 records the provisional answers used, each marked for the owner's confirmation; section 5 holds the rules built so far.

Goldie, the golden retriever, appears around the house before her boss fight. Where she is seen depends only on the room the player stands in; how she reacts depends on the house's cleanliness. Both are deterministic: the same room and the same cleanliness always give the same spot and the same reaction.

## 1. Basis

1. The player can only stand in a room they have reached, so the open doors never enter the rule. The door combinations of the house (262,144 raw patterns over 18 doors, 18,540 reachable, 2,255 distinct sets of reachable rooms) need no table.
2. Goldie's door (`house-door-goldie`) and her barn room belong to `docs/specs/27-final-boss.md`. This spec covers her appearances before the 80% gate.
3. Goldie's placement and reactions live in `Golden.Core` as pure simulation. Her model, poses and barks only read its state (`docs/standards/game-architecture.md`).

## 2. Spots

Each spot belongs to one room. On entering that room, the player sees Goldie at its spot.

| Spot | Room | Goldie |
|---|---|---|
| 1 | `house-great-room` | At her current starting point, past the entry on the left (`docs/specs/23-house-graybox.md` rule 3.14.8) |
| 2 | `house-kitchen` | Inside the wine cellar, behind its glass front |
| 3 | `house-garage` | Her head peeking through the high glazed panels of the garage door, from outside |
| 4 | `house-garden` | Looking over the hedges as the player walks the garden |
| 5 | `house-pool` | Outside the pool room, peering in through a window on the inner side of the building |
| 6 | `house-kid-girl` | On the bed in the girl's bedroom |
| 7 | `house-kid-boy` | On the bed in the boy's bedroom |
| 8 | `house-gym` | Walking backwards on a treadmill, facing into the weight room |
| 9 | `house-game-room` | Outside the game room, peering in through one of its north windows |

## 3. Rooms Without a Spot

| Room | Spot |
|---|---|
| `house-entry` | None |
| `house-master-bedroom` | None |
| `house-master-bath` | None |
| `house-master-closet` | None |
| `house-hall-west` | None |
| `house-hall-pool` | None |
| `house-hall-east` | None |
| `house-hall-kids` | None |
| `house-hall-north` | None |
| `house-kids-bath` | None |

## 4. Decisions

Each answer is provisional until the owner confirms it; `GSTORY-1` builds on the recommended rules.

1. Rooms without a spot: she stays at her last spot and never snaps back to the Great Room. Provisional.
2. When she moves: she takes a room's spot the moment the player enters the room; her previous spot empties in the same frame. Provisional.
3. Line of sight: not enforced yet. The wine cellar's glass faces into the kitchen and the garage spot hangs outside the garage door, facing in. Open for the owner.
4. Repeat visits: she appears at a room's spot every time the player enters it. Provisional.
5. Cleanliness levels: three moods, `PLAYFUL` below 30% clean, `CURIOUS` from 30% to 60%, `IMPATIENT` from 60% up to the gate. Provisional.
6. Reactions: each spot's pose loops while the player stays; her mood shades it (rule 5.4). No barks yet. Provisional.
7. After the boss gate: once the house reaches the gate's cleanliness (80%) she leaves every spot and waits in her barn; a level with no hair (the hair switch off) never reaches it. Provisional.
8. Playground: the south room (`playground`) holds a standing spot and the north room (`north-room`) a hanging spot under its ceiling. Provisional.
9. Saving: her spot is never saved; a session begins at the start spot (spot 1) and the player's room moves her from there. Provisional.

## 5. Rules

### 5.1 The Story

1. `GoldieStory` in `Golden.Core` (`GameSession.Goldie`) holds the level's spots, set from the scene at bind, her current spot and her mood. `EnterRoom(room)` moves her to that room's spot if it has one, else keeps her; a move publishes `GoldieSpotChanged`. Past the gate's cleanliness `Current` is null and `GoldieSpotChanged` carries an empty spot.
2. `GoldieStoryDriver`, on the scene's root `GoldieStory`, hands the story the scene's `GoldieSpotAuthoring` spots and, every frame, the room whose `RoomAuthoring` volume holds the player (0.2 m of margin past its walls), or none. A spot's blocker, the house dog's collider at spot 1, stops the player only while she is there.
3. The playground's two room volumes carry `RoomAuthoring` as well as `HairRoomVolume`.

### 5.2 Spots Built

| Spot | Id | Position (x, y, z) | Yaw | Pose |
|---|---|---|---|---|
| 1 | `goldie-great-room` | (-3.6, 0, -7.6), the house dog's | 135 | `STAND` (start) |
| 2 | `goldie-wine-cellar` | (-13.4, 0, -3.49), inside the cellar, her skull meeting its south glass at -4.36 | 180 | `PRESS_GLASS` |
| 3 | `goldie-garage` | (-34.55, 3.38, -9.98), outside the garage door's first glazed panel, the east-most, nearest the kitchen door | 0 | `HANG_PEEK` |
| Playground | `pg-goldie-main` | (-11, 0, -6) | 45 | `STAND` (start) |
| Playground | `pg-goldie-north` | (-6, 3.95, 22.5), under the north room's ceiling | 180 | `HANG_PEEK` |

### 5.3 Poses

1. `STAND`: playful, she sits back and pants with her tail sweeping; curious, she stands with ears perked, tilting her head; impatient, she stands with knitted brows, huffing and stamping a paw every few seconds.
2. `PRESS_GLASS`: on all fours with her head bowed, the flat top of her skull pushed against the glass, leaning into it and rubbing it slowly side to side, her eyes rolled up at the player, tail going hard; impatient, she shoves harder and stamps. She never jumps up on the glass, and her skull stops at its face.
3. `HANG_PEEK`: turned upside down over the window, paws tucked, her ears dangling toward the floor, her head swaying as she peers in and down at the player.

### 5.4 Her Face

1. `GoldieStoryView` draws the rigged Goldie of `docs/specs/29-goldie-art.md` at her current spot, and nothing while she is seen nowhere; the house dog's static skin gives way to her.
2. Her head and eyes follow the player around the room, easing after them at 4 per second: the eyes to 28 degrees, the head the rest of the way up to 60.
3. Her lids are Blender shape keys (`art-source/goldenretriever/goldie.py`): an upper and a lower lid on each eye, open in the base shape, with `Blink`, `Happy` (a squinting smile), `Angry` (slanted toward the nose) and `Sleepy`. `GoldieFace` blinks her every 1.6 to 4.8 s, closing in 0.06 s and opening in 0.11 s, one blink in five a double; her mood sets her lids (playful happy, impatient angry). The boss fight's Goldie blinks and squints the same way.

## 6. Tests

| Tier | Class | Cases |
|---|---|---|
| Unit (EditMode) | `GoldieStoryTests` | A session begins at the start spot or the first; entering a room with a spot moves her and one without keeps her, with one event per move; the mood bands; past the gate she is nowhere, and with no hair in the level she never leaves; spots must be given and unique |
| Functional (PlayMode) | `GoldieStoryTests` | She starts at the playground's spot, rigged with shaped lids, and takes the north room's spot when the player enters, keeping it in the doorway; her head turns to the player on either side |

## 7. Legs

### GSTORY-1: The story, spots 1 to 3, her gaze and her blinking

1. Requires: `GART-1`.
2. Build: sections 5.1 to 5.4 for spots 1, 2 and 3 and the playground's two.
3. Tests: section 6.
4. Done when: `node scripts/unity.mjs verify` passes and both scenes are rebuilt.
5. Playground check: walk the south room and watch her head follow; walk into the north room and find her hanging from its ceiling. In the house, walk into the kitchen and find her squashed against the wine cellar's glass; walk into the garage and find her upside down in the garage door's first window.

### GSTORY-2: Spots 4 to 9

1. Requires: `GSTORY-1` and the owner's answers to section 4.
2. Build: the garden, pool, bedrooms, gym and game room spots, their poses, and any barks and entry reactions.

## Appendix: Implementation Progress

1. 2027-01-01, GSTORY-1: `GoldieStory`, `GoldieSpotAuthoring`, `GoldieStoryDriver`, `GoldieStoryView` and `GoldieFace`; spots 1 to 3 in the house and two in the playground. Goldie's lids became shape-keyed lids in Blender, replacing the rotating caps of `GART-1`. The garage has no window but its door's glazed top row, so spot 3 hangs at its west-most panel, the one farthest from the kitchen door.
2. 2027-01-01, GSTORY-1: on the owner's review, the cellar pose no longer rears up: she stands and presses the top of her skull on the glass, placed so its front stops at the pane (measured -4.36 against the glass at -4.375); and the garage spot moved to the door's first window.
