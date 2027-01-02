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

# 15. A HUD that holds text can still draw nothing

## Problem Statement

The HUD tests read each label's `text` and passed, while the owner saw empty boxes. The panel's theme imported `unity-theme://default` and named no font, the panel settings had no text settings, and after an Editor restart no font resolved: `resolvedStyle.unityFont` and `unityFontDefinition` were both null, so every label held its string and drew no glyphs.

## Why it was bad

The owner found a broken HUD in a playtest for the second time, after the agent had reported it fixed. Tests that read strings cannot see a missing font.

## What to do instead

1. The theme `Assets/UI/GoldenTheme.tss` sets `-unity-font` on `:root` to the bundled `Assets/UI/Fonts/Inter-SemiBold.ttf`; never rely on an Editor or system font.
2. `HudReadabilityTests` asserts that every corner label, the bin prompt and a help message resolve a font with a glyph for every character, measure a real width, sit on screen and draw at 14 pixels or more on a 720-pixel-high screen. Run it after every change that touches the scene, the prefabs, the UI or the panel settings, and before every leg commit.
3. Never rebuild the playground while Play Mode runs: the prefab changes save and the scene does not, leaving `GameRoot.consumers` pointing at missing components. Check `Application.isPlaying` first and wait.

# 16. Parallel legs staged outside the project merge cleanly

## Problem Statement

Seven legs were ready to build at once, and the Editor recompiles on every file written under `Assets/`. Writing several legs into the project in parallel would have recompiled and broken the owner's Play session over and over and mixed unfinished legs into each test run.

## Why it was bad

The owner was playtesting in the same Editor, so every half-written file risked a black screen or a failed domain reload in their session, and no leg could be tested on its own.

## What to do instead

