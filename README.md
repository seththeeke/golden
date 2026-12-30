# Golden

Status: Phase 0 not started, 2026-12-30.

Golden: a first-person incremental game for Windows on Steam about cleaning a house buried in golden retriever hair, built in Unity 6 with C#. The product brief is `docs/brief.md`; the build plan is `docs/specs/README.md`.

## Quick Start

1. Set up this Mac: `docs/runbooks/dev-machine-setup.md` (Unity CLI, Unity Hub, Unity `6000.7.1f1` with Windows build support, VS Code with the Unity extension, Git LFS, Node.js).
2. `npm run setup` activates the git hooks. `npm run check` passes.
3. Approve the Phase 0 and Phase 1 specs in `docs/specs/`.
4. Say to the agent: "Build the next leg." It runs `docs/playbooks/execute-a-leg.md`, starting with `FND-1`.
5. After `FND-1`, open the project: Unity Hub > Add > Add project from disk > `game/`.

## How the Game Is Built

1. A pure C# simulation (`Golden.Core`) holds every rule: hair zones, collection, container, economy, purchases, saves. It is unit tested with no scene.
2. A thin Unity shell turns input into simulation calls; presentation components draw simulation state. Art and audio are skins on top.
3. `Playground.unity`, a graybox room, is the permanent test bed for every mechanic. The production house is a later level on the same systems.

`docs/standards/game-architecture.md` holds the details.

## Commands

| Command | Does |
|---|---|
| `npm run setup` | Activates the git hooks |
| `npm run check` | Writing check and directory lock |
| `npm run test:scripts` | Tests for the repo scripts |
| `node scripts/unity.mjs verify` | Every Unity gate in batch mode (from `FND-3`) |

## Working With Agents

`AGENTS.md` is the one set of agent rules. Claude Code reads it through `CLAUDE.md`, with skills in `.claude/skills/` and review subagents in `.claude/agents/`.
