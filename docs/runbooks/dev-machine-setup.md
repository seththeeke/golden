# Runbook: Developer Machine Setup

Status: Runbook. Owner only, once per machine, before `FND-1`. Written for an Apple silicon Mac with Homebrew, VS Code and the GitHub CLI already installed.

This installs everything Phase 0 and Phase 1 need: the Unity CLI, Unity Hub, the editor with its build modules, a C# editor, Git LFS and Node.js. Blender and Steam come later (section 8) and are not needed for the playground.

## 1. Unity Account and License

1. Create a Unity ID at `https://id.unity.com` (free).
2. Unity Personal is free while total revenue and funding stay under the limit Unity publishes on its plans page. It is the license this project uses until that changes.

## 2. Unity Hub

1. Download Unity Hub from `https://unity.com/download`, drag it into Applications, open it and sign in.
2. Activate the license: Unity Hub > Settings > Licenses > Add > Get a free personal license.

## 3. Unity CLI

The Unity CLI installs editors and modules, creates projects, runs tests and builds in batch mode, and drives a running Editor. Agents use it for every Unity operation it covers.

1. Install: `curl -fsSL https://unity.com/install.sh | bash`. The installer puts `unity` in `~/.unity/bin` and adds it to `PATH` in `~/.zshrc`. Open a new terminal.
2. Update to the newest release: `unity self-update`.
3. Sign in: `unity auth login`. macOS asks once whether `unity` may use the login keychain; choose Always Allow.
4. Check: `unity --version`, `unity auth status`, `unity license` (shows Unity Personal).

## 4. Editor and Modules

The project pins Unity `6000.7.1f1` (LTS).

1. Install the editor: `unity install 6000.7.1f1` (or Unity Hub > Installs > Install Editor).
2. Accept the Unity Editor Software Terms: `unity terms accept 6000.7.1f1`. It shows the terms and asks for confirmation. Batch-mode tests and builds need this.
3. Install the Windows build module, which the Steam release needs: `unity install-modules --editor-version 6000.7.1f1 --module windows-mono`. Mac builds are part of the editor itself.
4. Check: `unity install-modules --editor-version 6000.7.1f1 --list` shows `windows-mono` as Installed, and `unity terms status` shows `accepted`.

## 5. C# Editor (VS Code)

1. Install the .NET SDK, which the C# extension needs: `brew install --cask dotnet-sdk`. The package installer asks for the Mac password, so run it in a terminal, not through an agent. Check: `dotnet --version`.
2. Install the VS Code extension "Unity" by Microsoft: `code --install-extension visualstudiotoolsforunity.vstuc`. It brings "C#" and "C# Dev Kit" with it.
3. After `FND-1` creates the project: in the Unity Editor, Unity > Settings > External Tools > External Script Editor > Visual Studio Code.

## 6. Git LFS

1. `brew install git-lfs`, then `git lfs install`.
2. This repository sets `core.hooksPath` to `.githooks`, so `git lfs install` writes its `pre-push`, `post-checkout`, `post-commit` and `post-merge` hooks there. They are committed with the repository.
3. Check: `git lfs version`.

## 7. Node.js and Repo Hooks

1. Check: `node --version` prints `v22` or later. When it does not, `brew install node@22`.
2. At the repository root: `npm run setup`, then `npm run check` and `npm run test:scripts`. All pass.

## 8. Verify

| Check | Command | Expect |
|---|---|---|
| Unity CLI | `unity --version` and `unity self-update --check` | Newest version, no update pending |
| Sign-in | `unity auth status` | Signed in |
| License | `unity license` | Unity Personal |
| Editor | `unity editors --installed` | `6000.7.1f1` with a location |
| Terms | `unity terms status` | `accepted` for `6000.7.1f1` |
| Windows module | `unity install-modules --editor-version 6000.7.1f1 --list` | `windows-mono` Installed |
| CLI health | `unity doctor` | No `fail` checks |
| .NET | `dotnet --version` | A version number |
| Git LFS | `git lfs version` | A version number |
| Repo checks | `npm run check` | `check-docs: ok`, `check-layout: ok` |

## 9. Later Phases

| Tool | Needed from | Runbook |
|---|---|---|
| Blender | Phase 3 (hair pile meshes) and Phase 4 (the dog) | `docs/runbooks/blender-setup.md`, written by the first spec that needs it |
| A Windows PC or a Windows virtual machine | Phase 6, to test Windows release builds | Written by the Phase 6 build spec |
| Steamworks partner account and app | Phase 7 | `docs/runbooks/steamworks.md`, written by the Steam spec |

## Notes

1. `unity test` and `unity build` refuse a project the Editor has open. With the Editor open, agents use `unity recompile` and `unity command` against it, and the owner runs tests from Window > General > Test Runner.
2. The first time Unity opens the project it imports every asset and builds `game/Library/`. This takes minutes once and seconds after.
3. `unity doctor` reporting `DOCTOR_CHECK_AUTH_KEYCHAIN_DENIED` means the keychain prompt from section 3 step 3 was denied or not yet answered. Run `unity auth status` in a terminal and allow access.
4. The Web Build Support module is not used by this project. Remove it to reclaim about 7 GB: `unity install-modules --editor-version 6000.7.1f1 --list` names it `webgl`; remove it in Unity Hub > Installs > the editor's gear > Add or remove modules.

## Appendix: This Machine

| Date | State |
|---|---|
| 2026-12-30 | Unity CLI 1.4.0 (current), signed in, Unity Personal active. Editor `6000.7.1f1` installed with Mac support and Web Build Support, terms accepted, `windows-mono` installed. .NET SDK 11.0.101. Git LFS 3.8.1 installed and initialized. VS Code Unity, C# and C# Dev Kit extensions installed. Node.js 23.11. `unity doctor` warns `DOCTOR_CHECK_AUTH_KEYCHAIN_DENIED` when run from the agent's shell while `unity auth status` reports signed in. |
