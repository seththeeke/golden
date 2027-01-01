# Hair at Scale

Status: Approved, 2027-01-01.

Draws the world's hair so that it looks like fur, gives way where it is taken, and scales to a hundred times the hair of the Great Room. The owner set the goals on 2027-01-01: fuller fur of thinner strands with ambient occlusion; piles that give way in the part a tool works on, tearing off in chunks with believable motion; and a renderer whose cost does not grow with the number of piles. It changes presentation only: hair amounts, zones, collection and saves are those of `docs/specs/04-hair-world.md`.

## 1. Dependencies

| Leg | Provides | Used as |
|---|---|---|
| `HAIR-3` | `HairPileVisual`, `HairVisualConfig`, `HairEase` | The pile's record the field draws |
| `FURN-3` | `HairDrapeVisual`, `DrapeCloth`, `DrapeFur` | Drapes with shell fur and local thinning |
| `ART-5` | The five clump pile models, `Golden/CartoonFur`, `HairWispCard` | Cards and body the field draws |
| `TART-7` | The tools' mouths and tips, `BlackHoleView` | Where hair is pulled |

## 2. Scope

1. `HairField`: one per scene, drawing every pile and drape sheet with procedural instancing.
2. Shell fur (`Golden/HairShell`) over each pile's envelope and each drape's cloth, finer wisp cards, and the fur's occlusion.
3. Bites, suction lean and fur chunks, for piles and drapes.
4. Out of scope: hair simulation, amounts and the hair carpets.

## 3. Rules

### 3.1 The Field

1. A pile holds no renderer. `HairPileVisual` registers with its scene's `HairField` (created on first use) and the field draws it: every part of every pile model, and every shell layer, is one `Graphics.RenderMeshIndirect` draw per model and detail level, its instances in one structured buffer (`HairField.hlsl`: matrices, shell layer, four bites). The draw count is independent of the number of piles.
2. Each camera draws what it sees, from `RenderPipelineManager.beginCameraRendering`: piles outside its frustum or past 80 m are skipped.
3. Detail by distance: within 10 m a pile draws its cards and body casting shadows and 16 shells; to 26 m its cards without shadows and 8 shells; beyond, 4 shells on its envelope alone.
4. Piles hidden behind level geometry are skipped: 96 line-of-sight checks a frame, round robin, each holding for 0.3 s; a pile within 6 m is always drawn.
5. `CartoonFur` carries `#pragma instancing_options procedural:HairFieldSetup` in every pass; a material drawn by mesh particles turns instancing off, because particles would read the field's buffer.

### 3.2 Fur

1. Each pile model carries `Shell`, its envelope: its balls inflated to 1.12 of their radius, fused by a voxel remesh, smoothed and decimated to 1,800 triangles, vertex color R its occlusion (dark low and in creases).
2. `Golden/HairShell` draws the envelope once per layer: a strand grows from each cell of a turned, warped 3D grid 240 cells to the model unit, each with its own length, a curl and a taper, rising off the surface and combed down it by gravity with a swirling noise; occlusion darkens from 0.32 at the roots to 1 at the tips; the tips let light through; strands smaller than a pixel fatten into a soft coat so distant piles do not sparkle.
3. `HairWispCard` is 700 strands 0.5 to 1.3 pixels wide with a shade each; its mipmaps do not preserve coverage, so the cards thin with distance and the shells carry the body.
4. Drapes grow the same shell fur, 12, 6 or 3 layers by distance, on their settled cloth (`DrapeFur.BuildSheet`, saved beside the drape mesh), as tall as the hair they show; their tufts are sparse strays, 60 per square meter 0.13 m across, on `HairTuftCard`.

### 3.3 Pulling

