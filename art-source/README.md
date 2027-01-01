# art-source

Status: Package, 2026-12-30.

Blender sources for every Golden model. Each model is built by a Python script that writes its `.blend` and its FBX into the Unity project. `docs/specs/25-art-pipeline.md` is the standard for this package.

## 1. Layout

```
art-source/
  README.md
  common/golden_blender.py    Unity coordinates, materials, FBX export, preview renders
  common/golden_hair.py       fluffy pile bodies, tuft cards and baked occlusion for the five pile models
  common/golden_shapes.py     boxes, cylinders, tori, tubes, lathes and extrusions for furniture and fixtures
  housesurfaces/build.py      the house's tiling surface textures (docs/specs/26-house-art.md)
  housetrim/build.py          the white baseboard and crown molding profiles
  <model>/build.py            one folder per house model: furniture, fixtures, doors, pantry, wall art, garden
  roomkits/build.py           one model per graybox piece type of a room kit (kits/<Kit>.json), with kitstyle.py and details.py
  goldenretriever/            every golden retriever model, kept apart (its own README)
  hands/build.py              writes hands/Hands.blend and game/Assets/Art/Models/Hands/Hands.fbx
  tweezers/build.py           writes tweezers/Tweezers.blend and game/Assets/Art/Models/Tweezers/Tweezers.fbx
  garbagebin/build.py         writes garbagebin/GarbageBin.blend and .../GarbageBin/GarbageBin.fbx
  hairtuftcard/build.py       writes game/Assets/Art/Textures/HairTuftCard.png, the fur tuft texture
  hairtuft/ hairclump/ hairmound/ hairheap/ hairdrift/
                              one build.py each, writing <Pile>.blend and .../<Pile>/<Pile>.fbx
```

## 2. Build a Model

```bash
blender -b --factory-startup --python art-source/<model>/build.py
blender -b --factory-startup --python art-source/<model>/build.py -- --preview /tmp/<model>.png
```

Then, with the Unity Editor open, run Golden > Art > Configure Model Imports once for a new model. A rebuilt model reimports on its own.

## 3. Rules

1. One folder per model. A model's script imports only `common/golden_blender.py`, so a change to one model never changes another. The room kits are the exception: `roomkits/` builds every model of a kit from its exported graybox (`docs/specs/26-house-art.md` section 4.12), `blender -b --factory-startup --python art-source/roomkits/build.py -- --kit <Kit>`.
2. Geometry is written in Unity coordinates (meters, +Y up, +Z forward) and converted with `golden_blender.to_blender`.
3. Object names and pivots are a contract with `Golden.Presentation` code and its PlayMode tests (`docs/specs/25-art-pipeline.md` section 4).
4. The `.blend` files are generated and committed through Git LFS. Edit the script, not the `.blend`, so the model rebuilds the same way every time.
5. Colors live in the Unity materials under `game/Assets/Art/Models/<Model>/Materials/`, not in the FBX.
