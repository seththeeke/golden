# Art Pipeline

Status: Approved, 2026-12-30.

Builds the Blender to Unity pipeline and its first models. Every model is an independent unit: one folder under `art-source/` with a Python build script and its `.blend`, one FBX and one `Materials` folder under `game/Assets/Art/Models/<Model>/`. A model replaces a primitive placeholder through `Golden.Presentation` and art assets only, so no gameplay rule, configuration value or simulation type changes. `ART-1` brings in the first-person hands and the tweezers, `ART-2` the garbage bin, and `ART-3` five cartoon hair pile models chosen by a pile's remaining hair.

## 1. Dependencies

| Leg | Provides | Used as |
|---|---|---|
| `COL-4` | `HeldToolView` on `HeldTool` (local (0.28, -0.3, 0.5) under `CameraPivot`) | Instantiates the hands and tweezers models in `Awake`; keeps `ModelTip`, `IsPinching`, `ArmYawDegrees` |
| `COL-4` | The pinch timing of `docs/specs/05-collection-and-equipment.md` rule 3.6.4: arms yaw 3 degrees open, -2.1 degrees closed | Drives the hands model's `Pinch` blend shape |
| `COL-4` | `ToolVisualCatalog.TryGetKind(EquipmentId, out ToolModelKind)`, `ToolModelKind.TWEEZERS` | Chooses the tweezers model |
| `COL-4` | `PlaygroundBuilder.BuildHeldTool(GameObject player)` | Assigns the models to `HeldToolView` |
| `FND-4` | `PrimitiveFactory.Create`, `PrimitiveFactory.Empty` | The `Model` and `Fallback` children |
| `ECO-2` | `GarbageBin.prefab` with `Body`, `LidHinge/Lid`, `GarbageBinFeedback.lidHinge`, `InteractableHighlight.renderers` | `ART-2` swaps the meshes in place and adds `Liner` |
| `HAIR-3` | `HairPileVisual`, `HairVisualConfig`, `HairEase.Step`, `HairEase.HiddenBelow`, `HairZoneDefinition.InitialHair` and `RadiusMeters` | `ART-3` replaces the mound and clumps with the pile models |

## 2. Scope

1. The `art-source/` package, its shared Blender module and its conventions.
2. Unity import settings for every model under `Assets/Art/Models/`.
3. The `Hands` and `Tweezers` models, and `HeldToolView` showing them.
4. The `GarbageBin` model in `GarbageBin.prefab`.
5. The `HairTuft`, `HairClump`, `HairMound`, `HairHeap` and `HairDrift` models, and `HairPileVisual` showing them.
6. Out of scope: models for `BROOM`, `HANDHELD_VACUUM` and `BACKPACK_VACUUM` (later `ART` legs after `COL-5`), carpet hair, the pantry, the dog, textures and animation clips.

## 3. Rules

### 3.1 Package

1. `art-source/` holds `README.md`, `common/golden_blender.py`, and one folder per model, named after the model in lowercase (`hands/`, `tweezers/`).
2. A model folder holds `build.py` and the `<Model>.blend` it writes. `build.py` is the source of truth; the `.blend` is committed so the owner opens and inspects the model in Blender.
3. `blender -b --factory-startup --python art-source/<model>/build.py` writes `art-source/<model>/<Model>.blend` and `game/Assets/Art/Models/<Model>/<Model>.fbx`. `-- --preview <png>` also renders preview images.
4. A model's `build.py` imports only `common/golden_blender.py` and the Blender Python API. It never reads another model's files, except to add that model to a preview render after its own export.
5. A change to one model touches only that model's `art-source/<model>/`, `Assets/Art/Models/<Model>/` and the code that names its parts.

### 3.2 Blender Conventions

1. Blender `5.3.1`, metric units, scale 1.
2. Build scripts state geometry in Unity coordinates: meters, +X right, +Y up, +Z forward. `golden_blender.to_blender((x, y, z))` returns the Blender point `(-x, -z, y)`.
3. `golden_blender.export_fbx` exports meshes and empties with forward `-Z`, up `Y`, `bake_space_transform` on, unit scale applied and no animation. A Unity point given to `to_blender` imports at that same Unity point, with identity rotation and scale 1.
4. Every object that code moves is a separate object whose origin is its pivot. Empties mark points that code reads, such as `ModelTip`.
5. Object names are a contract with code and tests. Renaming one is a change to this spec.
6. Material names match the Unity materials they are remapped to (section 3.3).

