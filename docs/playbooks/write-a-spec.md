# Playbook: Write a Spec

Status: Playbook.

## Steps

1. Read `docs/brief.md` with its Clarifications, `docs/specs/README.md`, every spec this one depends on, and `docs/standards/game-architecture.md`.
2. List what the brief and existing specs leave open for this system. Ask the owner every product decision (feel, what the player sees and hears, controls, numbers the player notices, copy) in one batch before writing. Technical decisions come from the standards.
3. Record answers that bind more than this spec in the brief's Clarifications appendix.
4. Write `docs/specs/<NN>-<name>.md` from `docs/templates/spec.md` (`docs/standards/specs-and-legs.md` section 1): exact names, paths, signatures, values, rules and tests; no options, reasons or questions.
5. Fill Dependencies with every type and member used from earlier legs, copied with its exact signature, so a leg builds from this spec alone.
6. Put every rule into `Golden.Core` and every balance value into configuration. Unity Components name what each component reads and writes, and nothing else.
7. Name the playground additions: zones, stations, developer commands.
8. Each new outside dependency gets a platform service (`docs/playbooks/add-a-platform-service.md`).
9. Write each leg as a prompt with Requires, Build, Tests, Done when and Playground check, simulation legs first.
10. Add the spec and its legs to `docs/specs/README.md` in execution order.
11. Run `npm run check` and fix every finding.
12. Show the owner the spec. On approval, set `Status: Approved, <date>` and commit `[docs] - <Spec title> spec`.

## Changing an Approved Spec

1. A change the owner asks for, or one a leg's implementation forces, edits the spec body to state the new design.
2. The change lands in the same commit as the code it describes, or before it when it changes scope.
