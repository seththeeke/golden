# Testing

Status: Standard, 2026-12-30.

Every system has unit, functional and integration tests. Unity Test Framework runs the first two tiers; the third runs a built player.

## 1. The Three Tiers

| Tier | Scope | Runs on | Carries |
|---|---|---|---|
| Unit | One system, definition, calculation or validator in `Golden.Core` or `Golden.Config`. No scene, no frame loop, no file system outside a temp directory | Unity Test Framework EditMode, assemblies `Golden.Core.Tests` and `Golden.Config.Tests` | The 90% per-file coverage gate |
| Functional | Real shell and simulation together in `Playground.unity`: input actions driven by the Input System test fixture, real physics, real raycasts, real HUD bindings | Unity Test Framework PlayMode, assembly `Golden.Runtime.Tests` | One test per mechanic, plus the Phase 1 loop test |
| Integration | A built player end to end | `node scripts/unity.mjs smoke` launches the development player with `-scenario <name> -quit-on-complete` and reads its exit code and log | The player boots, loads the playground, runs a scripted scenario, saves and reloads |

## 2. Conventions

1. Test classes are named `<Subject>Tests` and live in the folder that mirrors the subject.
2. Test names state the rule: `Collect_NeverExceedsRemainingContainerCapacity`.
3. Unit tests build definitions in code through `TestDefinitions`, a builder with valid defaults, so each test states only the values it cares about.
4. Time and randomness are injected: `Tick(deltaSeconds)`, `FixedClock`, `SeededRandom`. Tests never wait on real time.
5. PlayMode tests advance with `yield return null` or a fixed number of frames at a fixed delta, never with wall-clock waits.
6. Every implementation of a service interface passes that interface's shared contract suite (`docs/standards/platform-services.md` section 1).
7. Configuration assets are tested by running `ConfigValidator` over every committed asset.
8. Save files have golden fixtures: one committed JSON file per schema version in `Tests/EditMode/Fixtures/Saves/`. A migration test loads each and checks the migrated result.

## 3. Scenarios

A scenario is a scripted sequence of steps (`click 20`, `interact garbage-bin`, `buy handheld-vacuum`). Scenarios live as JSON in `game/Assets/DevTools/Scenarios/` (`docs/specs/11-playground.md`) and run in all three tiers: directly against `GameSession` in EditMode, through the shell in PlayMode, and in a built player for the smoke test. The Phase 1 acceptance criteria are one scenario, `phase1-loop`.

## 4. Manual Playtest

Each leg that changes how the game plays lists playground steps in its prompt's Playground check. The owner plays them before the next leg starts. Findings become spec changes or backlog items.
