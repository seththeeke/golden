# Agent Lessons

Status: Standard, 2026-12-30.

Lessons from building legs in this repository. Each lesson states a problem an agent hit, why it cost time or correctness, and the practice that replaces it. Read this file before the first Unity command of a session. A new lesson is appended in the same three-part structure, numbered after the last.

# 1. Waiting blind on the first Editor open

## Problem Statement

The first `unity open game` was followed by one `unity status --until-ready --timeout 900`. The Editor had started in Safe Mode because of compile errors, so the Pipeline package never loaded. `unity status` reported `STATUS_PIPELINE_LOAD_PENDING`, not Safe Mode, and the wait ran until the shell's 10-minute command limit.

## Why it was bad

About 15 minutes passed with no progress. The cause was visible in `game/Logs/Editor.log` within the first minute.

## What to do instead

1. Poll `unity status --until-ready` with `--timeout 60` in a loop, at most 10 rounds.
2. After every round that is not ready, run `unity pipeline editors --format json` and read `safeMode`, then `grep -E "error CS|safe_mode" game/Logs/Editor.log`.
3. A `safe_mode` line or an `error CS` line means compile errors: fix them before waiting again.

# 2. A root `csc.rsp` applies to package code

## Problem Statement

`game/Assets/csc.rsp` with `-nullable:enable` and `-warnaserror+` was applied by Unity 6.7 to package assemblies as well, and uGUI's own code failed with hundreds of nullable errors.

## Why it was bad

The Editor booted into Safe Mode (lesson 1), and the spec's compiler layout had to change.

## What to do instead

1. Never create `game/Assets/csc.rsp`. `ArchitectureTests.NoCompilerOptionsAtAssetsRoot` enforces this.
2. Put one `csc.rsp` beside each `.asmdef`, as `docs/specs/00-foundation.md` rule 3.1.7 states.

# 3. Unity 6.7 compiles C# 9

## Problem Statement

