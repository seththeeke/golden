# Hair at Scale

Status: Approved, 2027-01-01. Amended 2027-01-01 for `HFX-2`.

Draws the world's hair so that it looks like fur, gives way where it is taken, and scales to a hundred times the hair of the Great Room. The owner set the goals on 2027-01-01: fuller fur of thinner strands with ambient occlusion; piles that give way in the part a tool works on, tearing off in chunks with believable motion; and a renderer whose cost does not grow with the number of piles. It changes presentation only: hair amounts, zones, collection and saves are those of `docs/specs/04-hair-world.md`.

## 1. Dependencies

| Leg | Provides | Used as |
|---|---|---|
| `HAIR-3` | `HairPileVisual`, `HairVisualConfig`, `HairEase` | The pile's record the field draws |
| `FURN-3` | `HairDrapeVisual`, `DrapeCloth`, `DrapeFur` | Drapes with shell fur and local thinning |
| `ART-5` | The five clump pile models, `Golden/CartoonFur`, `HairWispCard` | Cards and body the field draws |
| `TART-7` | The tools' mouths and tips, `BlackHoleView` | Where hair is pulled |

## 2. Scope

1. `HairField`: one per scene, drawing every pile and drape sheet with procedural instancing, and the rooms whose hair draws.
2. The heap (`HairHeap.hlsl`, `HairHeap`): each pile's shape, with shell fur (`Golden/HairShell`) over it and over each drape's cloth.
3. Strands (`HairStrands.compute`, `Golden/HairStrand`, `HairStrandPool`): simulated hair on the piles near the player, plucked where a tool bites.
4. Bites, suction lean and fur chunks, for piles and drapes.
5. Out of scope: hair amounts, collection and the hair carpets.

## 3. Rules

### 3.1 The Field

