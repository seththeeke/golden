@AGENTS.md

# Claude Code

Everything in `AGENTS.md` applies. This section lists only what is specific to Claude Code.

1. Skills in `.claude/skills/` are entry points to the playbooks in `docs/playbooks/`. Each skill names its playbook; read the playbook and follow it. The skill holds no rules of its own.
2. Subagents in `.claude/agents/` (`code-reviewer`, `playtest-reviewer`) run the review playbooks with read-only tools.
3. Use the Unity CLI (`~/.unity/bin/unity`) for every Unity operation it covers: installs, project creation, tests, builds, recompiles, and driving the open Editor. Load the `unity:unity-cli` skill before the first `unity` command in a session.
4. Before changing a scene, prefab or asset, run `unity status --project-path game`. With a ready Editor, change it through `unity command`; never hand-edit Unity YAML while an Editor is reachable.
5. `unity test` and `unity build` refuse a project the Editor has open. Never close the owner's Editor to make room: use `unity recompile` against it, and ask the owner to run tests from the Test Runner window.
