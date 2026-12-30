# game

Status: Package, 2026-12-30.

The Unity project for Golden, pinned to Unity `6000.7.1f1` with URP. Specs live in `docs/specs/`; the architecture lives in `docs/standards/game-architecture.md`.

## 1. Open the Project

```bash
~/.unity/bin/unity open game
```

The first open imports packages and takes several minutes. Open `Assets/Scenes/Playground/Playground.unity` and press Play.

## 2. Layout

```
game/
  README.md
  .editorconfig             C# formatting
  Packages/manifest.json    Unity packages, pinned versions
  ProjectSettings/          includes ProjectVersion.txt, the pinned editor
  Assets/
    Config/                 configuration assets (balance, catalog, levels)
    Scenes/Playground/      the permanent test bed
    Scripts/                one folder per assembly, each with its .asmdef and csc.rsp
    Tests/EditMode/         Golden.Core.Tests, Golden.Config.Tests
    Tests/PlayMode/         Golden.Runtime.Tests
    Input/                  the Input Actions asset
    UI/                     UI Toolkit documents and style sheets
    Prefabs/
    Art/                    placeholder materials until Phase 3
    Settings/               URP and quality assets
```

## 3. Assemblies

| Assembly | Folder | Holds |
|---|---|---|
| `Golden.Core` | `Assets/Scripts/Core/` | The simulation; no Unity engine references |
| `Golden.Config` | `Assets/Scripts/Config/` | ScriptableObject configuration and its conversion |
| `Golden.Runtime` | `Assets/Scripts/Runtime/` | The shell: composition root, player, input, stations, HUD |
| `Golden.Presentation` | `Assets/Scripts/Presentation/` | Visuals and audio; nothing references it |
| `Golden.DevTools` | `Assets/Scripts/DevTools/` | Developer panel and scenarios; Editor and development builds only |
| `Golden.Editor` | `Assets/Scripts/Editor/` | Build scripts and scene builders |

`docs/specs/00-foundation.md` section 3.3 lists every reference each assembly may have; `ArchitectureTests` enforces it.

## 4. Gates

| Command | Does |
|---|---|
| `node scripts/unity.mjs compile` | Compiles with warnings as errors |
| `node scripts/unity.mjs test:edit` | EditMode tests with coverage |
| `node scripts/unity.mjs coverage` | 90% per class in `Golden.Core` and `Golden.Config` |
| `node scripts/unity.mjs test:play` | PlayMode tests |
| `node scripts/unity.mjs build` | Development player in `game/Builds/Development/` |
| `node scripts/unity.mjs verify` | All of the above in order |

Test and build gates need the Editor closed. With the Editor open, run tests from Window > General > Test Runner.

## 5. Rules for Agents

1. Drive an open Editor through `unity command`; never hand-edit `.unity`, `.prefab` or `.asset` files while one is reachable.
2. Never close the owner's Editor to run a gate; use `unity recompile` and ask the owner to run the Test Runner.
3. One `MonoBehaviour` per file, named after the class.
