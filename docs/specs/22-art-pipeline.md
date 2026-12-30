# Art Pipeline

Status: Approved, 2026-12-30.

Builds the Blender to Unity pipeline and its first models. Every model is an independent unit: one folder under `art-source/` with a Python build script and its `.blend`, one FBX and one `Materials` folder under `game/Assets/Art/Models/<Model>/`. A model replaces a primitive placeholder through `Golden.Presentation` and art assets only, so no gameplay rule, configuration value or simulation type changes. `ART-1` brings in the first-person hands and the tweezers.

## 1. Dependencies

| Leg | Provides | Used as |
|---|---|---|
| `COL-4` | `HeldToolView` on `HeldTool` (local (0.28, -0.3, 0.5) under `CameraPivot`) | Instantiates the hands and tweezers models in `Awake`; keeps `ModelTip`, `IsPinching`, `ArmYawDegrees` |
| `COL-4` | The pinch timing of `docs/specs/05-collection-and-equipment.md` rule 3.6.4: arms yaw 3 degrees open, -2.1 degrees closed | Drives the hands model's `Pinch` blend shape |
| `COL-4` | `ToolVisualCatalog.TryGetKind(EquipmentId, out ToolModelKind)`, `ToolModelKind.TWEEZERS` | Chooses the tweezers model |
| `COL-4` | `PlaygroundBuilder.BuildHeldTool(GameObject player)` | Assigns the models to `HeldToolView` |
| `FND-4` | `PrimitiveFactory.Create`, `PrimitiveFactory.Empty` | The `Model` and `Fallback` children |

## 2. Scope

1. The `art-source/` package, its shared Blender module and its conventions.
2. Unity import settings for every model under `Assets/Art/Models/`.
3. The `Hands` and `Tweezers` models, and `HeldToolView` showing them.
4. Out of scope: models for `BROOM`, `HANDHELD_VACUUM` and `BACKPACK_VACUUM` (later `ART` legs after `COL-5`), hair piles, the garbage bin, the pantry, the dog, textures and animation clips.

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