### 3.3 Unity Import

1. `ArtModelImport.Configure(path)` sets on each model: global scale 1, file scale on, axis conversion bake off, no cameras, lights, visibility or animation, rig `Generic` with no avatar, blend shapes on with calculated blend shape normals, normals imported, Mikk tangents, no mesh compression, not readable, no colliders, standard material import.
2. Rig `Generic` is set because a rig of `None` imports a mesh with blend shapes as a `MeshRenderer`, which cannot set blend shape weights.
3. Each material of a model is remapped by name to `Assets/Art/Models/<Model>/Materials/<name>.mat`. A missing material is created from the imported one. The `.mat` asset is then the source of truth for color and surface values; the FBX colors are not used, because Blender writes linear values that Unity reads as sRGB.
4. Menu Golden > Art > Configure Model Imports runs `Configure` on every model under `Assets/Art/Models/`.

### 3.4 Budgets

| Model | Triangles | Materials |
|---|---|---|
| One first-person hand with its forearm and sleeve | 21,000 or fewer | 3 |
| One tool | 4,000 or fewer | 2 |
| The garbage bin, all parts | 24,000 or fewer | 1 per part |
| One hair pile | 24,000 or fewer | 3 |

1. First-person models cast no shadows.
2. No textures in `ART-1`; surfaces are URP Lit colors.

## 4. Models

### 4.1 Hands

Hierarchy of `Hands.fbx`, in `HeldTool` coordinates:

| Object | Holds |
|---|---|
| `Hands` | Root, at the `HeldTool` origin |
| `RightHand` | Skin, nails and a knit sleeve in one mesh with three materials; a precision grip on the tweezers, thumb pad on `ArmLeft`, index pad on `ArmRight`, 0.072 m in front of the arm pivots; the blend shape `Pinch` |
| `LeftHand` | Skin, nails and a knit sleeve in one mesh with three materials; a relaxed pose at the lower left, palm turned inward |

