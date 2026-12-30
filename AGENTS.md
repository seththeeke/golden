# Agent Instructions

These instructions bind every AI coding agent working in this repository. Claude Code loads them through `CLAUDE.md`; other agents read this file directly. This file governs how work is done. What gets built lives in `docs/brief.md` and `docs/specs/`.

## 1. Read First

| Order | File | Holds |
|---|---|---|
| 1 | `blueprint.config.json` | Project name, repository, packages |
| 2 | `docs/brief.md` | The product brief and its binding Clarifications appendix |
| 3 | `docs/specs/README.md` | Every spec, the phases, and the order legs run in |
| 4 | `docs/standards/game-architecture.md` | The layers, the assemblies, and the playground rule |
| 5 | `game/README.md` when it exists | The Unity package's layout, rules and commands |
| 6 | The standards in `docs/standards/` that the task touches | The rules below, in full |
| 7 | `agent-lessons.md` | Problems earlier agents hit, and the practice that replaces each |

`docs/initial-spec.md` is the owner's original design document. It is source material. Where the brief or a spec states something different, the brief and the spec win.

## 2. Binding Rules

1. Rules over judgment. The C# compiler with warnings as errors, analyzers, assembly references, coverage gates, test runs and the scripts in `scripts/` decide before any agent does. When a gate fails, change the code, not the gate. Never lower a threshold, suppress a warning, exclude a file from coverage or loosen an assembly reference without the owner's approval in this session. `docs/standards/enforcement.md`
2. Foundation first. Gameplay rules live in the pure C# simulation (`Golden.Core`), independent of scenes, meshes, art and audio. Visuals and sound read simulation state and events and never change them. `docs/standards/game-architecture.md`
3. The playground is permanent. Every mechanic is playable and testable in the playground scene before it appears in the production house, and stays playable there. `docs/standards/game-architecture.md` section 5
4. Configuration, not constants. Balance values (rates, costs, capacities, speeds, thresholds) live in configuration assets, never as literals in gameplay code.
5. Directory lock. Code goes only into the packages listed in `blueprint.config.json`, following each package's `README.md`. A new top-level directory, package or assembly needs a committed spec change first. `docs/standards/repository-layout.md`
6. Definition of done. After the last change, in this run: the project compiles with zero warnings, EditMode tests pass with every gated file at 90% or more coverage, PlayMode tests pass, and the player build succeeds. A gate that cannot run makes the task partial, and the report names the gate. `docs/standards/definition-of-done.md`
7. Three test tiers. Unit tests (EditMode) exercise the simulation with no scene. Functional tests (PlayMode) run the playground scene. Integration tests run a built player. `docs/standards/testing.md`
8. Platform services behind interfaces. Steam, file storage and any other outside dependency sit behind an interface with an offline implementation and a fake. The game runs fully with no Steam client. `docs/standards/platform-services.md`
9. Specs decide. Do not re-decide what a spec or the brief states. When a task conflicts with a spec, propose the spec change first. When a spec is silent on a product decision, ask the owner. Technical defaults come from the standards. `docs/standards/specs-and-legs.md`
10. Legs. Specs break work into legs. Each leg is one commit that leaves every gate green and the playground playable. `docs/standards/specs-and-legs.md`
11. Declarative writing. Docs state what the game does, not the options behind it. No emojis anywhere. `npm run check` enforces the mechanical part. `docs/standards/writing.md`
12. Commits. Commit only when asked or when executing a leg, in the form `[<type>] - <LEG-ID>: <message>`. Never commit secrets or Unity's generated folders. `docs/standards/git-workflow.md`
13. The owner is new to Unity, Blender and Steam. When a step needs the Unity Editor, an install, an account or a console, give the exact clicks or commands, and put steps that repeat into a runbook in `docs/runbooks/`.
14. Lessons. Read `agent-lessons.md` before the first Unity command of a session. When a run loses time to a problem the file does not cover, append a lesson in its three-part structure (Problem Statement, Why it was bad, What to do instead) in the same commit as the work.

## 3. Procedures

When a request matches a row, follow that playbook step by step.

| Request | Playbook |
|---|---|
| Write or change a spec | `docs/playbooks/write-a-spec.md` |
| Build the next leg | `docs/playbooks/execute-a-leg.md` |
| Add a platform service (Steam, cloud saves, achievements) | `docs/playbooks/add-a-platform-service.md` |
| Record work for later | `docs/playbooks/log-backlog-item.md` |
| Review a change | `docs/playbooks/review-code.md`, `docs/playbooks/review-playtest.md` |

Manual steps that only the owner can do (installs, accounts, payments, Editor clicks) live in `docs/runbooks/`. An agent walks the owner through them and runs the parts that need no human.

## 4. Commands

| Command | Does |
|---|---|
| `npm run setup` | Activates the git hooks |
| `npm run check` | Writing check and directory lock |
| `npm run test:scripts` | Tests for the repo scripts, with coverage |
| `node scripts/unity.mjs <gate>` | Unity gates in batch mode: `compile`, `test:edit`, `test:play`, `coverage`, `build`, `smoke`, `verify` (added by `FND-3`; `smoke` by `PG-3`) |
