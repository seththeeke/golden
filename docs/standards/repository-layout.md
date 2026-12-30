# Repository Layout

Status: Standard, 2026-12-30.

## 1. Top Level

```
golden/
  AGENTS.md                 binding rules for every AI agent
  CLAUDE.md                 Claude Code entry: imports AGENTS.md
  README.md                 human quickstart
  blueprint.config.json     project name, repository, packages
  package.json              root repo scripts only
  .claude/                  agent skills and subagents; thin pointers to docs/
  .github/workflows/ci.yml  pull request and main branch checks
  .githooks/pre-commit      repo checks
  .gitattributes            Git LFS rules for binary assets (FND-1)
  docs/
    brief.md                the product brief and its Clarifications
    initial-spec.md         the owner's original design document (source material)
    specs/                  one spec per system, plus phases and execution order
    standards/              how this project works
    playbooks/              step-by-step procedures agents follow
    runbooks/               manual steps for the owner
    templates/              starting points for specs and runbooks
  scripts/                  repo scripts, the Unity gate runner, and their tests
  game/                     the Unity project (FND-1)
  art-source/               Blender build scripts and .blend files (docs/specs/22-art-pipeline.md)
```

## 2. Rules

1. Directory lock. Code goes only into the packages listed in `blueprint.config.json` `packages`, following that package's `README.md`. `scripts/check-layout.mjs` fails on any other top-level directory, on a configured package whose directory is missing, and on a package without a `README.md`.
2. Adding a package (as `art-source/` was by `docs/specs/22-art-pipeline.md`): a spec states why, the package is added to `packages`, and its directory starts with a `README.md`. All three land in one commit before any content.
3. Unity's generated folders (`Library/`, `Temp/`, `Obj/`, `Logs/`, `UserSettings/`, `Builds/`) and IDE project files are git-ignored. Every other file Unity writes under `Assets/`, `Packages/` and `ProjectSettings/` is committed, including every `.meta` file.
4. Binary assets (textures, models, audio, fonts) are stored with Git LFS per `.gitattributes`. Unity serializes scenes, prefabs and ScriptableObjects as text (Asset Serialization Mode: Force Text), so they diff and merge as text.

## 3. Inside `game/`

```
game/
  README.md
  .editorconfig             analyzer severities for C#
  Packages/manifest.json    Unity packages, pinned versions
  ProjectSettings/          includes ProjectVersion.txt, the pinned editor
  Assets/
    Config/
      Balance/              BalanceProfile assets (PlaygroundBalance, HouseBalance)
      Catalog/              equipment, container and upgrade definitions
      Levels/               LevelConfig assets
    Scenes/
      Playground/           the permanent test bed
      House/                the production level (Phase 3)
      Menus/                main menu (Phase 2)
    Scripts/
      Core/                 Golden.Core
      Config/               Golden.Config
      Runtime/              Golden.Runtime
      Presentation/         Golden.Presentation
      DevTools/             Golden.DevTools
      Editor/               Golden.Editor
      Steam/                Golden.Steam (Phase 7)
    Tests/
      EditMode/             Golden.Core.Tests, Golden.Config.Tests
      PlayMode/             Golden.Runtime.Tests
    DevTools/Scenarios/     scenario JSON files (docs/specs/11-playground.md)
    Input/                  the Input Actions asset
    UI/                     UI Toolkit documents and style sheets
    Prefabs/
    Art/                    Placeholder/ primitive materials; Models/<Model>/ one FBX and its Materials per model
    Audio/
    Settings/               URP and quality assets
```

1. Tests mirror the source tree: `Tests/EditMode/Core/Hair/` tests `Scripts/Core/Hair/`.
2. Each folder under `Scripts/` is one assembly with one `.asmdef`. A new assembly needs a spec change to `docs/standards/game-architecture.md` section 1.
