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
| `05-collection-and-equipment.md` | `COL` | 1 | Loadout, click and hold tools, targeted and area collection, tweezers, lint roller and two vacuums, the Mjolnir development tool, placeholder effects | Draft |
| `06-container.md` | `CTR` | 1 | Capacity, warnings, held container | Draft |
| `07-economy-and-disposal.md` | `ECO` | 1 | Wallet, deposit, payout with carry, garbage bin | Draft |
| `08-pantry-and-upgrades.md` | `UPG` | 1 | Pluggable market of offers, stat, tool and container plug-ins, pantry panel, development market | Draft |
| `09-persistence.md` | `SAVE` | 1 | Save schema v1, atomic storage, backup, migration, autosave | Draft |
| `10-hud-and-devtools.md` | `HUD` | 1 | HUD, developer panel, overlays, presentation toggle | Draft |
| `11-playground.md` | `PG` | 1 | Starting clearing, layout, balance profile, scenarios, smoke gate, Phase 1 acceptance | Draft |
| `12-audio-feedback.md` | `SND` | 1 | Cue framework, a sound for every action, generated placeholder clips | Draft |
| `13-doors.md` | `DOOR` | 1 | Doors between rooms, hair-blocked doors, the north room | Approved |
| `14-furniture.md` | `FURN` | 1 | Fixed blocking furniture and hair draped over it | Approved |
| `15-lighting.md` | `LIGHT` | 1 | A pinned sun through windows, shadow-casting rooms, and fixed indoor lights | Approved |
| `16-equipment-tiers.md` | `TOOL` | Tool track | The utensil line from tweezers to pocket black holes with one-way upgrades, banked collection, thrown tools, the bag line, the level upgrades, and placeholder rigs with physics | Draft |
| `23-house-graybox.md` | `HOUSE` | House track | The production house scene, level and balance assets, built room by room as primitive geometry: the entry, the Great Room, the kitchen, the master suite, working doors and the starting hair | Approved |
| `27-final-boss.md` | `BOSS` | Boss track | Goldie's gated door and sign, her barn room, the three-phase final battle with boss hair that skips the container, victory, credits, the end screen and save schema 2, in the playground and then the house | Approved |
| `25-art-pipeline.md` | `ART` | Art track | `art-source/` package, Blender conventions, model import, first-person hands, tweezers, garbage bin, five fluffy hair pile models and the cartoon fur shader | Approved |
| `26-house-art.md` | `HART` | Art track | The house's skin layer: oak floors, plaster walls, white trim, brick and tile fireplace, and the Blender models of its furniture, fixtures, doors, art, dog and garden, and the room kits that model every other room | Approved |
| `27-tool-art.md` | `TART` | Art track | Blender models and polished motion for every collection utensil: lint roller, broom and dustpan, hand and shop vacuums, the three suction cannons, the black hole gauntlet and Mjolnir | Approved |
| `28-hair-at-scale.md` | `HFX` | Art track | One instanced hair field per scene: heaps of shell fur, simulated strands near the player, hair drawn by room; bites, suction lean, plucked strands and fur chunks where hair is taken | Approved |
| `29-pantry-menu.md` | `SHOP` | Tool track | The pantry as an upgrade grid: one column per upgrade path, a cell per purchase with its image, and a detail panel with a large rendering or icon, description, effect, price and Buy | Approved |
| `30-room-hair.md` | `RHAIR` | House track | Every room's starting hair, laid out room by room from the Great Room's blueprint with each room approved in turn, and developer commands that set the player down in any room | Approved |
| `31-goldie-art.md` | `GART` | Art track | Goldie's Blender barn, her bolster bed, the rigged and furred Goldie with her animation, face and effects, and the battle's hair, hairballs, storm and splat | Approved |
| `32-hair-finds.md` | `FIND` | Reward track | Coins and coin bundles hidden in the hair: a roll every 50 hair, a guaranteed first coin after 30 hair, finds that pop out onto the floor and fly to the player, and the Blender coin and sack | Approved |

## 2. Execution Order

Each leg is one commit (`docs/standards/specs-and-legs.md`). Simulation legs come before the shell legs that use them.