1. Each hand is built from a skeleton: five fingers with three segments each (the thumb's first segment is its metacarpal), joint spheres, metacarpals and palm volumes, and a forearm tube 0.30 m long. A voxel remesh at 0.0011 m fuses the parts, six smoothing passes at 0.5 round them, and a decimation brings them to 14,000 (right) and 11,000 (left) skin triangles.
2. Finger lengths are adult proportions: index segments 0.041, 0.024 and 0.019 m; middle 0.045, 0.028 and 0.020 m; thumb 0.044, 0.032 and 0.026 m. Joint radii are adult radii times `FLESH` 1.16, and the palm is 0.035 m thick, so the hands read as fleshy, not skeletal.
3. The right hand's pose is solved in `build.py`: the other four fingers hold a fixed pen grip, and the hand placement and thumb joints are fitted so both pads rest on the open blades without the hand entering the tweezers.
4. Nails are shells 0.0005 m thick, a 12 by 13 grid shrink-wrapped 0.0009 m above each distal segment, smoothed and wrapped again.
5. The sleeve starts 0.15 m up the forearm, with a ribbed cuff 0.05 m long.
6. `Pinch` at 100 moves the thumb pad +X and the index pad -X by the distance the blades' outer faces travel at the pads between 3 and -2.1 degrees (0.0064 m), fading to 0 at the knuckles.

### 4.2 Tweezers

Hierarchy of `Tweezers.fbx`, in `Model` coordinates:

| Object | Local position | Holds |
|---|---|---|
| `Tweezers` | (0, 0, 0) | Root |
| `ArmLeft` | (-0.006, 0.03, 0.02) | One blade, origin at its hinge pivot |
| `ArmRight` | (0.006, 0.03, 0.02) | One blade, origin at its hinge pivot |
| `ModelTip` | (0, 0.03, 0.18) | Empty where collected strands arrive |

1. Each blade runs 0.16 m along +Z from its pivot. Its inner face lies at local x = 0, so the tips meet at -2.1 degrees. It is 0.0019 m thick at the hinge and 0.0013 m at the tip, and 0.010 m tall, tapering to 0.0038 m with a slanted tip.
2. Behind the pivot, a 0.014 m tail bends each blade to the centerline, where the two blades meet as a welded handle.
3. Seven grip ridges on each blade's outer face, from 0.060 to 0.098 m along the blade, use `Grip`.

### 4.3 Garbage Bin

Hierarchy of `GarbageBin.fbx`, in `GarbageBin` prefab coordinates (base center on the floor):

| Object | Local position | Holds |
|---|---|---|
| `GarbageBin` | (0, 0, 0) | Root |
| `Body` | (0, 0, 0) | The can, `BinBody` |
| `Liner` | (0, 0, 0) | The bag, `BinLiner` |
| `LidHinge` | (0, 1.0, -0.3) | Empty on the lid's back edge |
| `LidHinge/Lid` | (0, 0.025, 0.3) | The lid, `BinBody` |

1. Every part uses one material, because `InteractableHighlight` tints one color per renderer.
2. `Body` is a cartoon can of revolution, 64 segments: radius 0.256 m at the foot flaring to 0.290 m at 0.962 m, two fat bands at 0.10 and 0.86 m, twelve bulging panels between 0.16 and 0.80 m, a rolled rim of radius 0.024 m around (0.298, 0.978), an inner wall and a floor at 0.035 m; and two loop handles (radius 0.062 m, tube 0.013 m) at 0.79 m on the left and right.
3. `Liner` is a bag 0.003 m thick: it covers the inside floor and wall, folds over the rim, and hangs down the outside to a wavy hem between 0.88 and 0.93 m.
4. `Lid` is a dome 0.088 m high at its center with a lip of radius 0.334 m over the rim and a loop handle (radius 0.060 m, tube 0.016 m) across its top.

### 4.4 Hair Piles

Five models, each in its own folder, built by `common/golden_hair.py` with its own parameters:

| Model | Shown for | Body height | Locks | Lock length, width | Strays |
|---|---|---|---|---|---|
| `HairTuft` | Up to 10 hair | No body | 7 | 0.55, 0.11 | 0 |
| `HairClump` | 11 to 50 | 0.30 | 55 | 0.50, 0.10 | 3 |
| `HairMound` | 51 to 100 | 0.45 | 115 | 0.48, 0.09 | 6 |
| `HairHeap` | 101 to 250 | 0.55, three lobes | 185 | 0.46, 0.08 | 10 |
| `HairDrift` | Above 250 | 0.62, three lobes | 250 | 0.44, 0.072 | 16 |

1. A pile model is normalized: footprint radius 1, on y = 0, centered on the origin. Hierarchy: the root named after the model, holding one mesh `Pile`.
2. A body is a soft dome 0.9 of the footprint in `HairShade`. A lock is a flat ribbon 7 rings long, narrow at its root, widest a third along and pointed at its tip, with a gentle curl; each ring is pulled back onto the body, so locks drape over it like combed fur. Without a body, locks lie on the floor.
3. Locks are `HairBase`, with `HairLight` more often toward the top and `HairShade` more often toward the bottom.
4. The look is cartoon: flat colors, no textures, chunky locks, no single strands.

## 5. Configuration

| Asset | Field | Type | Value |
|---|---|---|---|
| `Assets/Art/Models/Hands/Materials/Skin.mat` | URP Lit base color, metallic, smoothness | Color, float | `#E0AC69`, 0, 0.32 |
| `Assets/Art/Models/Hands/Materials/Nail.mat` | URP Lit base color, metallic, smoothness | Color, float | `#E9BFA6`, 0, 0.6 |
| `Assets/Art/Models/Hands/Materials/Sleeve.mat` | URP Lit base color, metallic, smoothness | Color, float | `#3F5B70`, 0, 0.08 |
| `Assets/Art/Models/Tweezers/Materials/Steel.mat` | URP Lit base color, metallic, smoothness | Color, float | `#B9BEC4`, 0.9, 0.72 |
| `Assets/Art/Models/Tweezers/Materials/Grip.mat` | URP Lit base color, metallic, smoothness | Color, float | `#2F3A45`, 0.1, 0.35 |
| `Assets/Art/Models/GarbageBin/Materials/BinBody.mat` | URP Lit base color, metallic, smoothness | Color, float | `#2E8B57`, 0, 0.35 |
| `Assets/Art/Models/GarbageBin/Materials/BinLiner.mat` | URP Lit base color, metallic, smoothness | Color, float | `#1E1F24`, 0, 0.65 |
| `Assets/Art/Models/<Pile>/Materials/HairBase.mat` | URP Lit base color, metallic, smoothness | Color, float | `#D9A441`, 0, 0.15 |
| `Assets/Art/Models/<Pile>/Materials/HairShade.mat` (not in `HairTuft`) | URP Lit base color, metallic, smoothness | Color, float | `#C08A36`, 0, 0.1 |
| `Assets/Art/Models/<Pile>/Materials/HairLight.mat` | URP Lit base color, metallic, smoothness | Color, float | `#F2C96A`, 0, 0.2 |
| `Assets/Art/Placeholder/HairVisuals.asset` | `pileModels` (`maxHair`, `model`) | `HairPileModel[]` | `HairTuft` 10, `HairClump` 50, `HairMound` 100, `HairHeap` 250, `HairDrift` 500 |

## 6. Unity Components

| Component | Assembly | File | Does |
|---|---|---|---|
| `HeldToolView` | `Golden.Presentation` | `Scripts/Presentation/Equipment/HeldToolView.cs` | Serialized `handsModel`, `tweezersModel` (`GameObject`) and `toolMaterial`. In `Awake` instantiates `handsModel` as child `Hands` and `tweezersModel` as `Model/Tweezers`, sets every instantiated object to its own layer and every renderer to cast no shadows, and finds `RightHand`, its `SkinnedMeshRenderer` and the `Pinch` shape, and `ArmLeft`, `ArmRight` and `ModelTip`. Each yaw it sets sets `Pinch` to `100 x InverseLerp(3, -2.1, yaw)`. The push of rule 3.6.4 moves `Model` and `RightHand` together. `PinchWeight` reads the weight, -1 without the shape. `Bind` logs `<name>.HeldToolView needs handsModel and tweezersModel` under `Equipment` when either is missing |
| `ArtModelImport` | `Golden.Editor` | `Scripts/Editor/ArtModelImport.cs` | `ModelsFolder`, `Configure(string path)` and `ConfigureAll()` of section 3.3 |
| `HairPileModel` | `Golden.Presentation` | `Scripts/Presentation/Hair/HairPileModel.cs` | Serializable `maxHair` (float) and `model` (`GameObject`), with getters |
| `HairVisualConfig` | `Golden.Presentation` | `Scripts/Presentation/Hair/HairVisualConfig.cs` | `pileModels`, `easeRate`, `carpetHeight`; `Configure(HairPileModel[], float, float)` |
| `HairPileVisual` | `Golden.Presentation` | `Scripts/Presentation/Hair/HairPileVisual.cs` | `docs/specs/04-hair-world.md` rules 3.8.1 to 3.8.3 and 3.8.5; `Configure(string zoneId, HairVisualConfig config)` |
| `PlaygroundBuilder` | `Golden.Editor` | `Scripts/Editor/PlaygroundBuilder.cs` | `GarbageBinPrefab` builds `Body`, `Liner` and `LidHinge/Lid` from the `GarbageBin` model; `HairVisuals` writes the `pileModels` of section 5; `BuildHeldTool` passes `Hands.fbx` and `Tweezers.fbx` to `HeldToolView.Configure(ToolVisualCatalog?, GameObject?, GameObject?, Material?)`, and throws `FileNotFoundException` when a model is not exported |

## 7. Playground

The playground shows the hands, tweezers, garbage bin and hair pile models in place of their primitives. Nothing else changes.

## 8. Tests

| Tier | Class | Cases |
|---|---|---|
| Functional (PlayMode) | `CollectionEffectsTests` | `Hands` holds 2 renderers, both shown; `RightHand` and `LeftHand` exist and `RightHand` has a `SkinnedMeshRenderer`; `Model/Tweezers` holds `ArmLeft`, `ArmRight` and `ModelTip` at (0, 0.03, 0.18), which is `HeldToolView.ModelTip`; no held renderer casts shadows; `PinchWeight` starts at 0; after a tweezers use it reaches 100 and returns to 0 within 0.25 s, and `RightHand` moves with `Model` every frame, pushed forward and back to 0 |

| Functional (PlayMode) | `HairVisualTests` | The pile cases of `docs/specs/04-hair-world.md` section 8 |
| Functional (PlayMode) | `GarbageBinTests`, `GarbageBinFeedbackTests` | Unchanged; they pass on the model |

## 9. Legs

### ART-1: First-person hands and tweezers

1. Requires: `COL-4`.
2. Build: `art-source/README.md`, `art-source/common/golden_blender.py` (section 3.2), `art-source/tweezers/build.py` and `Tweezers.blend` (section 4.2), `art-source/hands/build.py` and `Hands.blend` (section 4.1); `Assets/Art/Models/Hands/Hands.fbx` and `Assets/Art/Models/Tweezers/Tweezers.fbx` with their `Materials` (section 5); `ArtModelImport` (section 3.3); `HeldToolView` and `PlaygroundBuilder` (section 6); `Player.prefab` `HeldTool` with both models assigned; `Assets/Art/Placeholder/Skin.mat` removed; `docs/runbooks/blender-setup.md`.
3. Tests: section 8.
4. Done when: `node scripts/unity.mjs verify` passes and `npm run check` passes.
5. Playground check: press Play. Both hands show, and the right hand holds the tweezers between thumb and index. Click a pile: the thumb and index squeeze as the tweezers pinch shut, and the hand moves forward with the tweezers.

### ART-2: Garbage bin

1. Requires: `ART-1`, `ECO-2`.
2. Build: `art-source/garbagebin/build.py` and `GarbageBin.blend` (section 4.3); `Assets/Art/Models/GarbageBin/` with its `Materials` (section 5); `GarbageBin.prefab` changed in place: `Body` and `Lid` draw the model, scale 1, `Body` at (0, 0, 0), `Liner` added, `InteractableHighlight.renderers` lists all three; `PlaygroundBuilder.GarbageBinPrefab` (section 6); `Assets/Art/Placeholder/Bin.mat` removed; `docs/specs/07-economy-and-disposal.md` section 6.
3. Tests: section 8.
4. Done when: `node scripts/unity.mjs verify` passes and `npm run check` passes.
5. Playground check: walk to the bin. It is a green cartoon can with a black bag folded over its rim. Deposit hair: the lid swings open on its back edge and shows the bag inside.

### ART-3: Hair piles

1. Requires: `ART-1`, `HAIR-3`.
2. Build: `art-source/common/golden_hair.py` and the five model folders (section 4.4); `Assets/Art/Models/<Pile>/` with their `Materials` (section 5); `HairPileModel`, `HairVisualConfig`, `HairPileVisual` and `PlaygroundBuilder.HairVisuals` (section 6); `HairVisuals.asset`; `docs/specs/04-hair-world.md` rule 3.8 and sections 4.4, 5 and 8.
3. Tests: section 8.
4. Done when: `node scripts/unity.mjs verify` passes and `npm run check` passes.
5. Playground check: the five piles show as cartoon hair, the 300-hair pile as a tall drift. Pluck one down: it shrinks smoothly and changes to the next smaller model at 250, 100, 50 and 10 hair.

## Appendix: Implementation Progress

1. 2026-12-30, ART-1: `art-source/` with `common/golden_blender.py`, `tweezers/build.py` and `hands/build.py`; `Hands.fbx` (right hand 20,760 triangles, left hand 16,760, each with skin, nails and sleeve) and `Tweezers.fbx` (2,912 triangles); `ArtModelImport`; `HeldToolView` instantiating both models and driving `Pinch`; `Player.prefab` changed in place with its file IDs kept. A Blender point `(x, y, z)` imports in Unity at `(-x, z, -y)`, measured with a test FBX. A rig of `None` imports blend shapes on a `MeshRenderer`, so models import as `Generic` with no avatar. Gates: compile pass, 286 EditMode tests pass, coverage lowest 100%, 82 PlayMode tests pass, development build 30.6 s.
2. 2026-12-30, ART-1 revision: the owner found the hands skeletal. Joint radii take `FLESH` 1.16, the palm, thenar and forearm grow, smoothing drops to six passes at 0.5, and nails use a finer grid 0.0009 m above the skin. Right hand 20,620 triangles, left 17,620.
3. 2026-12-30, ART-2: `GarbageBin.fbx` (`Body` 9,600, `Liner` 8,960, `Lid` 3,584 triangles); `GarbageBin.prefab` changed in place with its file IDs kept; `Bin.mat` removed.
4. 2026-12-30, ART-3: `HairTuft` 588, `HairClump` 5,990, `HairMound` 11,282, `HairHeap` 17,498 and `HairDrift` 23,462 triangles. The owner set the ranges (10, 50, 100, 250, above 250) and that a pile follows its remaining hair. `HairVisuals.asset` changes and `Playground.unity` does not, because the pile visuals read their models from the config. The FBX exporter drops an unused material slot, so `HairTuft` has no `HairShade`. Gates: compile pass, 286 EditMode tests pass, coverage lowest 100%, 83 PlayMode tests pass, development build pass.
