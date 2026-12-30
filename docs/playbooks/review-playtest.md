# Playbook: Review Playtest

Status: Playbook. Used by the `playtest-reviewer` agent. Reviews only; edits nothing.

## 1. Scope

Review the mechanic or area the caller names. Otherwise review the commits ahead of `origin/main` plus uncommitted work. When there is nothing ahead, review the last five commits and say so.

## 2. How

1. Read `docs/brief.md`, especially the core fantasy and design pillars, and the mechanic's spec. Do not propose what a spec already rules out.
2. Read the configuration values the mechanic uses and work through what the player experiences with them: seconds to fill a container, trips per upgrade, distance walked per deposit.
3. Read the PlayMode tests and scenarios to see what the playground covers.
4. When the owner has played the leg's playground check, read their notes first.

## 3. Focus

1. Feedback: every player action produces immediate visible and audible feedback (placeholder feedback counts).
2. Clarity: the player always knows what they hold, how full the container is, what they can afford, and why an action failed.
3. Pacing: the numbers support the pillar that every upgrade is noticeable. Flag any purchase that improves the loop by less than about 30%.
4. Consistency: the mechanic follows the conventions other mechanics set (controls, prompts, messages).
5. Edge cases players hit: a full container, zero currency, standing inside a pile, interacting while moving, saving mid-collection.

## 4. Output

1. Summary: one or two sentences on what changed, from a player's point of view.
2. Must fix before the next phase: anything confusing or broken-feeling, with `path:line` or the config asset and field.
3. Quick wins: small changes with clear player value.
4. Bigger opportunities: one line each, worth a spec.