1. Write one conventions file (the C# 9 and analyzer rules, assemblies, naming, files to read) and give each parallel agent its own staging folder that mirrors `game/Assets`, with no Unity commands and no edits in the repo.
2. Have each agent return full new versions of the existing files it changes, the public API it adds to existing types, and the asset values to set, as Editor builder snippets instead of YAML.
3. Merge in leg order, one staging folder at a time: copy, recompile, create the assets through `unity command script run`, rebuild the scene, run the tests, commit. Legs whose shared types compile only together share one commit with one progress entry each.

# 17. Captured frame time does not advance unscaled time

## Problem Statement

`PantryTests` waited 0.5 s with `PlayerTestSupport.Hold`, which sums `Time.deltaTime` under `Time.captureDeltaTime`, and then expected the 0.3 s purchase flash to have ended. The flash counts `Time.unscaledDeltaTime` so it runs while paused, and test frames take about a millisecond of real time, so the flash was still running.

## Why it was bad

A correct panel failed its test, and the obvious fix, counting scaled time, would have broken the flash under pause.

## What to do instead

1. Wait with `PlayerTestSupport.Hold` for anything that counts `Time.deltaTime`.
2. Wait with `new WaitForSecondsRealtime(seconds)` for anything that counts unscaled time, such as UI flashes and message timers.

# 18. The batch test window is smaller than the Game view

## Problem Statement

`HudReadabilityTests` required 14 screen pixels per letter and passed in the Editor's Retina Game view, then failed in `node scripts/unity.mjs verify`, where the batch player window drew the same 22 px text at 12.8 pixels.

## Why it was bad

The gate failed on a screen size no player uses, and lowering the bar to pass it would have hidden a real defect at 720p.

## What to do instead

1. Judge UI sizes as a share of the screen: font size over the panel's root height, times 720, at 14 or more.
2. Run every UI size test in both the Editor and the batch `test:play` gate before calling it done.

# 19. A rebuild straight after a recompile can throw

## Problem Statement

`PlaygroundBuilder.Rebuild()` threw the first time it ran right after a recompile that added new scripts and assets, and passed unchanged a minute later. The first PlayMode run started in the same window ended with "An unexpected error happened while running tests".

## Why it was bad

A whole PlayMode run of about ten minutes was lost, and the error looked like a defect in the new code.

## What to do instead

1. After `unity command script recompile` reports completed, run `unity status --until-ready --project-path game` before the rebuild or a test run.
2. When the rebuild throws once with no change to the code, run it once more before debugging; if it throws again, read the exception.

# 20. A PlayMode run leaves a temporary scene in Assets

## Problem Statement

The leg script runs the HUD guard in the Editor and then `git add -A`. Unity had written `Assets/InitTestScene<guid>.unity` for the PlayMode run and had not yet deleted it, so the `DOOR-1` commit carried that scene and its meta file, and the next status showed them as deleted.

## Why it was bad

A commit held a generated file that no spec names, and removing it needed a second commit.

## What to do instead

1. `.gitignore` lists `game/Assets/InitTestScene*.unity` and its meta file.
2. Read `git status --short` before every commit for files the leg does not name.

# 21. Builder snippets pasted by text search carry their notes into code

## Problem Statement

A staged builder snippet held code blocks between `EDIT n.` headings and `Notes on EDIT n:` paragraphs. A merge script found blocks by searching for `EDIT 5.`, which also appeared inside an earlier note, so it pasted one block twice and a notes paragraph into `PlaygroundBuilder.cs`.

## Why it was bad

Three recompiles were spent on duplicate members and on prose parsed as C#.

## What to do instead

1. Staging agents put each builder edit in its own file, `stage-<name>/Scripts/Editor/edits/<n>-<what>.cs.txt`, holding only the code, and keep notes in `NOTES.md`.
2. A merge script anchors on a line that occurs once and asserts the count before replacing.

# 22. A config asset change was checked with PlayMode tests only

## Problem Statement

`lookSensitivity` in `PlaygroundPlayer.asset` was doubled and checked with the PlayMode look tests, then pushed. `CommittedConfigTests.PlaygroundPlayerMatchesTestDefinitions`, an EditMode test, requires every committed playground value to equal `TestDefinitions`, so the pushed commit failed `test:edit`.

## Why it was bad

A red commit reached origin, and the next leg's verify run found it.

## What to do instead

1. A change to any asset in `Assets/Config/` updates `TestDefinitions` in the same commit.
2. Run the full EditMode suite before committing any change, however small; it takes under 20 seconds.

# 23. Blend shapes need a rig to import as a skinned mesh

## Problem Statement

`Hands.fbx` carried a `Pinch` shape key, but with the model importer's rig set to `None` Unity imported the hand as a `MeshRenderer` with a mesh holding the blend shape. `MeshRenderer` has no blend shape API, so the pinch could not be driven.

## Why it was bad

The import looked correct (the mesh reported one blend shape), and the cause only showed when code looked for a `SkinnedMeshRenderer`.

## What to do instead

Import every model with rig `Generic` and no avatar (`ArtModelImport.Configure`). A mesh with blend shapes then imports as a `SkinnedMeshRenderer`, and a model without them still imports as a `MeshRenderer` with no Animator.

# 24. The playground rebuild rewrites every file ID

## Problem Statement

`PlaygroundBuilder.Rebuild` regenerated `Playground.unity` and the `HeldTool` object in `Player.prefab` with new file IDs. The scene diff was 3,000 lines for a change to two serialized fields, and the reverted scene pointed at `HeldTool` components by IDs that no longer existed.

## Why it was bad

A visual change became a whole-scene diff that conflicts with any other branch touching the scene.

## What to do instead

1. For a change to serialized fields on an existing object, load the prefab with `PrefabUtility.LoadPrefabContents`, set the fields through `SerializedObject`, and save. File IDs stay the same and the diff is the changed lines.
2. Keep `PlaygroundBuilder` in step with the change, so a later full rebuild produces the same result.
3. Read `git diff --stat` after any builder run, and revert files the change does not need.

# 25. FBX material colors import in the wrong color space

## Problem Statement

Blender material colors are linear. The FBX importer copied them into Unity materials as sRGB, so skin `#E0AC69` came in as a dark orange.

## Why it was bad

The model looked wrong in the game while the Blender preview looked right.

## What to do instead

Set each model material's color in its Unity `.mat` asset from the hex value in `docs/specs/25-art-pipeline.md` section 5. Never rely on the color an FBX carries.

# 26. FBX export drops unused material slots

## Problem Statement

`HairTuft` has no body, so no face used its `HairShade` slot. The FBX exporter left the material out, and a setup script that set the color of `HairTuft/Materials/HairShade.mat` threw because the asset never existed.

## Why it was bad

The script stopped halfway through the asset setup and had to run again.

## What to do instead

A material exists in Unity only when a face of the model uses it. Scripts that set model materials skip a material that a model does not have.

# 27. ModelImporter has no sourceMaterials in Unity 6.7

## Problem Statement

`ArtModelImport.Configure` used `ModelImporter.sourceMaterials` to list a model's materials, and the Editor failed to compile with `CS1061`: the property does not exist in Unity `6000.7.1f1`.

## Why it was bad

A recompile cycle was lost on an API that general Unity knowledge says exists.

## What to do instead

List a model's material names from the renderers of the imported model (`AssetDatabase.LoadAssetAtPath<GameObject>(path)`), and check an importer API against the installed Editor with `script eval` reflection before writing code that depends on it.

# 28. URP turns off emission on a material whose emission mode is None

## Problem Statement

`PlaygroundBuilder.EmissiveMaterial` enabled `_EMISSION` and set `globalIlluminationFlags` to `None`. URP 17.7's `BaseShaderGUI.SetMaterialKeywords` keeps `_EMISSION` only while the flags include `RealtimeDirectEmission`, and it runs on every reimport, so `Emissive.mat` was committed without the keyword and no fixture in the playground or the house glowed. A material checked right after the build still showed the keyword, which hid the problem until after a recompile.

## Why it was bad

The LIGHT-2 lamps shipped without their glow, and a HOUSE-2 test failed for a reason the material's own code did not show.

## What to do instead

1. An emissive URP material sets `globalIlluminationFlags` to `MaterialGlobalIlluminationFlags.RealtimeDirectEmission` along with `EnableKeyword("_EMISSION")`.
2. Check a material's keywords after a recompile or reimport, not only right after the code that sets them; a test that reads `IsKeywordEnabled` in Play Mode covers this.

# 29. A reused staging folder carries another run's files

## Problem Statement

Parallel agents wrote into `scratchpad/stage-<name>` folders, and the integrator merged each folder with `rsync -a` into `game/Assets`. Two folders, `stage-furniture` and `stage-doors`, already held files from an earlier session's agents with the same folder names: old copies of `GameRoot.cs`, `GameText.cs`, door and audio scripts, tests and a snippet file. The merge overwrote current files with them, and the compile failed with missing members.

## Why it was bad

Each time, the run lost a compile cycle and had to find, restore and delete the stale files by hand from `git status`. A stale file that still compiled would have shipped an old copy of a runtime file without any error.

## What to do instead

1. Before starting an agent, empty its staging folder (`rm -rf scratchpad/stage-<name>`), or give each run a fresh folder name.
2. Before merging, list the folder's files and merge only the files the agent's report names.

# 30. A relative GameObject.Find matches any parent with that name

## Problem Statement

The house tests find pieces with `GameObject.Find("Furniture/EntryBench")`. The skin layer added `Skins/Furniture/EntryBench`, and the find returned the skin, which has no `FurnitureAuthoring`, so three furniture tests failed in the batch run. The Editor run had passed because the skin group did not exist yet.

## Why it was bad

A presentation-only change broke gameplay tests, and the cause showed only in the full batch run.

## What to do instead

1. Never give a new object the same name as an existing root or group, even under another root; the skin groups are `SkinFurniture`, `SkinDecor` and so on.
2. Run the full PlayMode suite after adding any object to a scene, not only the tests of the new feature.

# 31. A baked reflection probe sees only static objects

## Problem Statement

The entry mirror's baked reflection probe showed only the sky. A baked probe renders only objects flagged Reflection Probe Static, and no skin was flagged, so the bake saw an empty world.

## Why it was bad

The mirror looked like a window to the sky, and the cubemap had to be inspected to see why.

## What to do instead

1. Before `Lightmapping.BakeReflectionProbe`, flag every object the probe should see with `StaticEditorFlags.ReflectionProbeStatic`, and bake after the last object exists.
2. Check a baked cubemap by converting it (`sips -s format png <probe>.exr`) and looking at it before judging the material.

# 32. Each scene builder rewrites the prefabs the other scene uses

## Problem Statement

`PlaygroundBuilder.Rebuild` ran on its own for a playground change. It rewrote the shared `Player`, `GarbageBin` and furniture prefabs with new file IDs. `House.unity` still pointed at components inside those prefabs by the old IDs, so its `GameRoot.consumers` held missing entries, and all 67 house PlayMode tests failed on `GameRoot.consumers[6]: is not set`.

## Why it was bad

The playground tests passed, so nothing pointed at the house until the batch verify. The run lost a full verify cycle and an Editor restart to find it.

## What to do instead

1. After rebuilding either scene, rebuild the other one too: `PlaygroundBuilder.Rebuild()`, then `HouseBuilder.Rebuild()`, both with Play Mode stopped.
2. Run the batch verify only after both rebuilds, because it is the only gate that runs both scenes' tests together.

# 33. A reopened Editor starts on an empty scene

## Problem Statement

After the batch gates, the agent reopened the Editor with `unity open` and reported it ready. Twice the owner found it "not working": the first relaunch with a relative path quit at once, and the second opened on an empty Untitled scene, so pressing Play showed nothing.

## Why it was bad

The owner tested an Editor with no house in it, and two rounds went to finding out why.

## What to do instead

1. Reopen with the absolute project path, `unity open <repo>/game`, then `unity status --until-ready --project-path <repo>/game`.
2. Once ready, open the scene the owner will test (`EditorSceneManager.OpenScene("Assets/Scenes/House/House.unity")` through `unity command script eval`) and confirm the active scene's path before reporting.

# 34. Generated assets keyed by object name collide on siblings that share a name

## Problem Statement

`HouseSkins.SurfaceCopy` saved each surface mesh as `<parent>_<name>_<material>.asset`. The pool room holds six boxes all named `Floor`, so all six skins wrote and then shared one mesh, the last floor strip, and the lawn under the house showed through the pool deck. Every test passed, because each graybox floor was still replaced by a skin.

## Why it was bad

The bug drew grass inside a room, and only a rendered view of the room showed it.

## What to do instead

1. Key a generated asset by something unique: when siblings share a name, add the sibling index, as `SurfaceCopy` does now.
2. After a rebuild, render each changed room and look at it; a test that only checks that a renderer was replaced cannot see what the replacement draws.

# 35. Blender's FBX export turns nested parts 90 degrees

## Problem Statement

The utensil models built their moving parts as a hierarchy (`Drum` holding `Roll`, `Pivot` holding `Gauge` holding `Needle`). With `bake_space_transform`, Blender's FBX exporter wrote every grandchild of the root turned 90 degrees about X and offset, so every tool drew stood on end, and the owner saw them all pointing down. Direct children of the root, like the tweezers' arms, came through correctly, so the older models hid the problem.

## Why it was bad

Eight models shipped to the owner looking wrong, and tests that only checked part names and tips passed.

## What to do instead

1. Export every part as a direct child of the root, naming it with its path (`Drum__Roll`), and rebuild the nesting in Unity (`ToolRig.Nest`).
2. After importing a new model, read its transforms back in Unity (`localPosition`, `localEulerAngles` of each child) and render it from the player camera before judging it.

# 36. A test filter with several names matches nothing, and a polling loop waits it out

## Problem Statement

`unity command test run --filter-type testName --filter "A;B;C;D"` was given four namespace prefixes joined by semicolons. The filter matched no test, the command printed `No PlayMode tests matched` and started nothing, and the polling loop after it waited the full ten minutes for a run that never began. It happened twice in one run.

## Why it was bad

Twenty minutes went to waiting on nothing, and the second time the wait also hid a compile error that the run would have reported at once.

## What to do instead

1. Pass one name or prefix per `--filter`, such as `Golden.Runtime.Tests.House`, and run the groups one after another.
2. Read the `test run` output before polling: stop when it says no tests matched or reports an error.
3. Recompile and confirm `failed: false` before starting a test run.

# 37. Draws queued from LateUpdate never reach a manual Camera.Render, and teardown must not create objects

## Problem Statement

`HairField` first queued its `Graphics.RenderMeshIndirect` calls in `LateUpdate`. Captures made with `camera.Render()` into a render texture showed no hair at all, though the Game view did, and an hour went into the shaders before the cause showed. Later, `HairDrapeVisual.OnDestroy` called `HairField.For`, which creates a field when none exists; while a test unloaded the scene, that moved a new object into the unloading scene and failed 116 PlayMode tests with "Destination scene is being unloaded".

## Why it was bad

The screenshots used to judge the fur were wrong, and a one-line teardown call turned most of the PlayMode suite red.

## What to do instead

1. Issue per-camera draws from `RenderPipelineManager.beginCameraRendering` with `RenderParams.camera` set to that camera, so every render, manual ones included, draws them.
2. In `OnDestroy` and `OnDisable`, only look objects up (`HairField.TryFor`); never call anything that can create an object or move one between scenes.

# 38. A render texture flips the projection, and Runtime cannot see Presentation

## Problem Statement

The strand shader kept every ribbon at least a pixel wide with `distance * 2 / (_ScreenParams.y * UNITY_MATRIX_P._m11)`, clamped with `max(_m11, 1e-3)`. Rendering into a render texture, as every capture does, flips the projection's Y, so `_m11` was negative, the clamp made it 0.001 and every strand came out meters wide. Separately, the hair's room reveal was first written in `Golden.Runtime` to read `RoomAuthoring`, and failed to compile: `Golden.Runtime` does not reference `Golden.Presentation`, and adding the reference needs the owner's approval.

## Why it was bad

The first capture of the strands showed shards across the whole room and cost a debugging round; the assembly mistake cost a rewrite of the revealer.

## What to do instead

1. Take projection terms as magnitudes (`abs(UNITY_MATRIX_P._m11)`) wherever a shader sizes something by pixels.
2. Before writing a component, check which assemblies its file may reference (`*.asmdef` `references`). Presentation code that needs scene data from a Runtime component gets its own Presentation component, written by the builders beside the Runtime one.

# 39. Editor Play Mode plays on the owner's save

## Problem Statement

To capture the new pantry menu, an agent entered Play Mode in the owner's Editor and ran `script eval` to add coins and buy offers before opening the menu. The open scene was the house, so the session had loaded the owner's `house.json`; stopping Play Mode saved the changed coins, offer levels and bag into both `house.json` and `house.json.bak`.

## Why it was bad

The owner's own save changed without their knowledge, and the backup held the same change, so it could not be restored from the file beside it.

## What to do instead

1. Before entering Play Mode to look at something, set `Golden.Editor.HairSwitchMenu.HairInPlayMode = false` through `script eval`: with hair off, the session saves to memory only. Set it back to true after stopping Play Mode.
2. Record the save file's checksum before and compare after, and report any change.
3. Change session state in Play Mode only with the owner's go-ahead; a PlayMode test, which uses its own storage, is the place for state a check needs.

# 40. A capture script that outlives Play Mode moves the scene itself

## Problem Statement

Capture scripts run with `script eval` teleported the player with `PlayerMotor.Teleport` while awaiting delays. When one outlived Play Mode (a timeout, an exception, or a `playmode stop` racing it), its last teleports ran in Edit Mode and moved the scene's own Player into Goldie's barn, 200 m under the playground. The next `PlaygroundBuilder.Rebuild`, which keeps the Player where it stands, saved the scene that way, and three hair tests failed because the player started outside every room.

## Why it was bad

A round of debugging went to the room reveal and the save files before the scene's Player turned out to be the cause.

## What to do instead

1. Start every capture script with `if (!Application.isPlaying) return "not playing";` and check it again after each await.
2. Before committing a rebuilt scene, check that the Player stands at its spawn: the playground's at (0, 0, -8), the house's at (0, 0, -11.7).

# 41. A domain reload on entering Play Mode drops a save redirect set in a static

## Problem Statement

To capture finds in the house, an agent redirected saves by setting the static `GameRoot.SaveStorageOverride` through `script run`, then edited a `.cs` file and entered Play Mode in the same step. Unity compiled the edit and reloaded the domain as Play Mode started, the static went back to null, and the session loaded and saved over the owner's `house.json`. The console's `[Save] house: LOADED`, where a redirected new game reads `NEW_GAME`, was the only sign.

## Why it was bad

The owner's save took test coins and finds; it was restored only because a copy had been taken before the session.

## What to do instead

1. Finish every code edit and `unity recompile` before setting a static save redirect; never edit a script between the redirect and Play Mode.
2. After entering Play Mode, read the `[Save]` line: anything but `NEW_GAME` means the redirect did not hold. Stop Play Mode at once and compare the save's checksum.
3. Copy the save files before each Play Mode session, so a write can be undone byte for byte.
