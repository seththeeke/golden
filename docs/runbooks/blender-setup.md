# Runbook: Blender Setup

Status: Runbook, 2026-12-30. Owner, once per machine that builds models.

Blender builds every model in `art-source/` (`docs/specs/22-art-pipeline.md`). The build scripts run Blender without its window, so the owner needs Blender only to install it and, when wanted, to look at a model.

## 1. Install

1. In a terminal: `brew install --cask blender`.
2. Check: `blender --version` prints `Blender 5.3.1`.

## 2. Rebuild a Model

1. In a terminal at the repository root: `blender -b --factory-startup --python art-source/hands/build.py`.
2. The script prints `FBX` and the path it wrote. With the Unity Editor open, the model reimports when the Editor window gets focus.
3. For a new model, in Unity: menu Golden > Art > Configure Model Imports.

## 3. Look at a Model in Blender

1. Open Blender from Applications.
2. File > Open, then `art-source/hands/Hands.blend` (or another model's `.blend`).
3. Middle mouse drag orbits, scroll zooms, Shift with middle mouse drag pans. Numpad period frames the selected object.
4. Close without saving. The build script rewrites the `.blend`, so edits made by hand are lost on the next build.

## 4. Look at a Model in Unity

1. In the Project window, open `Assets/Art/Models/Hands/` and click `Hands`. The Inspector preview at the bottom shows the model; drag in it to orbit.
2. Press Play in the playground to see it in the player's hands.
