# Platform Services

Status: Standard, 2026-12-30.

The game is single-player and offline first. Anything outside the simulation (the file system, Steam identity, achievements, cloud saves, leaderboards, the overlay) is a platform service: an interface in `Golden.Core` with an offline implementation and a fake. The game is fully playable with no Steam client and no network.

## 1. Principles

1. Every service interface lives in `Golden.Core/Services/` and includes `ServiceStatus Status { get; }` reporting whether the implementation is available and why not.
2. Each service has three implementations:

   | Implementation | Used by | Lives in |
   |---|---|---|
   | Platform | Release builds on Steam | `Golden.Steam` |
   | Offline | The Editor, development builds, and release builds when Steam is absent | `Golden.Runtime` |
   | Fake | EditMode and PlayMode tests, scenarios and developer tools; deterministic, records what it was asked to do | `Golden.Core`, folder `Services/Fakes/` |

3. `GameRoot` is the only place that chooses an implementation. When the platform implementation reports itself unavailable, `GameRoot` uses the offline one and logs the reason once.
4. Gameplay systems call services through their interfaces only, and never block on them. A service failure never loses local progress.
5. Every implementation of an interface passes that interface's shared contract suite.

## 2. Services

| Service | Interface | Offline implementation | Fake | Introduced by |
|---|---|---|---|---|
| Save storage | `ISaveStorage` | `FileSaveStorage` in `Application.persistentDataPath` | `InMemorySaveStorage` | `docs/specs/09-persistence.md` |
| Wall clock | `IClock` | `SystemClock` (UTC) | `FixedClock` | `docs/specs/01-architecture-and-data-model.md` |
| Randomness | `IRandom` | `SeededRandom` | `SeededRandom` with a fixed seed | `docs/specs/01-architecture-and-data-model.md` |
| Player identity | `IPlayerIdentity` | Local profile name | Fixed identity | Phase 7 |
| Achievements | `IAchievements` | Records unlocks in the save | Recording | Phase 7 |
| Cloud saves | `ICloudSave` | No-op, reports unavailable | Recording | Phase 7 |
| Leaderboards | `ILeaderboards` | Local best times in the save | Recording | Phase 7 |

## 3. Selection

1. `GameRoot` reads `Platform` from the launch arguments (`-platform offline`, `-platform steam`) and defaults to `steam` in release builds and `offline` everywhere else.
2. The developer tools show the implementation chosen for each service and its status.
