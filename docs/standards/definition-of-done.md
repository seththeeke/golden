# Definition of Done

Status: Standard, 2026-12-30.

## 1. The Gates

A task that touches `game/` is done only when all of these have run in this session, after the last change, and passed:

| Gate | Command | Passes when |
|---|---|---|
| 1. Compile | `node scripts/unity.mjs compile` | Every assembly compiles with zero warnings (warnings are errors) |
| 2. Unit tests with coverage | `node scripts/unity.mjs test:edit` then `coverage` | Every EditMode test passes; every file in `Golden.Core` and `Golden.Config` has 90% or more line coverage |
| 3. Functional tests | `node scripts/unity.mjs test:play` | Every PlayMode test passes in the playground |
| 4. Player build | `node scripts/unity.mjs build` | A development player for the host platform builds with no errors |

`node scripts/unity.mjs verify` runs all four in order. Every change also passes `npm run check` at the repository root.

1. Coverage is gated on the simulation and configuration assemblies, where the rules live. Shell, presentation and developer-tool code is covered by PlayMode tests and not gated per file, because MonoBehaviour code needs a running scene.
2. The gates run through the Unity CLI (`unity test`, `unity build`), which refuses a project the Editor has open. When the owner has it open, `compile` runs as `unity recompile` against that Editor, the owner runs the test suites from Window > General > Test Runner and reports the counts, and the report says so.

## 2. Reporting

1. A gate counts only when it ran in this session after the final change.
2. When a gate cannot run (Unity is not installed yet, the Editor is open), the task is partial, and the report names the gate that did not run.
3. The report states each gate's result with its numbers: test counts, the lowest per-file coverage, the build time.
4. A leg that changes gameplay ends with the playground steps from its spec for the owner to play.

## 3. What Never Happens

1. A threshold is lowered.
2. A file or assembly is excluded from coverage.
3. An analyzer rule is disabled or downgraded, or a warning is suppressed with `#pragma warning disable` or `[SuppressMessage]`.
4. A test is skipped, deleted, marked `[Ignore]` or loosened to make a gate pass.
5. A check script is edited to let something through.
6. An assembly reference is added that crosses a layer boundary.

Each of these needs the owner's explicit approval in this session and its own commit, with the reason in the message.

## 4. Done for a Leg

A leg is done when the gates pass, the spec reflects what was built (including any decision that changed), its progress appendix records the leg, and the leg is committed (`docs/standards/specs-and-legs.md`).
