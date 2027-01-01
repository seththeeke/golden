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
| One hair pile | 12,000 or fewer | 3 |

1. First-person models cast no shadows.
2. No textures in `ART-1`; surfaces are URP Lit colors.

## 4. Models

### 4.1 Hands

Hierarchy of `Hands.fbx`, in `HeldTool` coordinates:

| Object | Holds |
|---|---|
| `Hands` | Root, at the `HeldTool` origin |
| `RightHand` | Skin, nails and a knit sleeve in one mesh with three materials; a precision grip on the tweezers, thumb pad on `ArmLeft`, index pad on `ArmRight`, 0.072 m in front of the arm pivots; the blend shape `Pinch` |
| `LeftHand` | Skin, nails and a knit sleeve in one mesh with three materials; a relaxed pose at the lower left, the back of the hand up and tilted 35 degrees outward, the fingers angled 15 degrees inward |

1. Each hand is built from a skeleton: five fingers with three segments each (the thumb's first segment is its metacarpal), joint spheres, metacarpals and palm volumes, and a forearm tube 0.30 m long. A voxel remesh at 0.0011 m fuses the parts, nine smoothing passes at 0.5 round them, and a decimation brings them to 14,000 (right) and 11,000 (left) skin triangles.
2. Finger lengths are adult proportions: index segments 0.041, 0.024 and 0.019 m; middle 0.045, 0.028 and 0.020 m; thumb 0.044, 0.032 and 0.026 m. Joint radii are adult radii times `FLESH` 1.30, the palm is 0.041 m thick, and the metacarpals and knuckles sit inside the palm volumes, so the hands read as fleshy, not skeletal.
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

Five models, each in its own folder, built by `common/golden_hair.py` `build_clump_pile` with its own parameters. A pile is a stack of hair balls: thick and matted where it is stacked, airy and loose on top.

| Model | Shown for | Height | Balls | Ball radius | Cards per ball | Flyaways | Strays |
|---|---|---|---|---|---|---|---|
| `HairTuft` | Up to 10 hair | 0.32 | 3 | 0.36 | 10 | 3 | 2 |
| `HairClump` | 11 to 50 | 0.42 | 9 | 0.30 | 11 | 5 | 3 |
| `HairMound` | 51 to 100 | 0.55 | 20 | 0.26 | 12 | 8 | 4 |
| `HairHeap` | 101 to 250 | 0.66 | 36 | 0.24 | 12 | 11 | 6 |
| `HairDrift` | Above 250 | 0.74 | 56 | 0.22 | 12 | 14 | 8 |

1. A pile model is normalized: footprint radius 1, on y = 0, centered on the origin. Hierarchy: the root named after the model, holding one mesh `Pile` with materials `HairBody`, `HairFur` and `HairFurLight`.
2. Balls drop into place lowest first: each lands on the floor or on the balls below it, overlapping them by 0.28 of their summed radii, at a seeded spot within 0.88 of the footprint, and is kept only inside the pile's dome, `height x (1 - r²)^0.7`. Its radius is the ball radius times 0.7 to 1.25, smaller toward the rim. A ball's height fraction `h` runs from 0 at the floor to 1 at the top ball.
3. Lower balls are squashed by the weight above them to `0.62 + 0.38 x h` of their height and packed with more, smaller cards: `round(1.4 x cards x (1.35 - 0.6 x h))` cards of size `2 x radius x (0.8 + 0.4 x h)`, each through a point 0.15 to 0.5 of the radius from the ball's center and facing a seeded direction. A ball with `h` below 0.6 also holds a matted core, an icosphere 0.48 of its radius in `HairBody`, so a stack reads thick. A ball uses `HairFurLight` with chance `0.15 + 0.6 x h`, else `HairFur`.
4. Flyaways are loose clumps of three cards lifting 0.9 to 1.5 radii off the balls above `h` 0.6, sized 0.7 to 1.1 of their ball's radius, in `HairFurLight`. Strays are small balls on the floor just past the rim.
5. Vertex color R is occlusion, `(0.6 + 0.4 x y^0.8) x (0.8 + 0.2 x outer)`, where `y` is the vertex's height fraction in the pile and `outer` its distance from its ball's center over half the card size; G is thinness, `0.3 + 0.6 x y x (0.5 + 0.5 x outer)`; B is wind sway, `max(0, h - 0.35) / 0.65 x outer^1.5 x 0.55` on balls and 1 on flyaways. The cores take G 0.12 and B 0. Normals point 0.6 away from the pile's center and 0.4 away from the ball's. The FBX carries the colors as linear.
6. The look is cartoon: flat tinted colors, a tangled strand texture, no single strands.

### 4.5 Fur Shading

1. `Assets/Art/Shaders/CartoonFur.shader` (`Golden/CartoonFur`) is a URP forward shader with `ForwardLit`, `ShadowCaster`, `DepthOnly` and `DepthNormals` passes, culling off, cut by `_BaseMap` alpha below `_Cutoff`.
2. Wind moves every pass's vertices by vertex color B times `_WindStrength` meters: two crossing waves under a slow gust (`_WindSpeed`, `_WindScale`), carrying the fur along `_WindDirection`, fluttering across it and lifting it a little. `_WindStrength` defaults to 0, so a material without wind holds still.
3. `_EdgeFade` (default 0) fades a card seen edge-on, from no alpha at a facing of 0.08 to full at 0.4, taking the card's facing from screen-space derivatives of its position, in the `ForwardLit`, `DepthOnly` and `DepthNormals` passes, so a card's strands never squash into a solid sliver.
4. Each light adds a toon ramp over wrap lighting (`_Wrap`, `_RampSoftness`), from `_ShadeColor` in shadow to full color, and light passing through thin fur from behind: `pow(saturate(dot(view, -(light + normal x _TranslucencyDistortion))), _TranslucencyPower) x _Translucency x thinness`, tinted by `_TranslucencyColor`, kept at half strength in shadow. The main light, extra directional lights and every Forward+ clustered light count, so a spotlight through a window lights a pile from behind.
5. Ambient light uses spherical harmonics times the baked occlusion (`_BakedOcclusion`) and the renderer's screen-space ambient occlusion, which the `DepthNormals` pass feeds. A soft rim (`_RimStrength`, `_RimPower`) brightens edges by thinness.
6. Piles cast and receive shadows, cut by the tuft alpha.
7. `art-source/hairtuftcard/build.py` writes `Assets/Art/Textures/HairTuftCard.png`, 1024 by 1024: 90 fine, tapered, curving strands, 0.0020 to 0.0034 of the texture wide at the root (a tenth of the first tuft's strands) and about a pixel at the tip, rising from a small soft root at the bottom center, white to light gray, alpha cutting the tuft. `ArtModelImport.ConfigureTexture` imports textures under `Assets/Art/Textures` as sRGB, alpha as transparency, clamped, at most 1024, with mipmaps that keep the coverage of `TuftAlphaCutoff` 0.4.
8. `art-source/hairwispcard/build.py` writes `Assets/Art/Textures/HairWispCard.png`, 1024 by 1024: a ball of tangled hair seen from any side, 300 fine strands 0.0009 to 0.0022 of the texture wide that curl around the center, pulled gently inward so they crowd the middle and thin out toward a lumpy edge, with every ninth strand reaching past it. The middle is thinned to 0.65 and there is no solid fill, so crossing cards never show an edge. It imports as rule 7 states.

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
| `Assets/Art/Models/<Pile>/Materials/HairBody.mat` | `Golden/CartoonFur`: base map, base color, translucency, rim, edge fade | Texture, Color, float | none, `#A0692C`, 0.2, 0.15, 0 |
| `Assets/Art/Models/<Pile>/Materials/HairFur.mat` | `Golden/CartoonFur`: base map, base color, translucency, edge fade | Texture, Color, float | `HairWispCard`, `#D9A441`, 1.1, 1 |
| `Assets/Art/Models/<Pile>/Materials/HairFurLight.mat` | `Golden/CartoonFur`: base map, base color, translucency, edge fade | Texture, Color, float | `HairWispCard`, `#F2C96A`, 1.3, 1 |
| Every pile material | Shade color, translucency color, focus, cutoff; wind strength, speed, scale, direction; GPU instancing on | Color, float, Vector | `#B86A33`, `#FFD98F`, 6, 0.4; 0.06, 1.6, 1.5, (1, 0, 0.35); the other properties keep the shader defaults |
| `Assets/Art/Placeholder/Drapes/DrapeFur.mat` | `Golden/CartoonFur`: the pile `HairFur.mat`'s values with base map, edge fade and wind strength | Texture, float | `HairWispCard`, 1, 0.04 |
| `Assets/Art/Placeholder/HairVisuals.asset` | `pileModels` (`maxHair`, `model`) | `HairPileModel[]` | `HairTuft` 10, `HairClump` 50, `HairMound` 100, `HairHeap` 250, `HairDrift` 500 |

## 6. Unity Components

| Component | Assembly | File | Does |
|---|---|---|---|
| `HeldToolView` | `Golden.Presentation` | `Scripts/Presentation/Equipment/HeldToolView.cs` | Serialized `handsModel`, `tweezersModel` (`GameObject`) and `toolMaterial`. In `Awake` instantiates `handsModel` as child `Hands` and `tweezersModel` as `Model/Tweezers`, sets every instantiated object to its own layer and every renderer to cast no shadows, and finds `RightHand`, its `SkinnedMeshRenderer` and the `Pinch` shape, and `ArmLeft`, `ArmRight` and `ModelTip`. Each yaw it sets sets `Pinch` to `100 x InverseLerp(3, -2.1, yaw)`. The push of rule 3.6.4 moves `Model` and `RightHand` together. `PinchWeight` reads the weight, -1 without the shape. `Bind` logs `<name>.HeldToolView needs handsModel and tweezersModel` under `Equipment` when either is missing |
| `ArtModelImport` | `Golden.Editor` | `Scripts/Editor/ArtModelImport.cs` | `ModelsFolder`, `TexturesFolder`, `TuftAlphaCutoff`, `Configure(string path)`, `ConfigureTexture(string path)` and `ConfigureAll()` of sections 3.3 and 4.5. `Configure` reads a model's material names from its renderers, remaps each, and removes remaps for names the model no longer has |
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

| Functional (PlayMode) | `HairVisualTests` | The pile cases of `docs/specs/04-hair-world.md` section 8; every material of `pg-pile-04` uses `Golden/CartoonFur` |
| Functional (PlayMode) | `DrapeTests`, `DrapeClothTests` | The drape cases of `docs/specs/14-furniture.md` section 8, on the clumped drape |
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

### ART-4: Fluffy hair and fur shading

1. Requires: `ART-3`.
2. Build: `art-source/hairtuftcard/build.py` and `HairTuftCard.png`, `CartoonFur.shader` (section 4.5); `common/golden_hair.py` and the five pile folders (section 4.4); `golden_blender.export_fbx` with `colors`; `ArtModelImport.ConfigureTexture` and the remap cleanup; the pile materials of section 5, replacing `HairBase`, `HairShade` and `HairLight`.
3. Tests: section 8.
4. Done when: `node scripts/unity.mjs verify` passes and `npm run check` passes.
5. Playground check: the piles read as fluffy fur with soft, broken edges and darker hollows. Stand so a pile is between you and the light: its top and thin tufts glow gold.

### ART-5: Clumped hair balls with wind

1. Requires: `ART-4`, `FURN-3`.
2. Build: `art-source/hairwispcard/build.py` and `HairWispCard.png` (section 4.5.8); `common/golden_hair.py` `ClumpSpec` and `build_clump_pile`, and the five pile folders (section 4.4); the wind and edge fade of `CartoonFur.shader` (sections 4.5.2 and 4.5.3); the pile materials and `DrapeFur.mat` of section 5; `DrapeFur` clumps and `PlaygroundBuilder` drape material of `docs/specs/14-furniture.md` rules 3.3.2 and 3.3.3.
3. Tests: section 8.
4. Done when: `node scripts/unity.mjs verify` passes and `npm run check` passes.
5. Playground check: the floor piles are stacks of tangled hair balls, matted and dense low down and round and loose on top, where small wisps lift off and sway in a breeze. The couch, coffee table and dresser wear the same hair balls over their cloth drape. Pluck them: they thin ball by ball.

## Appendix: Implementation Progress

1. 2026-12-30, ART-1: `art-source/` with `common/golden_blender.py`, `tweezers/build.py` and `hands/build.py`; `Hands.fbx` (right hand 20,760 triangles, left hand 16,760, each with skin, nails and sleeve) and `Tweezers.fbx` (2,912 triangles); `ArtModelImport`; `HeldToolView` instantiating both models and driving `Pinch`; `Player.prefab` changed in place with its file IDs kept. A Blender point `(x, y, z)` imports in Unity at `(-x, z, -y)`, measured with a test FBX. A rig of `None` imports blend shapes on a `MeshRenderer`, so models import as `Generic` with no avatar. Gates: compile pass, 286 EditMode tests pass, coverage lowest 100%, 82 PlayMode tests pass, development build 30.6 s.
2. 2026-12-30, ART-1 revision: the owner found the hands skeletal. Joint radii take `FLESH` 1.16, the palm, thenar and forearm grow, smoothing drops to six passes at 0.5, and nails use a finer grid 0.0009 m above the skin. Right hand 20,620 triangles, left 17,620.
3. 2026-12-30, ART-2: `GarbageBin.fbx` (`Body` 9,600, `Liner` 8,960, `Lid` 3,584 triangles); `GarbageBin.prefab` changed in place with its file IDs kept; `Bin.mat` removed.
4. 2026-12-30, ART-3: `HairTuft` 588, `HairClump` 5,990, `HairMound` 11,282, `HairHeap` 17,498 and `HairDrift` 23,462 triangles. The owner set the ranges (10, 50, 100, 250, above 250) and that a pile follows its remaining hair. `HairVisuals.asset` changes and `Playground.unity` does not, because the pile visuals read their models from the config. The FBX exporter drops an unused material slot, so `HairTuft` has no `HairShade`. Gates: compile pass, 286 EditMode tests pass, coverage lowest 100%, 83 PlayMode tests pass, development build pass.
5. 2026-12-30, ART-4: the owner found the piles too solid and asked for occlusion and light through the fur. `HairTuft` 1,308, `HairClump` 3,492, `HairMound` 5,968, `HairHeap` 8,684 and `HairDrift` 11,436 triangles, with occlusion baked from 0.10 to 1.00. The PC renderer already runs screen-space ambient occlusion (intensity 0.4, radius 0.3, depth normals); the piles join it through their `DepthNormals` pass. A test spotlight behind `pg-pile-05` lights its top and tufts from behind. `ModelImporter.sourceMaterials` does not exist in Unity `6000.7.1f1`, so `Configure` reads material names from the model's renderers.
6. 2026-12-30, ART-4 revision: the owner found the pile under the tufts read as sand or leaves. The body sinks by 0.3 of the tuft length and darkens to `#9A6526`; tufts double and split into an inner and an outer layer over the sides as well as the top, at 8 triangles each. `HairTuft` 1,332, `HairClump` 3,808, `HairMound` 6,352, `HairHeap` 9,056 and `HairDrift` 11,944 triangles. A zone draws only its five pile models; no primitive remains under a pile.
7. 2026-12-30, ART-4 revision: the owner asked for strands a tenth as thick for an airy flow. `HairTuftCard` doubles to 1024 pixels with 90 strands a tenth as wide; the body sinks to 0.5 of the tuft length and darkens to `#6E4518`, so it reads only as depth through the thinner fur.
8. 2026-12-31, ART-1 revision: the owner found the hands still a little skeletal and the left hand upside down. `relaxed_left` mirrored the hand twice, once in its rotation and once in `Pose`, which turned the palm up; the rotation is now proper and `Pose` alone mirrors. `FLESH` rises to 1.30, the palm thickens to 0.041 m, the metacarpal cones shrink to 0.011 m so they no longer ridge the back of the hand, and smoothing rises to nine passes. Right hand 20,620 triangles, left 17,620.
9. 2026-12-31, ART-5: the owner asked for fur like balls of clumped hair, lighter than the tufts, floating away in the wind on top and thick where it stacks. `HairTuft` 400, `HairClump` 1,760, `HairMound` 4,008, `HairHeap` 7,312 and `HairDrift` 11,808 triangles. A solid matted middle in the wisp texture drew hard flat planes where cards crossed, and cards seen edge-on squashed into solid slivers; the texture lost its solid fill and the shader gained the edge fade. The drapes first kept their crossed strips with the strand fan; with the wisp texture those read as leaves, and 1,100 two-card clumps per square meter read as a carpet of petals, so a drape clump is four cards at 160 per square meter. The drapes take their own `DrapeFur.mat`. Wind measured in Play Mode: 14% of the pixels over a large pile's top change in 0.7 s.
