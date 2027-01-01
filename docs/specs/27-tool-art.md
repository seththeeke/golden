# Tool Art

Status: Approved, 2026-12-31.

Draws every collection utensil in view with a Blender model and gives each one crisp, characterful motion, over the rigs of `docs/specs/16-equipment-tiers.md` and the viewmodels of `docs/specs/05-collection-and-equipment.md`. The owner set the bar on 2026-12-31: the utensils are among the most significant pieces of the game, so each is realistic where it is a household tool, whimsical where it is an invention, and every action reads at a glance. Models replace looks only: every rig keeps its frame, its `Tip`, its timing contracts (`IsMoving`, `Fill`, `StreamParticleCount`) and its part names, so collection, particles and tests are unchanged.

## 1. Dependencies

| Leg | Provides | Used as |
|---|---|---|
| `TOOL-3` to `TOOL-5` | `ToolRig`, `ToolRigMaterials`, `ToolRigs`, `BroomRig`, `HandVacuumRig`, `ShopVacuumRig`, `SuctionCannonRig`, `BlackHoleLauncherRig`, `SuctionStream` | Each rig spawns its model |
| `COL-4`, `COL-7` | `HeldToolView`, the lint roller and `MjolnirModel` viewmodels | Lint roller and Mjolnir models |
| `ART-1` | `art-source/` conventions, `golden_blender`, `golden_shapes`, `ArtModelImport` | Every model |

## 2. Scope

1. `ToolModelSet` and the model hook in `ToolRig` and `HeldToolView`.
2. One Blender model per utensil: lint roller, broom and dustpan, hand vacuum, shop vacuum, Experiment G1, Furiminator, Particle Obliterator, the black hole gauntlet, and Mjolnir. The tweezers keep their `ART-1` model.
3. Each rig's motion polished as section 4 states.
4. Out of scope: sounds, the hands model, balance, and any change to what a tool collects.

## 3. Rules

### 3.1 The Model Hook

