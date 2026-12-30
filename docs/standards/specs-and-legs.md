# Specs and Legs

Status: Standard, 2026-12-30.

## 1. Specs

1. Every system starts as a spec in `docs/specs/<NN>-<name>.md`, written from `docs/templates/spec.md` with `docs/playbooks/write-a-spec.md`.
2. A spec is a build instruction. It states exactly what is built: names, file paths, type signatures, values, rules, tests and the done condition. It holds no options, no reasons, no questions and no history.
3. A spec is self-contained. An agent builds any of its legs from that spec, `AGENTS.md` and the standards, with no other conversation or document. When a spec uses a type or member another spec built, its Dependencies section lists the leg that built it and the exact signature used.
4. Sections, in order: summary, 1 Dependencies, 2 Scope, 3 Rules, 4 Types, 5 Configuration, 6 Unity Components, 7 Playground, 8 Tests, 9 Legs, Appendix: Implementation Progress. A section that does not apply holds the single word `None.`
5. Product questions go to the owner before a spec is written. Answers bind as statements in the brief's Clarifications and in the spec body. Spec prose never contains a question mark; `npm run check` fails on one.
6. Player-facing text is written in code spans (`Container is empty`), so it is exact and never mistaken for prose.
7. Do not re-decide what a spec or the brief states. When a task conflicts with a spec, propose the spec change and wait for approval before code. When a spec is silent on a product decision, ask. Technical choices a spec leaves open come from the standards.
8. When implementation changes a decision, the spec changes in the same commit.
9. `docs/specs/README.md` lists every spec, its phase, and the execution order of all legs across specs.

## 2. Legs

1. A leg is one functional commit: it compiles, passes every gate, and leaves the playground playable. Legs land in order, and each can be reverted on its own.
2. Each leg has an id, `<PREFIX>-<n>`, where the prefix names its spec (`FND-1`, `COL-3`).
3. Each leg in a spec's Legs section is a prompt with five parts:

   | Part | States |
   |---|---|
   | Requires | The legs that must be committed first |
   | Build | Every file created or changed, with what it holds, by spec section |
   | Tests | Every test class and the cases it holds, by tier |
   | Done when | The gates and observable results that end the leg |
   | Playground check | What the owner does in the playground to see the leg, or `None.` |

4. Simulation legs come before the shell legs that use them, so every rule is unit tested before it is playable.

## 3. Phases

| Phase | Work | Exit criteria |
|---|---|---|
| 0. Foundation | Tooling installed, Unity project, assemblies, gates, an empty playground with first-person movement | `docs/specs/00-foundation.md` acceptance |
| 1. Playground loop | The data model and every core mechanic in the graybox playground: collect, contain, deposit, earn, buy, upgrade, save | The `phase1-loop` scenario passes in all three tiers and the owner signs off on a playtest |
| 2. Progression systems | Every equipment tier and behavior, container tiers, the upgrade economy, rooms and unlocks, timers, the dog's state model, menus and settings, all in the playground | All progression is configurable and playable in a multi-room playground |
| 3. House environment | The production house as a graybox, then with furniture and hair variation | The house is progressively cleanable along the intended path |
| 4. Golden retriever | Character model, rig, animation, appearance points | The dog appears and changes with progress |
| 5. Final boss | The Ultimate Shedder encounter | The encounter completes with normal endgame equipment |
| 6. Presentation and polish | Final art, effects, audio, UI styling, performance, Unity CI | The game feels complete at 60 FPS on the target PC |
| 7. Steam | Steam implementations of every platform service, packaging | The game runs through Steam with its advertised features |
| 8. Balance and release | Full campaign tuning, QA, store assets | A first campaign takes 90 to 120 minutes |