1. A pile holds no renderer. `HairPileVisual` registers with its scene's `HairField` (created on first use) and the field draws it: a body disc lifted into the pile's heap, once per shell layer, in one `Graphics.RenderMeshIndirect` draw per detail level, its instances in one structured buffer (`HairField.hlsl`: matrices, shell layer, four bites, the heap). The draw count is independent of the number of piles.
2. Each camera draws what it sees, from `RenderPipelineManager.beginCameraRendering`: piles outside its frustum or past 80 m are skipped.
3. Detail by distance: within 10 m a pile draws 16 shells on a body of 28 rings by 84 segments; to 26 m, 8 shells on 14 by 42; beyond, 4 shells on 7 by 20.
4. Rooms: hair draws in the room the camera stands in and in every room reached from it through an open door or a doorway with no door (`HairRevealer`, on the scene's `Doors` root). Rooms are the builders' `HairRoomVolume` boxes, one beside each `RoomAuthoring` and one for each playground room; two volumes within 0.8 m of each other across a wall, side by side for at least 0.6 m and with no door between them, share a doorway; level rooms with no volume lie outdoors and open onto each other. In a doorway, between volumes, the last room still counts. Walls hide the hair of revealed rooms by depth, so no pile pops in as the player moves; a closed door hides the room beyond it until it opens.
5. `CartoonFur` carries `#pragma instancing_options procedural:HairFieldSetup` in every pass; a material drawn by mesh particles turns instancing off, because particles would read the field's buffer.

### 3.2 The Heap

1. A pile is a heap of shed fur over its model space (unit radius on the floor): a dome with a ragged edge (three ripples of its rim), twelve soft tufts merging on it and a finer lopsided ripple, normalized so its peak stands at the heap's height. `HairHeap.hlsl` and `HairHeap` compute the same heap from the zone's seed; a bite lowers it by 0.92 of how eaten it is there.
2. The heap's height eases with the hair shown from one pile model's height to the next (each model's envelope top, times 0.7, never below the model under it), times `0.6 + 0.4 x sqrt(displayed)`, so the pile settles as it empties and never jumps between shapes. A pile packed denser than 24 hair per square meter of its zone stands taller by its density over 24 to the power 0.75, its peak no higher than 5.6 m above its floor (`HairVisualConfig` `heapReferenceDensity`, `heapDensityExponent`, `maxHeapMeters`). The five models of `docs/specs/04-hair-world.md` rule 3.8.2 name the tiers.
3. `Golden/HairShell` draws the heap once per layer: a strand grows from each cell of a turned, warped 3D grid 240 cells to the model unit, rising off the surface and combed down it by gravity with a swirling noise; occlusion darkens from 0.32 at the roots to 1 at the tips and with the heap's depth; tufts are a little lighter or darker than their neighbors; strands smaller than a pixel fatten into a soft coat. Past the heap's edge the body sinks below the floor.
4. Drapes grow the same shell fur, 12, 6 or 3 layers by distance, on their settled cloth (`DrapeFur.BuildSheet`, saved beside the drape mesh), as tall as the hair they show; their tufts are sparse strays, 60 per square meter 0.13 m across, on `HairTuftCard`.

### 3.3 Strands

1. One GPU pool of 131,072 strands of 8 points each, in slabs of 256, goes to the shown piles and drapes of revealed rooms within 14 m of the camera, nearest first: 3,200 strands per square meter of a pile's footprint, 512 to 16,384 a pile; 16 strands per drape tuft, 512 to 16,384 a drape. A pile that leaves keeps its strands 3 s after it goes, so its last strands fly off. Where the GPU runs no compute shaders, piles show their shell fur alone.
2. A strand lies on its heap: rooted in its clump's patch (12 strands to a clump), along the surface in the clump's direction, lifting off, curling (some clumps tightly) and kinking, 0.3 m long on average. A spring holds it to that rest shape, stiff at the root and loose at the tip, so it sags, sways and follows the heap as it changes.
3. A strand is plucked free where a bite has eaten the heap under it past its grip (`pluckGrip` 0.25, each clump holding a little harder, so clumps let go together), or when its pile goes. Free, it falls under gravity and drag, slides on the floor, and flies and swirls into the nearest pull of strength above 0.2, which swallows it within 0.16 m; unswallowed it fades after 2.4 s (4 s while a tool pulls).
4. Length is kept by follow-the-leader constraints; a point moves at most 0.4 m a step; a strand whose points turn invalid is dropped. A refill grows every strand back in place.
5. `Golden/HairStrand` draws every strand in one `Graphics.RenderPrimitives` draw: each segment a ribbon facing the camera, 2.2 mm at the root tapering to 0.3 of that, never thinner than 0.75 of a pixel; Kajiya-Kay shading with a soft sheen along the strand (exponent 24, tinted by the hair, faded by the square of how much of its ribbon a strand truly fills), the shell fur's warm shade floor and root occlusion; a strand's color never passes 1.1, because a sharp white sheen on strands thinner than a pixel sparkled as the view turned and bloomed into white blobs.

### 3.4 Pulling

1. A tool reports where it pulls each frame (`HairField.AddPull(point, strength, reach)`): a collecting tool its mouth at full strength with its reach (hand vacuum 1.6 m, shop vacuum 2.4, Experiment G1 3, Furiminator 3.6, Particle Obliterator 4.5); a click its tip at half strength fading over 0.3 s; an active black hole its center with 3 m. Pulls count for one more frame, for readers whose update runs before the tools report.
2. Fur that responds (`_SuctionResponse` 1) leans toward the strongest pull, up to 0.22 m for a free tip within 0.6 of the reach, and shivers; held strands stream their tips toward every pull within its reach.
3. Hair taken from a pile this frame carves a bite on the side facing the nearest pull (or the camera): a dent 0.5 of the model across, 0.62 out from the center, deepening by 2.4 times the fraction taken; a bite eaten to the floor spills into one turned beside it; up to four; a refill clears them.
4. A pile's footprint keeps 0.45 of its zone's radius and gains the rest with the square root of the hair shown, so bites, not shrinking, show what was taken.
5. A suction tool's light shines in its vortex, half way to the hair and at least 0.5 m out, at 0.6 of its look's intensity with a slow flicker: a light at the mouth blew the tool and hands out to white.

### 3.5 Chunks

1. Hair taken from a pile without strands tears off as fur chunks, one shared particle system per field (at most 900): three crossed wisp cards, 0.04 to 0.14 m, tumbling, 1 for every 3 hair up to 14 a frame per pile, starting at the bite.
2. With a pull of strength above 0.2 nearby, a chunk flies into it, accelerating as it closes, shrinking inside 0.6 m and vanishing within 0.12 m; without one it pops up, tumbles, falls under gravity and bounces off the floor.

### 3.6 Drapes

1. When a drape's shown tufts drop, it takes those nearest the nearest pull (remembered for 2 s, because the count eases behind the hair taken): each victim swaps to the end of the drawn index range, leaves a bite in the shell fur, and tears off as a chunk when the drape holds no strands.
2. A drape's strands grow from its tufts: each from a tuft's root, spread up to 0.11 m over the cloth about it and lying close along the cloth (0.3 of a pile strand's lift), 0.6 of a pile strand's length, following the cloth's normal at the nearest sheet vertex. A strand is plucked free when its tuft is taken. The drape sends its tufts' roots and which still show to the pool whenever they change.
3. Where the GPU simulates strands, a drape's cards do not draw (`forceRenderingOff`): its strands and its cloth's shell fur are its hair.

## 4. Types

| Type | Assembly | Adds |
|---|---|---|
| `HairField` | `Golden.Presentation` | `For(GameObject)`, `AddPull`, `TryStrongest`, `Registered`, `DrawnPiles`, `DrawCalls`, `ChunkCount`, `PilesWithStrands`, `SimulatesStrands`, `StrandCounts`, `SetRevealedRooms`, `IsRevealed`, constants of rule 3.1 |
| `HairStrandPool` | `Golden.Presentation` | The pool of rule 3.3 |
| `HairHeap` | `Golden.Presentation` | `Raw`, `Normalization`, `Rand`, `Hash` |
| `HairRevealer` | `Golden.Presentation` | `CurrentRoom`, `Revealed`, `WallGapMeters`, `SharedWallMeters` |
| `HairRoomVolume` | `Golden.Presentation` | `RoomId`, `InteriorMin`, `InteriorMax` |
| `HairPileVisual` | `Golden.Presentation` | No renderers; `ShownPrefab`, `Visible`, `FootprintFloor`, `HeapFlattening`, `HeapHeight`, `TopMeters`, `Room`, `Generation`, `BiteDepth`, `DeepestBite` |
| `HairDrapeVisual` | `Golden.Presentation` | `SheetMesh`, `Room`, `DeepestBite`, internal `ConfigureSheet`, `StrandRoots`, `ShownVersion`, `Generation` |
| `HairVisualConfig` | `Golden.Presentation` | `ShellMaterial`, `ChunkMaterial`, `StrandCompute`, `StrandMaterial`, `StrandLength`, `PluckGrip` |
| `DrapeFur` | `Golden.Presentation` | `BuildSheet`; `Density` 60, `ClumpSize` 0.13 |

## 5. Configuration

`HairVisuals.asset` names `HairShell.mat` (`Golden/HairShell`: root `#7A4C1E`, tip `#F4C67C`, height 0.07, 240 strands to the unit, droop 0.045, curl 0.6), `HairChunk.mat` (the heap's fur, instancing off), `HairStrands.compute` and `HairStrand.mat` (`Golden/HairStrand`: root `#7E4D1D`, tip `#E2A653`, shade `#9A5A26`, sheen `#FFE7B8`, width 2.2 mm), a strand length of 0.3 m and a pluck grip of 0.25.

## 6. Tests

| Tier | Class | Cases |
|---|---|---|
| Functional (PlayMode) | `HairVisualTests` | A full pile shows its model, covers its zone, holds no renderer and draws through the field with `Golden/HairShell` and `Golden/HairStrand`; half its hair shrinks its footprint by rule 3.4.4 and swaps its model; the heap falls as hair goes, never rising and never dropping more than 0.08 in a step; hair taken toward a pull bites the pile and sheds strands or chunks; strands in a bite are plucked while the rest hold; the north room's hair shows once a door into it opens; 209 piles draw in no more than 4 draws over 9; a cleared pile is not drawn |
| Functional (PlayMode) | `DrapeTests` | Tufts leave from the side the tool pulls |
| Functional (PlayMode) | `HouseHairTests` | The west hall heap stands at least 4.5 m tall (`docs/specs/23-house-graybox.md` rule 3.21); the Great Room's drapes grow strands and draw no cards |

## 7. Legs

### HFX-1: Hair at scale

1. Requires: `TART-7`, `HAIR-3`, `FURN-3`.
2. Build: sections 3 to 5.
3. Tests: section 6.
4. Done when: `node scripts/unity.mjs verify` passes.
5. Playground check: fluffy piles; a vacuum bites into the side it faces while fur leans into it and chunks fly into the mouth; drapes clear where the tool works.

### HFX-2: Strand hair, heaps and room reveal

1. Requires: `HFX-1`.
2. Build: rules 3.1.3, 3.1.4, 3.2, 3.3, 3.4.5, 3.6.2 and 3.6.3; the pile models' cards are no longer drawn.
3. Tests: section 6.
4. Done when: `node scripts/unity.mjs verify` passes.
5. Playground check: from the south room the north room's piles are not drawn until a north door opens; near piles are heaps of strands with a hairy outline; the shop vacuum plucks strands out of the bite in clumps that swirl into its mouth, with no flash on the tool.

## Appendix: Implementation Progress

1. 2027-01-01, HFX-1: measured in the Editor, 909 piles with 534 in view draw in 15 indirect draws at 384 fps, against 428 fps for the 9 playground piles; 595 piles behind a wall draw nothing after the sight checks. The first shells stood straight out and read as sea urchins, so strands are combed by gravity with a swirl; the first envelope followed each ball and read as yarn balls, so the balls are inflated before fusing. Draws queued in `LateUpdate` never reach a manual `Camera.Render`, so the field draws from each camera's begin callback. A drape's tufts eased after the pull had ended, so it remembers the last pull; pulls added after a reader's `Update` count for one more frame.
2. 2027-01-01, HFX-2: the owner found the fur still ball shaped, the vacuum flashing and hair appearing from nothing. The flash was the suction light 8 cm from the tool and hands; the pile also jumped shape at each model swap. The pop-in was the line-of-sight culling, whose rays hit furniture and the piles' own surroundings. Piles are now continuous heaps with simulated strands near the player, and hair draws by room. Measured in the Editor with 909 piles: 888 fps seen from above (384 before), 365 fps at ground level with 85,000 strands simulated. The strand ribbons first came out meters wide in captures: rendering to a texture flips the projection's Y, so its scale must be taken as a magnitude.
3. 2027-01-01, HFX-2: on the owner's request the Great Room's drapes took strands too; their leafy cards had been the room's most visible fur. Eight strands from one root read as spiders, so each tuft's strands spread over its share of the cloth and lie along it.
4. 2027-01-01, HFX-2: the owner saw spots of white light as the view turned. A sweep of the Great Room counted 5,000 more near-white pixels at one heading with strands than without, and none with the sheen off: the sharp sheen on sub-pixel strands fed the bloom. On the owner's request the Great Room then took three times its hair (`docs/specs/23-house-graybox.md` rule 3.21): 72 hair per square meter, six more piles in the open floor, and heaps raised by density; in the Editor it draws at 97 fps with 118,000 strands, 115 without them.
