# Playbook: Execute a Leg

Status: Playbook.

## Steps

1. Find the leg: the next leg in `docs/specs/README.md` section 2 with no entry in its spec's progress appendix, or the leg the owner names. Its spec is `Approved`, and every leg on its Requires line is committed.
2. Read the leg's prompt (Requires, Build, Tests, Done when, Playground check), every section of its spec that the prompt names, the spec's Dependencies table, `game/README.md`, and the standards it touches. These are the whole context; nothing else is needed.
3. Check the working tree: `git status` is clean, or holds only this leg's work. The previous leg is committed.
4. Build exactly the files the leg's Build part names, with the types, members and rules its spec states, and the tests its Tests part names. Simulation rules go in `Golden.Core` with EditMode tests first; the shell and presentation follow.
5. When the leg needs Editor work that is not scriptable (placing objects in a scene, assigning references in the Inspector), prefer an Editor script under `Assets/Editor/` that does it reproducibly. When a human must click, write the exact steps for the owner and wait.
6. Run the gates (`docs/standards/definition-of-done.md`): `node scripts/unity.mjs verify`.
7. Fix until every gate passes. A failing gate changes the code, never the gate.
8. Update the spec: any decision the work changed goes into the body, and the leg gets a dated entry in `Appendix: Implementation Progress` with what was built and anything measured.
9. Run `npm run check`.
10. Commit: `[feat] - <LEG-ID>: <what the leg adds>`. Push only when the owner asks.
11. Report: what changed, each gate's result with numbers, the leg's Playground check for the owner to play, and the next leg.

## When Something Does Not Fit

1. The leg cannot be built as the spec states: stop, describe the conflict, and propose the spec change.
2. The leg is larger than one reviewable commit: propose splitting it into new leg prompts.
3. A gate cannot run on this machine: finish what can run, and report the leg as partial with the gate named.