1. Each hand is built from a skeleton: five fingers with three segments each (the thumb's first segment is its metacarpal), joint spheres, metacarpals and palm volumes, and a forearm tube 0.30 m long. A voxel remesh at 0.0011 m fuses the parts, nine smoothing passes round them, and a decimation brings them to 16,000 (right) and 12,000 (left) skin triangles.
2. Finger lengths and joint radii are adult proportions: index segments 0.041, 0.024 and 0.019 m; middle 0.045, 0.028 and 0.020 m; thumb 0.044, 0.032 and 0.026 m.
3. The right hand's pose is solved in `build.py`: the other four fingers hold a fixed pen grip, and the hand placement and thumb joints are fitted so both pads rest on the open blades without the hand entering the tweezers.
4. Nails are shells 0.0005 m thick, shrink-wrapped 0.0005 m above each distal segment.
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

## 5. Configuration

| Asset | Field | Type | Value |
|---|---|---|---|
| `Assets/Art/Models/Hands/Materials/Skin.mat` | URP Lit base color, metallic, smoothness | Color, float | `#E0AC69`, 0, 0.32 |
| `Assets/Art/Models/Hands/Materials/Nail.mat` | URP Lit base color, metallic, smoothness | Color, float | `#E9BFA6`, 0, 0.6 |
| `Assets/Art/Models/Hands/Materials/Sleeve.mat` | URP Lit base color, metallic, smoothness | Color, float | `#3F5B70`, 0, 0.08 |
| `Assets/Art/Models/Tweezers/Materials/Steel.mat` | URP Lit base color, metallic, smoothness | Color, float | `#B9BEC4`, 0.9, 0.72 |
| `Assets/Art/Models/Tweezers/Materials/Grip.mat` | URP Lit base color, metallic, smoothness | Color, float | `#2F3A45`, 0.1, 0.35 |

## 6. Unity Components

| Component | Assembly | File | Does |
|---|---|---|---|
| `HeldToolView` | `Golden.Presentation` | `Scripts/Presentation/Equipment/HeldToolView.cs` | Serialized `handsModel`, `tweezersModel` (`GameObject`) and `toolMaterial`. In `Awake` instantiates `handsModel` as child `Hands` and `tweezersModel` as `Model/Tweezers`, sets every instantiated object to its own layer and every renderer to cast no shadows, and finds `RightHand`, its `SkinnedMeshRenderer` and the `Pinch` shape, and `ArmLeft`, `ArmRight` and `ModelTip`. Each yaw it sets sets `Pinch` to `100 x InverseLerp(3, -2.1, yaw)`. The push of rule 3.6.4 moves `Model` and `RightHand` together. `PinchWeight` reads the weight, -1 without the shape. `Bind` logs `<name>.HeldToolView needs handsModel and tweezersModel` under `Equipment` when either is missing |
| `ArtModelImport` | `Golden.Editor` | `Scripts/Editor/ArtModelImport.cs` | `ModelsFolder`, `Configure(string path)` and `ConfigureAll()` of section 3.3 |
| `PlaygroundBuilder` | `Golden.Editor` | `Scripts/Editor/PlaygroundBuilder.cs` | `BuildHeldTool` passes `Hands.fbx` and `Tweezers.fbx` to `HeldToolView.Configure(ToolVisualCatalog?, GameObject?, GameObject?, Material?)`, and throws `FileNotFoundException` when a model is not exported |

## 7. Playground

The playground shows the hands and tweezers models in place of the primitive hands and tweezers. Nothing else changes.

## 8. Tests

| Tier | Class | Cases |
|---|---|---|
| Functional (PlayMode) | `CollectionEffectsTests` | `Hands` holds 2 renderers, both shown; `RightHand` and `LeftHand` exist and `RightHand` has a `SkinnedMeshRenderer`; `Model/Tweezers` holds `ArmLeft`, `ArmRight` and `ModelTip` at (0, 0.03, 0.18), which is `HeldToolView.ModelTip`; no held renderer casts shadows; `PinchWeight` starts at 0; after a tweezers use it reaches 100 and returns to 0 within 0.25 s, and `RightHand` moves with `Model` every frame, pushed forward and back to 0 |

## 9. Legs

### ART-1: First-person hands and tweezers

1. Requires: `COL-4`.
2. Build: `art-source/README.md`, `art-source/common/golden_blender.py` (section 3.2), `art-source/tweezers/build.py` and `Tweezers.blend` (section 4.2), `art-source/hands/build.py` and `Hands.blend` (section 4.1); `Assets/Art/Models/Hands/Hands.fbx` and `Assets/Art/Models/Tweezers/Tweezers.fbx` with their `Materials` (section 5); `ArtModelImport` (section 3.3); `HeldToolView` and `PlaygroundBuilder` (section 6); `Player.prefab` `HeldTool` with both models assigned; `Assets/Art/Placeholder/Skin.mat` removed; `docs/runbooks/blender-setup.md`.
3. Tests: section 8.
4. Done when: `node scripts/unity.mjs verify` passes and `npm run check` passes.
5. Playground check: press Play. Both hands show, and the right hand holds the tweezers between thumb and index. Click a pile: the thumb and index squeeze as the tweezers pinch shut, and the hand moves forward with the tweezers.

## Appendix: Implementation Progress

1. 2026-12-30, ART-1: `art-source/` with `common/golden_blender.py`, `tweezers/build.py` and `hands/build.py`; `Hands.fbx` (right hand 20,760 triangles, left hand 16,760, each with skin, nails and sleeve) and `Tweezers.fbx` (2,912 triangles); `ArtModelImport`; `HeldToolView` instantiating both models and driving `Pinch`; `Player.prefab` changed in place with its file IDs kept. A Blender point `(x, y, z)` imports in Unity at `(-x, z, -y)`, measured with a test FBX. A rig of `None` imports blend shapes on a `MeshRenderer`, so models import as `Generic` with no avatar. Gates: compile pass, 286 EditMode tests pass, coverage lowest 100%, 82 PlayMode tests pass, development build 30.6 s.