1. `ToolModelSet` (Presentation, a ScriptableObject) maps each `ToolModelKind` to a model prefab. `Assets/Art/Models/Tools/ToolModels.asset` holds every tool model; `PlaygroundBuilder` assigns it to `HeldToolView`, which passes it to the rigs through `ToolRigMaterials.Model(kind)`.
2. A rig whose kind has a model spawns it: the model's children move directly under the rig's `Root` with their local poses, on the view's layer, casting no shadows, every renderer added to the view's list. The rig then finds its moving parts by name. A rig whose kind has no model builds its primitives as before, so a view configured without models still works.
3. A missing named part is a configuration error naming the model and the part.
4. A glowing or tinted part (a coil, a light, the dust cup's fill) gets a runtime copy of its model material, owned and destroyed by the rig.
5. Models live in `art-source/tools/<name>/build.py`, writing `Assets/Art/Models/Tools/<Model>/<Model>.fbx`, in the frame of `HeldToolView`'s `Model` node: the primitive rig's positions are the contract, so each model's moving parts sit where the rig's nodes sat.
6. Every part is exported as a direct child of the model's root, named with its path (`Drum__Roll`, `Pivot__Gauge__Needle`), because Blender's FBX export turns every grandchild of the root 90 degrees when it bakes the axis change. `ToolRig.Nest` rebuilds the nesting when a model spawns.
7. Each Blender tool's root takes an in-hand pose (`ToolRig.HoldPose`): yawed 8 to 12 degrees in toward the crosshair, so its side shows and it points at the hair as a first-person viewmodel does. The broom and dustpan are raised 7 cm and drawn 1.45 times larger, the pan tilted 14 degrees toward the player, so both read in view.

### 3.3 Hands on the Tools

1. `Hands.fbx` holds, beside the tweezers' `RightHand` and the resting `LeftHand`, five grip hands built from the same fused-volume hand, each with its handle's center at its origin: `RightPistol` (a power grip round an upright handle, the index finger on the trigger), `RightWand` (a power grip round a forward handle, the thumb along it), their mirrored `LeftPistol` and `LeftWand`, and `RightOpen` (an open palm facing forward). `RightPistol` and `RightWand` carry the blend shape `Trigger`, which re-bends the index finger's three joints from (24, 30, 14) to (46, 62, 36) degrees.
2. Each rig places grip points on the parts that move (`ToolRig.GripRight`, `GripLeft`), and `HeldToolView` parents the tool's grip hands to them, so a hand sweeps with the broom, recoils with a cannon and swings with the hammer; the hands it replaces hide, and they return for the tweezers.

| Tool | Right hand | Left hand |
|---|---|---|
| Lint roller, broom | `RightWand` on the handle | the broom's `LeftWand` on the dustpan's handle |
| Hand vacuum, Experiment G1, Furiminator, Mjolnir | `RightPistol` on the grip | resting |
| Shop vacuum | `RightWand` on the grip | `LeftWand` on the tube |
| Particle Obliterator | `RightPistol` on the grip | `LeftPistol` on the fore grip |
| Pocket black holes | `RightOpen` in the gauntlet's palm, the bracer along the forearm | resting |

3. `ToolRig.TriggerPull` (0 to 1) drives the held right hand's `Trigger`: the hand vacuum's trigger squeeze, the shop vacuum's switch and the cannons' triggers pull in over about 0.07 s when collecting starts and let go over about 0.12 s.

### 3.2 Shared Motion

1. Clicks use a three-phase curve: a short anticipation (pull back 10 to 20 percent of the stroke), a fast stroke with an ease-out, and a return with a small overshoot that settles, all within the timings of spec 16.
2. Held tools spin up and down: fans, rings and fins accelerate over about 0.25 s when collecting starts and coast to a stop over about 0.6 s after.
3. Lights read state: a tool's indicator lights are dim at rest, bright and animated while collecting.

## 4. Models

| Model | Kind | Look | Motion |
|---|---|---|---|
| `LintRoller` | `LINT_ROLLER` | A sticky roller held up like a wand: a mint grip with finger ridges and a hang hole rising 32 degrees, a bent chrome frame carrying an upright white adhesive drum with end caps and a peel tab | A click strokes it side to side, 0.12 m across toward the crosshair and back, leaning into the stroke, the drum rolling about its upright axle; the sheet turns golden with buildup and peels clean on deposit |
| `Broom` | `BROOM` | A hand broom with a turned beech handle, a leather hang loop, a red block and a brass ferrule, splayed straw tufts; a stamped tin dustpan with rolled edges, a rubber lip and a hang hole | The sweep winds up, strikes and settles; each tuft lags and springs back; the pan tilts to catch; a fluffy golden mound grows in the pan |
| `HandVacuum` | `HAND_VACUUM` | A cordless hand vacuum: white shell, orange accents, a clear cyclone dust cup with an inner cone, a trigger, a battery pack with four charge bars, vent slots and a crevice nozzle | The trigger squeezes while held; the fan spins behind its grille; the charge bars chase; the cup's golden fill rises and swirls |
| `ShopVacuum` | `SHOP_VACUUM` | A yellow wand grip with a rubber pad, a steel tube, a wide floor nozzle with a brush strip, and a corrugated hose | The hose is a smooth corrugated tube drawn along its simulated chain, catching up at most 24 steps a frame; it shudders while sucking; the nozzle's brush flutters |
| `ExperimentG1` | `EXPERIMENT_G1` | A garage-built cannon: a riveted steel body, a taped olive battery, copper coils, a pressure gauge, a bubbling glass chamber with an orange core, and a dented brass bell muzzle | The coils pulse orange; the gauge needle swings into the red and jitters; a loose panel rattles; sparks burst from the coils |
| `Furiminator` | `FURIMINATOR` | A finished pearl and teal cannon: a smooth body, swept fins, a spinning fin ring at the muzzle, a glowing ring and three indicator lights | The fin ring spins up; the ring breathes light; the lights chase; the vortex funnel spins |
| `ParticleObliterator` | `PARTICLE_OBLITERATOR` | A heavy gunmetal cannon: a large muzzle, two banks of cooling vents, a dark core behind a window, barrel rings and a fore grip | The core turns; the vents glow hot and cool; light pulses run along the rings; hair shrinks to nothing at the muzzle |
| `BlackHoleGauntlet` | `POCKET_BLACK_HOLES` | A segmented bracer of dark plates, a palm emitter with two counter-rotating rings, four node lights and a ready orb | The rings counter-rotate and race on a throw; the orb fires and regrows; the nodes pulse |
| `Mjolnir` | `MJOLNIR` | A rune-carved steel head with bevelled faces and knotwork bands, a spiral-wrapped leather grip, a bronze pommel and a wrist strap | The swing of spec 05 rule 3.6.9 |

### 4.1 Suction Effects

1. `Golden/FxGlow` (`Assets/Art/Shaders/FxGlow.shader`) draws additive particles in four procedural shapes: a soft dot, a ring, a four-point sparkle and a streak. `Golden/VortexSwirl` draws additive spiral bands scrolling on a cone or a disk. `ToolModelAssets` writes their templates to `Assets/Art/Materials/Fx/` (`FxDot`, `FxRing`, `FxSparkle`, `FxStreak`, `FxVortex`), and `ToolModels.asset` carries them to the rigs and to `BlackHoleView`.
2. Every suction utensil wears `SuctionFx` while it collects: a glowing spiral vortex flaring from its mouth toward the hair it pulls, spinning up over 0.25 s; wind streaks rushing in along the vortex with a swirl; twinkling sparkles drawn from the piles; rings collapsing into the mouth; a colored light flickering at the mouth; and, when a hold starts, a big ring snapping in with a burst of sparkles. The vacuums' hair streams now spiral too (vortex 4 and 6) and carry more hair (110 and 200 a second).

| Tool | Colors | Reach | Extras |
|---|---|---|---|
| Hand vacuum | mint to pale blue | 1.6 m | |
| Shop vacuum | warm yellow to sky blue | 2.4 m | |
| Experiment G1 | orange to electric lime | 3 m | electric arcs crackling from the muzzle |
| Furiminator | cyan to violet, rainbow sparkles | 3.6 m | |
| Particle Obliterator | magenta to gold, rainbow sparkles | 4.5 m | arcs; the hair bursts into violet and gold motes at the muzzle while gold coin glints fly up and back toward the bin |

### 4.2 Black Hole Energy

`BlackHoleFx` gives every black hole its energy: in flight the body tumbles, trails violet to ember and sheds crackling sparks; on landing a shockwave rings out with a spray of sparks; while active a spinning accretion disk 1.25 times the hole precesses under it, twin jets fire from its poles, gold glints orbit, a violet light pulses, and loose rigidbodies within 3 m are pulled in; in its last 1.5 s it destabilizes, the disk racing, the rim flickering, the light strobing and the hole shaking; at the end of its collapse it detonates in a detached burst, a white flash, a violet and a gold shockwave, 120 gold coin glints falling under gravity and a light that fades over 0.5 s, pushing loose rigidbodies away.

## 5. Configuration

None. Colors and finishes are art values in each model's `Materials` folder.

## 6. Unity Components

| Component | Assembly | File | Does |
|---|---|---|---|
| `ToolModelSet` | `Golden.Presentation` | `Scripts/Presentation/Equipment/ToolModelSet.cs` | Rule 3.1.1; `TryGet(ToolModelKind, out GameObject)`, internal `Configure` |
| `ToolRig` | `Golden.Presentation` | `Scripts/Presentation/Equipment/ToolRig.cs` | Adds `SpawnModel`, `Require` and `Glow` (rules 3.1.2 to 3.1.4) |
| `ToolModelAssets` | `Golden.Editor` | `Scripts/Editor/ToolModelAssets.cs` | Configures each tool model's import and writes `ToolModels.asset` |

## 7. Playground

The playground's player prefab carries the models, so every tool is tried there in order of the pantry.

## 8. Tests

| Tier | Class | Cases |
|---|---|---|
| Functional (PlayMode) | `ToolModelTests` | Each rig with a model shows the model's parts under its `Root` and no primitive parts; its `Tip` is the model's `ModelTip`; each held tool's grip hand rides its grip point, the left hand's too where it holds, the tweezers' hand hides and returns; every tool's existing test passes with the models |

## 9. Legs

### TART-1: The model hook, the lint roller and Mjolnir

1. Requires: `TOOL-5`.
2. Build: rule 3.1; `LintRoller` and `Mjolnir`; `ToolModelSet`, `ToolModelAssets`; `ToolModelTests`.
3. Done when: `node scripts/unity.mjs verify` passes.

### TART-2: Broom and dustpan

1. Requires: `TART-1`. Build: `Broom`; rule 3.2.1 for the sweep. Done when: `node scripts/unity.mjs verify` passes.

### TART-3: Hand vacuum

1. Requires: `TART-2`. Build: `HandVacuum`. Done when: `node scripts/unity.mjs verify` passes.

### TART-4: Shop vacuum

1. Requires: `TART-3`. Build: `ShopVacuum` with the corrugated hose mesh. Done when: `node scripts/unity.mjs verify` passes.

### TART-5: The suction cannons

1. Requires: `TART-4`. Build: `ExperimentG1`, `Furiminator`, `ParticleObliterator`. Done when: `node scripts/unity.mjs verify` passes.

### TART-6: The black hole gauntlet

1. Requires: `TART-5`. Build: `BlackHoleGauntlet`. Done when: `node scripts/unity.mjs verify` passes.

### TART-7: Hands on the tools, suction effects and black hole energy

1. Requires: `TART-6`. Build: rule 3.3; sections 4.1 and 4.2. Tests: `ToolModelTests`. Done when: `node scripts/unity.mjs verify` passes.

## Appendix: Implementation Progress
1. 2026-12-31, TART-1 and TART-2: `ToolModelSet`, `ToolModelAssets` and the spawn hook; `LintRoller` 3,060 triangles (an hourglass mint grip with four finger ridges, a bent chrome wire, a drum with a peel tab and end caps), `Mjolnir` 4,896 (an octagonal rune-carved head stepping in to dark strike faces, two bronze knotwork bands, a spiral leather wrap, an octagonal pommel and a strap loop) and `Broom` 7,244 (a turned beech handle with a leather loop and brass ferrule, a red block, 13 tufts of 16 straws, a tin pan with tapered sides and rolled edges). The broom's sweep winds up 15 percent, strikes with a cubic ease-out and returns with a back ease that overshoots about 10 percent; each tuft is a damped spring driven by the sweep's yaw speed; the mound pops 25 percent on each catch. The first test file broke the statics rule (UAL0010), the Editor stalled on its Safe Mode prompt, and was reopened.
2. 2027-01-01, TART-3 to TART-6 and the owner's first look: `HandVacuum` 4,860 triangles, `ShopVacuum` 3,956 with `HoseTube` (12 sides, 6 samples a segment, alternating 19 and 16 mm ribs, parallel-transported frames), `ExperimentG1` 6,836, `Furiminator` 4,300, `ParticleObliterator` 6,404, `BlackHoleGauntlet` 4,164. The owner found every model pointing down: the FBX export turned each part nested under an intermediate node 90 degrees, so parts export flat and `ToolRig.Nest` rebuilds the hierarchy (rule 3.1.6). By the owner's direction the lint roller is held up like a wand and strokes side to side, the broom and dustpan are raised and enlarged, and every tool is posed in hand toward the crosshair (rule 3.1.7). The hose settled too slowly when tests run time fast, because it caught up only 6 steps a frame; it now catches up 24.
3. 2027-01-01, TART-7: by the owner's direction the hands grip each tool and pull its trigger, and the effects are far bigger. The first vortex overexposed to white where bands crossed, so its colors are scaled to about 0.45 of the effect colors; the first accretion disk was 3.2 times the hole, over 4 m across, and is now 1.25 times. A mirrored hand needs its own grip frame, because the mirror flips which way the back of the hand faces.
