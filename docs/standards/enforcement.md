# Enforcement: Rules Over Judgment

Status: Standard, 2026-12-30.

The codebase sets the rules and AI works inside them. A rule a tool can check is checked by a tool. Prose rules exist only for what no tool can decide.

## 1. Principles

1. Machine checks first. Every rule that the compiler, an analyzer, an assembly reference, a coverage gate, a test or a script can decide is enforced by that tool, and the check fails the gate.
2. Gates do not move. When a gate fails, the code changes. Changing a threshold, an analyzer severity, a coverage filter, an assembly reference that crosses a layer, or a check script needs the owner's approval in the same session and lands in its own commit with the reason in the message.
3. Scripts over procedure. A multi-step operation that repeats becomes a script in `scripts/` or an Editor menu command, and the playbook calls it. Agents run scripts; they do not re-derive the steps.
4. Rules are tested. Every check script has tests in `scripts/tests/`, and every custom analyzer or validator has tests, so a weakened rule fails a gate.

## 2. Enforcement Matrix

| Rule | Enforced by | Runs in |
|---|---|---|
| Only configured top-level directories exist; each package has a `README.md` | `scripts/check-layout.mjs` | `npm run check` |
| The Unity editor version is pinned; compiler warnings are errors | `scripts/check-layout.mjs` checks `ProjectSettings/ProjectVersion.txt` and `-warnaserror+` in `Assets/Scripts/Core/csc.rsp`; `ArchitectureTests` checks the `csc.rsp` beside every other `.asmdef` | `npm run check` |
| No emojis in any text file | `scripts/check-docs.mjs` | `npm run check` |
| Declarative writing: banned phrases, no em or en dash | `scripts/check-docs.mjs` with `scripts/doc-style.json` | `npm run check` |
| Layer boundaries of `docs/standards/game-architecture.md` section 1 | Assembly definition references; `Golden.Core` has `noEngineReferences: true` | `compile` |
| Code style and analyzer rules | Roslyn analyzers with severities in `game/.editorconfig`, compiled as warnings, which `-warnaserror+` makes errors | `compile` |
| No `UnityEngine.Time`, `UnityEngine.Random`, `DateTime.Now` or `System.IO` in `Golden.Core` | `noEngineReferences`, plus a banned-API analyzer list (`BannedSymbols.txt`) | `compile` |
| Configuration assets are valid | `ConfigValidator` run over every committed asset by an EditMode test | `test:edit` |
| Unit coverage of 90% or more per file in gated assemblies | Unity Code Coverage report checked by `scripts/unity.mjs coverage` | `coverage` |
| Every mechanic plays in the playground | A PlayMode test per mechanic in `Golden.Runtime.Tests` loading `Playground.unity` | `test:play` |
| The player builds | `scripts/unity.mjs build` | `build` |

## 3. Where the Checks Run

| Point | Command |
|---|---|
| Pre-commit hook (`.githooks/pre-commit`, activated by `npm run setup`) | `npm run check` |
| GitHub Actions (`.github/workflows/ci.yml`), every pull request and push to `main` | `npm run check`, `npm run test:scripts` |
| Every leg, on the developer machine | `node scripts/unity.mjs verify` (compile, EditMode with coverage, PlayMode, build) |

Unity gates run locally through the Unity CLI because Unity in GitHub Actions needs a license activation. The Unity CI spec in Phase 6 moves them into GitHub Actions with `unity ci init`.