| Phase | Legs |
|---|---|
| 0. Foundation | `FND-1`, `FND-2`, `FND-3`, `FND-4`, `ARC-1`, `ARC-2`, `PLR-1`, `PLR-2` |
| 1a. Collect and deposit | `HAIR-1`, `COL-1`, `CTR-1`, `COL-2`, `ECO-1`, `HAIR-2`, `HAIR-3`, `HUD-1`, `INT-1`, `COL-3`, `COL-4`, `CTR-2`, `ECO-2` |
| 1b. Market and sound | `COL-6`, `CTR-3`, `UPG-1`, `UPG-2`, `UPG-3`, `SND-1`, `SND-2`, `COL-7`, `UPG-4` |
| 1c. Doors | `DOOR-1`, `DOOR-2` |
| 1d. Furniture, light and controls | `PLR-4`, `PLR-3`, `FURN-1`, `FURN-2`, `FURN-3`, `LIGHT-1`, `LIGHT-2` |
| 1e. Tools and save | `HUD-2`, `SAVE-1`, `SAVE-2`, `SAVE-3`, `SAVE-4`, `HUD-3` |
| 1f. Acceptance | `PG-1`, `PG-2`, `PG-3`, `PG-4` |
| Art track | `ART-1`, `ART-2`, `ART-3`, `ART-4`, `ART-5`, `HART-1`, `HART-2`, `HART-3`, `HART-4`, `HART-5`, `HART-6` to `HART-16`, `TART-1` to `TART-7`, `HFX-1`, `HFX-2`, `GART-1`, `GSTORY-1`, `GSTORY-2` |
| House track | `HOUSE-1` to `HOUSE-19`, with `HAIR-4` before `HOUSE-14`; `HOUSE-20` after `HFX-2`; `RHAIR-1` onward after `HOUSE-20` |
| Tool track | `TOOL-1`, `TOOL-2`, `TOOL-3`, `TOOL-4`, `TOOL-5`, `TOOL-6`, `SHOP-1`, `SHOP-2`, `SHOP-3`; `SHOP-4` on the art track |
| Boss track | `BOSS-1`, `BOSS-2`, `BOSS-3`, `BOSS-4`, `BOSS-5`, `BOSS-6` |
| Reward track | `FIND-1`, `FIND-2`, `FIND-3`, after `BOSS-1` and `TOOL-5` |

Phase 1a builds the collect and deposit loop: its simulation legs first, unit tested with no scene, then the piles, HUD, hands and tweezers, and the garbage bin; after `ECO-2` the loop is playable with tweezers and the 100-hair bag. Phase 1b adds the lint roller, the second container, the pluggable market and pantry, and sound; after `UPG-3` the upgrade loop is playable; `COL-7` and `UPG-4` add Mjolnir and the development market. Phase 1c adds doors and the north room. Phase 1d adds arrow-key look, the pause menu, furniture with hair on it, and the sun, windows and indoor lights. Phase 1e adds the developer panel, the vacuums and saves; after `SAVE-4` progress persists. Every leg's Requires line names the legs it builds on; this order satisfies all of them. The art track runs beside the phases: each `ART` leg needs only the legs on its Requires line. The house track also runs beside the phases, by the owner's decision of 2026-12-30: the house is built room by room as geometry now, and its hair, stations, doors and unlocks join it as their specs land. The tool track, by the owner's decision of 2026-12-31 (`docs/upgrade-spec.md`), builds the full utensil and bag line ahead of Phase 2, replacing `COL-5`'s two vacuums with the five held utensils of `16-equipment-tiers.md`; `COL-5` is superseded and not built. `TOOL-6` adds the wheelie bin and the pocket dimension, ending the bag line at five.

## 3. Planned Specs

Written with `docs/playbooks/write-a-spec.md` after Phase 1 sign-off, in this order. Each adds its mechanics to the playground first.

| Spec | Phase | Contents |
|---|---|---|
| `20-goldie-story.md` | 2 | Where Goldie is seen (one spot per room, by the room the player stands in) and how she reacts (by house cleanliness), as pure simulation; the stub lists her nine spots and the open decisions the owner answers before it is written |
| `21-menus-and-settings.md` | 2 | Main menu and settings; the owner redesigns the menus before it is written, and the tools may be found through the house rather than only sold |
| `22-balance-simulator.md` | 2 | A headless campaign simulator on `Golden.Core` that plays a level with a greedy strategy and reports time per phase, so balance is tuned in configuration with numbers |
| `24-house-dressing.md` | 3 | Licensed furniture and props, final hair pile meshes from Blender, cleanliness transitions, on the `art-source/` pipeline |
| `30-golden-retriever.md` | 4 | Model, rig, animation, expressions, appearances, barks |
| `50-presentation-polish.md` | 6 | Art direction, lighting, materials, VFX, equipment models, a container model in view, UI styling |
| `51-audio.md` | 6 | Final clips on the Phase 1 cue framework: per-tool collection sounds, footsteps per surface, doors, ambience, music, dog, boss, victory |
| `52-unity-ci.md` | 6 | Unity gates in GitHub Actions with a license secret |
| `53-windows-build.md` | 6 | Windows release build, testing on a Windows machine, performance profiling to 60 FPS at 1080p |
| `54-leaderboard.md` | 7 | A leaderboard of campaign times (the active playtime at which Goldie concedes) behind a platform service, with an offline implementation and a fake |
| `60-steam.md` | 7 | Steamworks: identity, achievements, cloud saves, leaderboards, overlay, packaging; the Steamworks runbook |
| `70-balance-and-release.md` | 8 | Full campaign playtests to 90 to 120 minutes, QA, store assets, release checklist |

## 4. Recorded Milestones

| Date | Milestone | Evidence |
|---|---|---|
