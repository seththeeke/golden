# Git Workflow

Status: Standard, 2026-12-30.

## 1. Commits

1. Commit only when the owner asks or when executing a leg. One leg per commit.
2. Message format: `[<type>] - <LEG-ID>: <message>`, where type is `feat`, `bugfix`, `docs` or `chore`. Work outside a leg drops the leg id: `[chore] - Pin Unity 6 LTS`.
3. The message body, when needed, says why in plain sentences.
4. Never commit secrets, `steam_appid.txt`, Unity's generated folders, build output or IDE project files.
5. Every `.meta` file Unity creates is committed with its asset. A missing or orphaned `.meta` file breaks references for everyone else.
6. `npm run setup` sets `core.hooksPath` to `.githooks`, so the pre-commit checks run on every commit.

## 2. Branches

1. `main` is the integration branch.
2. The owner, and an agent working with the owner in a session, may commit to `main` directly.
3. An agent running unattended works on a branch named `<agent>/<topic>`, opens a pull request, and never merges it.
4. Scenes and prefabs merge poorly even as text. One branch at a time changes a given scene.

## 3. Large Files

1. Git LFS stores binary assets by extension, per `.gitattributes` (`docs/runbooks/dev-machine-setup.md` section 4).
2. A binary over 100 MB never enters the repository, in LFS or in git.

## 4. Pushing

1. A push needs the owner's go-ahead in the session.
2. Several committed legs may be pushed together.
