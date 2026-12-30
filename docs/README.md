# Docs

Status: Index, 2026-12-30.

Everything an agent or a developer needs to work in this repository. Agent files (`CLAUDE.md`, `.claude/`) point here and hold no rules of their own.

## Project

| File | Holds |
|---|---|
| `brief.md` | What is being built, and the binding Clarifications appendix |
| `initial-spec.md` | The owner's original design document; source material for the brief and specs |
| `specs/README.md` | Every spec, the phases, and the execution order of their legs |
| `specs/<NN>-<name>.md` | One spec per system |

## Standards

| Standard | Covers |
|---|---|
| `standards/game-architecture.md` | Layers and assemblies, the simulation model, the shell, configuration, the playground, skins |
| `standards/platform-services.md` | Steam and other outside dependencies behind interfaces with offline implementations |
| `standards/enforcement.md` | Rules over judgment, and the matrix of what enforces each rule |
| `standards/repository-layout.md` | Top-level directories, the directory lock, the Unity project layout |
| `standards/definition-of-done.md` | The gates every change passes |
| `standards/testing.md` | EditMode, PlayMode and player tiers; scenarios; playtests |
| `standards/coding-conventions.md` | C# style, simulation code, Unity code, logging |
| `standards/writing.md` | Declarative docs and the enforced phrases |
| `standards/specs-and-legs.md` | Spec structure, legs, project phases |
| `standards/git-workflow.md` | Commits, branches, Git LFS, pushing |

## Playbooks

Step-by-step procedures. `AGENTS.md` section 3 maps requests to them.

`playbooks/write-a-spec.md`, `playbooks/execute-a-leg.md`, `playbooks/add-a-platform-service.md`, `playbooks/log-backlog-item.md`, `playbooks/review-code.md`, `playbooks/review-playtest.md`.

## Runbooks

Manual steps for the owner, with the commands an agent can run for them.

`runbooks/dev-machine-setup.md`.

## Templates

`templates/spec.md`, `templates/runbook.md`.