1. A tool reports where it pulls each frame (`HairField.AddPull(point, strength, reach)`): a collecting tool its mouth at full strength with its reach (hand vacuum 1.6 m, shop vacuum 2.4, Experiment G1 3, Furiminator 3.6, Particle Obliterator 4.5); a click its tip at half strength fading over 0.3 s; an active black hole its center with 3 m.
2. Fur that responds (`_SuctionResponse` 1 on pile, drape and shell materials) leans toward the strongest pull, up to 0.22 m for a free tip within 0.6 of the reach, and shivers.
3. Hair taken from a pile this frame carves a bite on the side facing the nearest pull (or the camera): a dent 0.5 of the model across, 0.62 out from the center, deepening by 2.4 times the fraction taken; a bite eaten to the floor spills into one turned beside it; up to four; a refill clears them. Fur inside a bite sinks toward the floor and out to the rim.
4. A pile's footprint keeps 0.45 of its zone's radius and gains the rest with the square root of the hair shown, so bites, not shrinking, show what was taken.

### 3.4 Chunks

1. Hair taken tears off as fur chunks, one shared particle system per field (at most 900): three crossed wisp cards, 0.04 to 0.14 m, tumbling, 1 for every 3 hair up to 14 a frame per pile, starting at the bite.
2. With a pull of strength above 0.2 nearby, a chunk flies into it, accelerating as it closes, shrinking inside 0.6 m and vanishing within 0.12 m; without one it pops up, tumbles, falls under gravity and bounces off the floor.

### 3.5 Drapes

1. When a drape's shown tufts drop, it takes those nearest the nearest pull (remembered for 2 s, because the count eases behind the hair taken): each victim swaps to the end of the drawn index range, leaves a bite in the shell fur, and tears off as a chunk.

## 4. Types

| Type | Assembly | Adds |
|---|---|---|
| `HairField` | `Golden.Presentation` | `For(GameObject)`, `AddPull`, `TryStrongest`, `Registered`, `DrawnPiles`, `DrawCalls`, `ChunkCount`, `InstancesOf`, `MaterialsOf`, constants of rule 3.1 |
| `HairPileVisual` | `Golden.Presentation` | No renderers; `ShownPrefab`, `Visible`, `FootprintFloor`, `BiteDepth`, `DeepestBite` |
| `HairDrapeVisual` | `Golden.Presentation` | `SheetMesh`, `DeepestBite`, internal `ConfigureSheet` |
| `HairVisualConfig` | `Golden.Presentation` | `ShellMaterial`, `ChunkMaterial`, internal `ConfigureField` |
| `DrapeFur` | `Golden.Presentation` | `BuildSheet`; `Density` 60, `ClumpSize` 0.13 |

## 5. Configuration

`HairVisuals.asset` names `HairShell.mat` (`Golden/HairShell`: root `#7A4C1E`, tip `#F4C67C`, height 0.07, 240 strands to the unit, droop 0.045, curl 0.6) and `HairChunk.mat` (the heap's fur, instancing off).

## 6. Tests

| Tier | Class | Cases |
|---|---|---|
| Functional (PlayMode) | `HairVisualTests` | A full pile shows its model, covers its zone, holds no renderer and draws through the field with `Golden/CartoonFur`; half its hair shrinks its footprint by rule 3.3.4 and swaps its model; hair taken toward a pull bites the pile and tears chunks off; 209 piles draw in no more than 4 draws over 9; a cleared pile is not drawn |
| Functional (PlayMode) | `DrapeTests` | Tufts leave from the side the tool pulls |

## 7. Legs

### HFX-1: Hair at scale

1. Requires: `TART-7`, `HAIR-3`, `FURN-3`.
2. Build: sections 3 to 5.
3. Tests: section 6.
4. Done when: `node scripts/unity.mjs verify` passes.
5. Playground check: fluffy piles; a vacuum bites into the side it faces while fur leans into it and chunks fly into the mouth; drapes clear where the tool works.

## Appendix: Implementation Progress

1. 2027-01-01, HFX-1: measured in the Editor, 909 piles with 534 in view draw in 15 indirect draws at 384 fps, against 428 fps for the 9 playground piles; 595 piles behind a wall draw nothing after the sight checks. The first shells stood straight out and read as sea urchins, so strands are combed by gravity with a swirl; the first envelope followed each ball and read as yarn balls, so the balls are inflated before fusing. Draws queued in `LateUpdate` never reach a manual `Camera.Render`, so the field draws from each camera's begin callback. A drape's tufts eased after the pull had ended, so it remembers the last pull; pulls added after a reader's `Update` count for one more frame.