`readonly record struct` failed with `CS8773` (needs C# 10). Every `record` failed with `CS0518` (`IsExternalInit` is not defined on .NET Standard 2.1).

## Why it was bad

Each failure cost a recompile cycle, and the spec's id types had to be rewritten.

## What to do instead

1. Write C# 9 only: no record structs, no file-scoped namespaces, no global usings, no `required` members.
2. Records compile in `Golden.Core`, which holds the `IsExternalInit` shim. An assembly without internal access to `Golden.Core` that declares a record needs its own internal shim, and `NamingConventionTests` must skip it.

# 4. Unity 6.7 lifecycle analyzers fail the build

## Problem Statement

With `-warnaserror+`, `UAL0010` failed a class holding a static field with a mutable object, and `UAC0005` failed a call to `AppDomain.GetAssemblies()`.

## Why it was bad

The analyzers are new in Unity 6.7 and are not in general C# knowledge, so the first compile of affected code always failed.

## What to do instead

1. Mark a type whose static field holds a mutable object with `[Unity.Scripting.LifecycleManagement.NoAutoStaticsCleanup]` when the value is fixed for the process. Use `[AutoStaticsCleanup]` on a `partial` type otherwise.
2. List assemblies with `UnityEngine.Assemblies.CurrentAssemblies.GetLoadedAssemblies()`.
3. `docs/specs/00-foundation.md` rule 3.3.7 is the source of truth.
4. The analyzers also fire on `static readonly` fields of value types, such as `private static readonly ZoneId Pile = ...`, and in test classes. In tests, use instance fields. In Editor builders with fixed tables, mark the class `[NoAutoStaticsCleanup]`.

# 5. Quitting and reopening the Editor for batch gates

## Problem Statement

`unity test` and `unity build` refuse a project an Editor has open. The agent tested inside the Editor during each leg, then quit and reopened it four times to run `node scripts/unity.mjs verify` in batch mode.

## Why it was bad

Each reopen cost an import and a ready wait of one to five minutes. The Editor that a leg needs for asset work was gone while the gates ran.

## What to do instead

1. During a leg, use the open Editor: `unity command script recompile`, `unity command test run --mode editor`, and `unity command test run --mode playmode --async-tests true` with `unity command test status`.
2. Run batch `verify` once per batch of legs, not once per leg, unless the leg changes timing, physics or build settings.
3. Close an Editor only with `unity command editor quit`, and only an Editor the agent opened. `unity close` fails with `PROJECTS_CLOSE_UNREACHABLE` and needs `--force`.

# 6. Batch PlayMode runs at a different frame rate

## Problem Statement

PlayMode tests that passed in the Editor failed in batch mode. Frames ran so fast that each frame's move was below the CharacterController's default `minMoveDistance` of 0.001 m, so the player never touched the ground. Irregular frame times also broke distance checks and frame-count waits.

## Why it was bad

Two extra quit, fix and reopen cycles. The frame-rate dependence was a real bug that the Editor runs hid.

## What to do instead

1. Set `minMoveDistance` to 0 on every CharacterController.
2. Movement and timing tests set `Time.captureDeltaTime = 1f / 60f` and restore it to 0 in `TearDown`.
3. Waits in PlayMode tests sum `Time.deltaTime` up to a time limit. They never count frames.
4. A leg that touches movement, physics or timing runs batch `test:play` before its commit.

# 7. Shell habits in the agent shell

## Problem Statement

`unity` was not on the agent shell's `PATH`. In zsh, a variable such as `$F="--caller plugin --skill x"` passed as one argument, and `for v in "a b c"; do set -- $v` did not split.

## Why it was bad

Each mistake cost a failed command and a rewrite.

## What to do instead

1. Call the CLI as `~/.unity/bin/unity`.
2. Wrap repeated flags in a shell function, as in `c() { ~/.unity/bin/unity command "$@" --caller plugin --skill unity-pipeline --project-path "$P"; }`, and write loops with explicit calls or arrays.
3. Parse only stdout of `--format json`. Read the shape before indexing it, because `unity command --query` has no `data.items`.

# 8. Editor scripting traps

## Problem Statement

A `script run` builder created assets, then called `EditorSceneManager.OpenScene`, which unloaded them and threw `MissingReferenceException`. `GetComponent<T>() ?? AddComponent<T>()` returned Unity's fake null instead of adding the component.

## Why it was bad

Each trap cost a run and a rewrite of the builder.

## What to do instead

1. Reload every asset with `AssetDatabase.LoadAssetAtPath` after opening a scene.
2. Never use `??` or `?.` on a `UnityEngine.Object`. Compare with `== null`.
3. Keep builders outside `Assets/` (the session scratchpad) and run them with `unity command script run --file <path> --entry <Class.Method>`.

# 9. A scene is not done until it is seen

## Problem Statement

The first playground room passed its tests but rendered almost black: the closed ceiling shadowed the whole interior from the directional light. A letter built from bars was unreadable.

## Why it was bad

The owner would have opened a dark room, and the tests could not catch it.

## What to do instead

1. After building or changing a scene, render it from player height in each direction (a temporary camera to a PNG in the scratchpad) and look at the images.
2. In Play Mode, capture with `unity command capture game_view` before reporting a visual change as done.

# 10. Stale coverage results

## Problem Statement

`build/unity/coverage/` kept results from earlier runs, and the coverage gate read every file in it.

## Why it was bad

An old high figure could hide a class that dropped below 90%.

## What to do instead

`node scripts/unity.mjs test:edit` deletes `build/unity/coverage/` before it runs. Never run the `coverage` gate on results from an earlier `test:edit` run.

# 11. Editor test results arrive as ndjson

## Problem Statement

A helper script parsed `unity command test status --format json` output as one JSON document. The result held one JSON object per line, so the parse failed and the run looked broken.

## Why it was bad

A passing test run was reported as an error, and debugging the helper cost a round trip.

## What to do instead

1. Read `unity command test status --detail failures` in the human format and match the `status:` and `summary:` lines. For JSON, parse line by line.
2. Start PlayMode runs with `--async-tests true`, then poll `test status` until `status: completed`.

# 12. A test helper named after a namespace

## Problem Statement

A static test helper `Session(...)` in namespace `Golden.Core.Tests.Collection` failed with `CS0118: 'Golden.Core.Tests.Session' is a namespace but is used like a variable`, because the test tree has a `Session` folder namespace.

## Why it was bad

Every test file using the helper failed to compile, and the cause is not obvious from the call site.

## What to do instead

Name fixture methods with a verb, as in `NewSession(...)`, never with the bare name of a folder under `Tests/EditMode/Core/`.

# 13. Later legs add writers to shared HUD elements

## Problem Statement

`HudTests.SetPromptAndSetCrosshairUpdateTheElements` passed in `HUD-1`. It failed after `COL-3` and `ECO-2`, because `InteractionScanner` and `CollectionDriver` set the prompt and crosshair every frame and overwrote the values the test set.

## Why it was bad

A test of one component broke because of a correct change elsewhere, and the full PlayMode run surfaced it only at the end of the batch.

## What to do instead

1. A PlayMode test that drives a shared presenter directly turns off every other writer of it in the loaded scene first.
2. After a leg adds a per-frame writer to the HUD, run the `Golden.Runtime.Tests.Hud` PlayMode tests before committing.


# 14. A capture can hide unreadable text

## Problem Statement

The HUD passed its tests and showed up in Game view captures, but the owner could not read it. The panel scaled from a 1920 by 1080 reference matched on width, and the docked Game view was 501 by 417, so 20 px text drew at about 5 px. The capture tool upscaled the image to 1280 by 720, and the blur read as low capture quality instead of a defect.

## Why it was bad

A leg was reported as done with a HUD the player could not use, and the owner found it in a playtest.

## What to do instead

1. Read `gameViewWidth` and `gameViewHeight` from every capture, and `Screen.width`, `Screen.height` and `Screen.dpi` in Play Mode, before judging text.
2. Treat text that is not crisp in a capture as a defect. Check it at the owner's real Game view size.
3. Scale UI Toolkit panels from 1280 by 720 with match 0.5 (`docs/specs/10-hud-and-devtools.md`).

# 15. Blend shapes need a rig to import as a skinned mesh

## Problem Statement

`Hands.fbx` carried a `Pinch` shape key, but with the model importer's rig set to `None` Unity imported the hand as a `MeshRenderer` with a mesh holding the blend shape. `MeshRenderer` has no blend shape API, so the pinch could not be driven.

## Why it was bad

The import looked correct (the mesh reported one blend shape), and the cause only showed when code looked for a `SkinnedMeshRenderer`.

## What to do instead

Import every model with rig `Generic` and no avatar (`ArtModelImport.Configure`). A mesh with blend shapes then imports as a `SkinnedMeshRenderer`, and a model without them still imports as a `MeshRenderer` with no Animator.

# 16. The playground rebuild rewrites every file ID

## Problem Statement

`PlaygroundBuilder.Rebuild` regenerated `Playground.unity` and the `HeldTool` object in `Player.prefab` with new file IDs. The scene diff was 3,000 lines for a change to two serialized fields, and the reverted scene pointed at `HeldTool` components by IDs that no longer existed.

## Why it was bad

A visual change became a whole-scene diff that conflicts with any other branch touching the scene.

## What to do instead

1. For a change to serialized fields on an existing object, load the prefab with `PrefabUtility.LoadPrefabContents`, set the fields through `SerializedObject`, and save. File IDs stay the same and the diff is the changed lines.
2. Keep `PlaygroundBuilder` in step with the change, so a later full rebuild produces the same result.
3. Read `git diff --stat` after any builder run, and revert files the change does not need.

# 17. FBX material colors import in the wrong color space

## Problem Statement

Blender material colors are linear. The FBX importer copied them into Unity materials as sRGB, so skin `#E0AC69` came in as a dark orange.

## Why it was bad

The model looked wrong in the game while the Blender preview looked right.

## What to do instead

Set each model material's color in its Unity `.mat` asset from the hex value in `docs/specs/22-art-pipeline.md` section 5. Never rely on the color an FBX carries.

# 18. FBX export drops unused material slots

## Problem Statement

`HairTuft` has no body, so no face used its `HairShade` slot. The FBX exporter left the material out, and a setup script that set the color of `HairTuft/Materials/HairShade.mat` threw because the asset never existed.

## Why it was bad

The script stopped halfway through the asset setup and had to run again.

## What to do instead

A material exists in Unity only when a face of the model uses it. Scripts that set model materials skip a material that a model does not have.

# 19. ModelImporter has no sourceMaterials in Unity 6.7

## Problem Statement

`ArtModelImport.Configure` used `ModelImporter.sourceMaterials` to list a model's materials, and the Editor failed to compile with `CS1061`: the property does not exist in Unity `6000.7.1f1`.

## Why it was bad

A recompile cycle was lost on an API that general Unity knowledge says exists.

## What to do instead

List a model's material names from the renderers of the imported model (`AssetDatabase.LoadAssetAtPath<GameObject>(path)`), and check an importer API against the installed Editor with `script eval` reflection before writing code that depends on it.

# 20. UI Toolkit text with no font falls back to system fonts

## Problem Statement

The HUD named no font and relied on the default runtime theme. Its labels resolved no font, so UI Toolkit drew them from macOS system fonts (`DynamicOS` font assets). On one Mac the glyphs came out giant and scrambled across the screen; clearing the font atlases did not help.

## Why it was bad

The HUD was unreadable, and the owner first took it for stray text in the scene. A release build would have depended on whatever fonts each player's PC has.

## What to do instead

1. Ship the UI font in the project and set it on `:root` in `GoldenTheme.tss` with `-unity-font-definition`.
2. When text looks wrong, read a label's `resolvedStyle.unityFontDefinition` in Play Mode before changing atlases or styles: a null font means a system-font fallback.
