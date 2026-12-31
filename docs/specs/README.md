# Specs

Status: Index, 2026-12-30. Phases 0 and 1 are specified in Draft; later phases are planned rows, written when Phase 1 is signed off. Each leg is a self-contained build prompt (`docs/standards/specs-and-legs.md` section 2): build the next leg in this order from its spec alone.

## 1. Specs

| Spec | Prefix | Phase | Contents | Status |
|---|---|---|---|---|
| `00-foundation.md` | `FND` | 0 | Unity project, packages, assemblies, analyzers, gate runner, empty playground room | Approved |
| `01-architecture-and-data-model.md` | `ARC` | 0 | Ids, definitions, `GameState`, `GameSession`, events, stats, config assets, `GameRoot` | Approved |
| `02-player-controller.md` | `PLR` | 0 | Input actions, walk, sprint, jump, look, pause | Approved |
| `03-interaction.md` | `INT` | 1 | Focus ray, prompts, press to interact | Draft |
| `04-hair-world.md` | `HAIR` | 1 | Hair zones, rooms, removal, cleanliness, authoring, placeholder piles | Draft |
| `05-collection-and-equipment.md` | `COL` | 1 | Loadout, click and hold tools, targeted and area collection, four tools, placeholder effects | Draft |
| `06-container.md` | `CTR` | 1 | Capacity, warnings, held container | Draft |
| `07-economy-and-disposal.md` | `ECO` | 1 | Wallet, deposit, payout with carry, garbage bin | Draft |
| `08-pantry-and-upgrades.md` | `UPG` | 1 | Catalog, purchases, stat upgrades, pantry panel | Draft |
| `09-persistence.md` | `SAVE` | 1 | Save schema v1, atomic storage, backup, migration, autosave | Draft |
| `10-hud-and-devtools.md` | `HUD` | 1 | HUD, developer panel, overlays, presentation toggle | Draft |
| `11-playground.md` | `PG` | 1 | Starting clearing, layout, balance profile, scenarios, smoke gate, Phase 1 acceptance | Draft |
| `12-audio-feedback.md` | `SND` | 1 | Cue framework, a sound for every action, generated placeholder clips | Draft |
| `22-art-pipeline.md` | `ART` | Art track | `art-source/` package, Blender conventions, model import, first-person hands, tweezers, garbage bin, five fluffy hair pile models and the cartoon fur shader | Approved |

## 2. Execution Order

Each leg is one commit (`docs/standards/specs-and-legs.md`). Simulation legs come before the shell legs that use them.

| Phase | Legs |
|---|---|
| 0. Foundation | `FND-1`, `FND-2`, `FND-3`, `FND-4`, `ARC-1`, `ARC-2`, `PLR-1`, `PLR-2` |
| 1a. Collect and deposit | `HAIR-1`, `COL-1`, `CTR-1`, `COL-2`, `ECO-1`, `HAIR-2`, `HAIR-3`, `HUD-1`, `INT-1`, `COL-3`, `COL-4`, `CTR-2`, `ECO-2` |
| 1b. Upgrade and save | `PLR-3`, `HUD-2`, `COL-5`, `CTR-3`, `UPG-1`, `UPG-2`, `SAVE-1`, `SAVE-2`, `SAVE-3`, `UPG-3`, `SAVE-4`, `SND-1`, `SND-2`, `HUD-3` |
| 1c. Acceptance | `PG-1`, `PG-2`, `PG-3`, `PG-4` |
| Art track | `ART-1`, `ART-2`, `ART-3`, `ART-4` |

Phase 1a builds the collect and deposit loop: its simulation legs first, unit tested with no scene, then the piles, HUD, hands and tweezers, and the garbage bin; after `ECO-2` the loop is playable with tweezers and the 100-hair bag. Phase 1b adds pause, the developer panel, the other three tools, the second container, upgrades and saves; after `UPG-3` the upgrade loop is playable, and after `SAVE-4` progress persists. Every leg's Requires line names the legs it builds on; this order satisfies all of them. The art track runs beside the phases: each `ART` leg needs only the legs on its Requires line.

## 3. Planned Specs

Written with `docs/playbooks/write-a-spec.md` after Phase 1 sign-off, in this order. Each adds its mechanics to the playground first.

| Spec | Phase | Contents |
|---|---|---|
| `13-equipment-tiers.md` | 2 | The final tool list on the click and hold primitives, with distinct behaviors (lint roller, broom, long-range attraction, multi-pile extraction, black hole pull), secondary use, special abilities |
| `14-container-tiers.md` | 2 | All six containers, including effectively unlimited dimensional storage, and a container model in view |
| `15-rooms-and-unlocks.md` | 2 | Room thresholds, an acyclic unlock graph, doors, a multi-room playground variant, on the Phase 1 hair blocking |
| `16-timers-and-speedruns.md` | 2 | Campaign, session and speed-run timers, milestones, eligibility, separate speed-run saves |
| `17-dog-state-model.md` | 2 | The dog's four monotonic stages and appearance-point selection as pure simulation, shown with a placeholder capsule |
| `18-menus-and-settings.md` | 2 | Main menu, continue and new game, pause menu, settings (audio, sensitivity, graphics, resolution, key rebinding) |
| `19-balance-simulator.md` | 2 | A headless campaign simulator on `Golden.Core` that plays a level with a greedy strategy and reports time per phase, so balance is tuned in configuration with numbers |
| `20-house-graybox.md` | 3 | The production house as primitive geometry with its rooms, zones, unlock path, and `HouseBalance` |
| `21-house-dressing.md` | 3 | Licensed furniture and props, final hair pile meshes from Blender, cleanliness transitions, on the `art-source/` pipeline |
| `30-golden-retriever.md` | 4 | Model, rig, animation, expressions, appearances, barks |
| `40-final-boss.md` | 5 | The Ultimate Shedder: five phases on the collection framework, victory sequence |
| `50-presentation-polish.md` | 6 | Art direction, lighting, materials, VFX, equipment models, UI styling |
| `51-audio.md` | 6 | Final clips on the Phase 1 cue framework: per-tool collection sounds, footsteps per surface, doors, ambience, music, dog, boss, victory |
| `52-unity-ci.md` | 6 | Unity gates in GitHub Actions with a license secret |
| `53-windows-build.md` | 6 | Windows release build, testing on a Windows machine, performance profiling to 60 FPS at 1080p |
| `60-steam.md` | 7 | Steamworks: identity, achievements, cloud saves, leaderboards, overlay, packaging; the Steamworks runbook |
| `70-balance-and-release.md` | 8 | Full campaign playtests to 90 to 120 minutes, QA, store assets, release checklist |

## 4. Recorded Milestones

| Date | Milestone | Evidence |
|---|---|---|
