# Playbook: Review Code

Status: Playbook. Used by the `code-reviewer` agent and by any agent asked to review a change. Reviews only; edits nothing.

## 1. Scope

Review the change the caller names: a pull request, a branch (`git diff origin/main...HEAD`), or uncommitted work (`git diff`). Read the spec and leg the change implements.

## 2. The Bar

1. Approve by default: a change that is correct, passes its gates and follows the standards is approved, even when written differently than the reviewer would.
2. At most three blocking comments, the most important first. Name any further problems in one line.
3. No nits. Taste in naming and formatting an analyzer does not enforce are optional one-line suggestions at most.
4. On a later round, check whether the earlier blocking comments were fixed, and look for new problems only in what changed since.

## 3. Blocking

1. Gates: compile, EditMode, coverage, PlayMode or build fails, or a gated file is under 90% coverage.
2. Correctness: a bug, an unhandled case (zero capacity, empty container, a missing id), state that changes without its event, a test that passes without testing the change.
3. Architecture: a gameplay rule outside `Golden.Core`; a balance literal in code; Presentation code changing state; a MonoBehaviour holding state a save needs; `Golden.Core` reading time, randomness or files directly; a `Find` call; a service constructed outside `GameRoot`.
4. Persistence: a new piece of `GameState` without a save field, a schema version bump and a migration test.
5. Scope: the change does something its leg does not say, or leaves out what the leg says, including its playground affordance.
6. Docs: the spec no longer states what the code does.

## 4. Smells to Name

Blocking only when they cause a blocking problem: duplicated logic a shared helper already holds; dead code; per-frame allocations in `Update`; swallowed exceptions; tests that assert on implementation details; a package added for something a few lines do.

## 5. Writing a Comment

Point at the line (`path:line`). Say what is wrong, why it matters, and what fixes it. End the review with one verdict: approve, or request changes with the blocking list.
