# Goldie Story

Status: Approved, 2027-01-01. Pivotal to the campaign. `GSTORY-1` built the story, spots 1 to 3, her gaze and her blinking; the owner then answered every open decision and set every spot (sections 2 to 4), which `GSTORY-2` builds.

Goldie, the golden retriever, appears around the house before her boss fight. Where she is seen depends only on the room the player stands in; how she reacts depends on the house's cleanliness. Both are deterministic: the same room and the same cleanliness always give the same spot and the same reaction.

## 1. Basis

1. The player can only stand in a room they have reached, so the open doors never enter the rule. The door combinations of the house (262,144 raw patterns over 18 doors, 18,540 reachable, 2,255 distinct sets of reachable rooms) need no table.
2. Goldie's door (`house-door-goldie`) and her barn room belong to `docs/specs/27-final-boss.md`. This spec covers her appearances before the 80% gate.
3. Goldie's placement and reactions live in `Golden.Core` as pure simulation. Her model, poses and barks only read its state (`docs/standards/game-architecture.md`).

## 2. Spots

Each spot belongs to one room. On entering that room, the player sees Goldie at its spot. The owner set every spot on 2027-01-01.

| Spot | Room | Goldie |
|---|---|---|
| 1 | `house-great-room` | At her starting point, past the entry on the left (`docs/specs/23-house-graybox.md` rule 3.14.8), standing watch; the entry shows her here too |
| 2 | `house-kitchen` | Inside the wine cellar, the flat top of her skull pushed against its glass front |
| 3 | `house-garage` | Upside down outside the garage door's first glazed panel, peering in and down |
| 4 | `house-garden` | Her head and paws over the hedges at one of four fixed places; crossing a gate line in the garden flashes her to the next place along |
| 5 | `house-pool` | Upside down outside a window on the building's inner side, peering in |
| 6 | `house-kid-girl` | Sprawled belly up on the girl's bed, legs in the air, tongue out, tail thumping |
| 7 | `house-kid-boy` | Bouncing on the boy's bed, ears flying |
| 8 | `house-gym` | Walking backwards on a running treadmill, a casual moonwalk, facing into the weight room |
| 9 | `house-game-room` | Outside the north windows, running back and forth behind the glass to stay level with the player |
| 10 | `house-master-bedroom`, `house-master-closet` | Waiting in the master closet, seen from the bedroom through its door |
| 11 | `house-hall-east` | Waiting by her own door (`house-door-goldie`) |
| 12 | `house-hall-west`, `house-hall-pool`, `house-hall-kids`, `house-hall-north` | Peeking around a corner of the hall, one corner per hall; once the player passes that corner she is gone from it |

## 3. Rooms Without a Spot

| Room | Goldie |
|---|---|
| `house-entry` | Spot 1: the entry opens into the Great Room, where she stands |
| `house-master-bath` | Her last spot, out of sight |
| `house-kids-bath` | Her last spot, out of sight |

## 4. Decisions

The owner answered each on 2027-01-01.

1. Every room has a spot but the bathrooms (sections 2 and 3). In a bathroom she stays at her last spot.
2. She takes a room's spot the moment the player enters the room; her previous spot empties in the same frame, in view or not.
3. Line of sight: no rule beyond her being at one spot at a time.
4. She appears at a room's spot on every visit, however clean the room is.
5. Three moods by the house's cleanliness: `PLAYFUL` below 30%, `CURIOUS` from 30% to 60%, `IMPATIENT` from 60% to the gate.
6. No entry reaction and no sounds: she is simply at her spot, in its pose.
7. At the gate's cleanliness (80%) she leaves every spot, the east hall's too, and waits in her barn.
8. The playground keeps its two spots: standing in the south room, hanging in the north room.
9. Her spot is not saved: a session begins at the spot of the room the player stands in, or at spot 1.
10. Mood shows in her face and energy only: lids, brows, tail and pace; a spot's pose never changes with mood.
11. She is look only: no prompt and no interaction.
12. She blocks the player only where they could walk into her: spot 1, the beds, the treadmill, the closet and the east hall. Windows, glass and hedges need no blocker.
13. She never sheds hair at her spots.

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

### GSTORY-2: Every other spot

1. Requires: `GSTORY-1`.
2. Build: spots 4 to 12 of section 2, the rooms of section 3, the moving spots (the garden's gates, the game room's run, the halls' corners), the outdoor rooms' volumes and the blockers of decision 12.

## Appendix: Implementation Progress

1. 2027-01-01, GSTORY-1: `GoldieStory`, `GoldieSpotAuthoring`, `GoldieStoryDriver`, `GoldieStoryView` and `GoldieFace`; spots 1 to 3 in the house and two in the playground. Goldie's lids became shape-keyed lids in Blender, replacing the rotating caps of `GART-1`. The garage has no window but its door's glazed top row, so spot 3 hangs at its west-most panel, the one farthest from the kitchen door.
2. 2027-01-01, GSTORY-1: on the owner's review, the cellar pose no longer rears up: she stands and presses the top of her skull on the glass, placed so its front stops at the pane (measured -4.36 against the glass at -4.375); and the garage spot moved to the door's first window.
