# Golden

Status: Draft, 2026-12-30. Title in builds and windows: Golden. `docs/initial-spec.md` calls it Fur Cleanup, its earlier working title.

A first-person 3D incremental game for Windows on Steam. A 5,000-square-foot house is buried in golden retriever hair. The player starts with a pair of tweezers, collects hair into a container, empties it into a garbage bin for currency, and spends those coins at the pantry on better equipment, ending with absurd technology such as a miniature black hole. Hair piles in the doorways lead the player from room to room; only Goldie's room is locked. The golden retriever responsible watches, grows annoyed, and finally defends its last hair in a boss encounter. A first campaign takes 90 to 120 minutes. The full design is `docs/initial-spec.md`; this brief states what binds the build.

## 1. Value

The collect, deposit, earn, upgrade loop is the game. It must feel satisfying within the first minute, and every purchase must make the player noticeably faster. The house visibly transforms from buried to clean, and that transformation is the main reward.

The core fantasy: start with an overwhelming problem and become absurdly powerful. The player feels overwhelmed, then resource constrained, then efficient, then powerful, and is amused throughout.

## 2. Design Pillars

1. Incremental progression: every upgrade has a noticeable effect on play.
2. Physical interaction: the player walks the house, operates equipment, carries hair, and opens areas.
3. Visible progress: hair visibly disappears, and clean rooms look dramatically different.
4. Comedic absurdity: equipment and the dog carry the humor, with little or no dialogue.
5. Short experience: 90 to 120 minutes for a first playthrough.
6. Technical simplicity: the simplest system that delivers the experience.

## 3. Game

### 3.1 Loop

Explore an open area, find hair, collect it with equipment into the container, walk to the garbage bin, deposit for currency, buy at the adjacent pantry, return to cleaning faster. Hair piles that hold doors shut suggest a path through the house, and nothing else restricts it. Near the end the dog confronts the player; defeating it and clearing the last hair triggers the victory sequence.

### 3.2 Systems

| System | Summary | Spec |
|---|---|---|
| Player | Conventional first-person controller: walk, sprint, jump, look, interact, use equipment, pause | `docs/specs/02-player-controller.md` |
| Hair | Logical hair zones with quantities, mapped to visible piles that shrink as hair is removed; hair blocks movement until nearly cleared | `docs/specs/04-hair-world.md` |
| Collection and equipment | Targeted and area collection, each by click per use or by holding; eight equipment tiers from tweezers to a mini black hole | `docs/specs/05-collection-and-equipment.md` |
| Container | Capacity-limited carried hair, five tiers, warnings at 75, 90 and 100 percent | `docs/specs/06-container.md` |
| Economy | One currency, coins, earned only by depositing at the garbage bin | `docs/specs/07-economy-and-disposal.md` |
| Audio | A sound for every player action through one cue framework | `docs/specs/12-audio-feedback.md` |
| Pantry and upgrades | Purchases of equipment, containers and leveled stat upgrades | `docs/specs/08-pantry-and-upgrades.md` |
| Persistence | Local, versioned, atomic saves with backup and migration | `docs/specs/09-persistence.md` |
| Rooms and unlocks | No unlock order: hair piles that hold doors shut suggest the path; only Goldie's door is gated, at 80% clean | `docs/specs/13-doors.md`, `docs/specs/27-final-boss.md` |
| Timers and leaderboard | The campaign's active playtime, stopped when Goldie concedes; a leaderboard of campaign times | `docs/specs/01-architecture-and-data-model.md`, `docs/specs/27-final-boss.md`; Phase 7 (leaderboard) |
| Golden retriever | Four monotonic mood stages and authored appearance points | Phase 2 (state model), Phase 4 (character) |
| Final boss | Goldie: an intro and three timed cleanup phases in her barn room, opened at 80% clean; winning ends the game | `docs/specs/27-final-boss.md` |
| Steam | Identity, achievements, cloud saves, leaderboards, overlay, all optional at runtime | Phase 7 |

## 4. Key Metrics

1. A first campaign takes 90 to 120 minutes, measured in playtests.
2. Every purchase in the main progression improves the time to clear a reference area by at least 30%.
3. 60 FPS at 1080p on a midrange gaming PC, with no frame spikes during collection.
4. The playground loop (collect, deposit, buy, collect faster) takes 3 to 5 minutes.

## 5. Out of Scope

1. Multiplayer of any kind.
2. AWS or any backend service, account system or mandatory network connection.
3. Simulation of individual hair strands.
4. Player death or loss of campaign progress.
5. Platforms other than Windows for release.

## 6. Constraints

1. Engine: Unity `6000.7.1f1` (Unity 6 LTS) with the Universal Render Pipeline, C#, the Input System, Character Controller movement, ScriptableObject configuration, Unity Test Framework.
2. Development happens on macOS; the release target is Windows 64-bit through Steam.
3. Unity Personal license. The Unity CLI drives installs, tests, builds and the open Editor.
4. 3D modeling in Blender from Phase 3; licensed asset packs for furniture and generic props.

## Appendix: Clarifications

Binding decisions, one numbered statement each, grouped by topic. Specs follow these without re-deciding them.

### Approach

1. The foundation comes first. Phases 0 to 2 build mechanics, data model and progression in an ugly graybox prototype from Unity primitives. No level design starts before Phase 3. Models start earlier only on the art track of item 6.
2. The playground is a permanent test bed. Every mechanic is playable and tested there first, and stays playable there after the production house exists.
3. The production house is a separate level that consumes the same simulation, configuration types and shell components as the playground. It adds data and art, never new gameplay code paths.
4. Gameplay is independent of presentation. Art, audio, VFX and UI styling are layers added on top of a stable simulation and can change without changing a gameplay rule.
5. The roadmap phases of `docs/initial-spec.md` section 18 hold, with the playground loop as Phase 1 and progression systems also built in the playground in Phase 2.
6. An art track runs beside the phases on its own machine: Blender models in `art-source/` replace primitive placeholders one model at a time, through `Golden.Presentation` and art assets only, following `docs/specs/25-art-pipeline.md`. A model never changes a gameplay rule, a configuration value or a simulation type.
7. Every model is independent: its own Blender file, build script, FBX and materials, so a change touches one model.

### Owner

1. The owner is new to Unity, Blender and Steam. Every install, account and Editor step is a runbook with exact clicks and commands.

### Title and Platform

1. The game's title in builds, windows and the Unity product name is Golden until the owner renames it.
2. Keyboard and mouse are the only input devices. Gamepad support is a later spec if wanted.
3. The player cannot crouch.
4. The arrow keys look around as well as the mouse.
5. Esc opens the pause menu: Resume, Help (the controls) and Save and Exit.

### Lighting

1. The sun is pinned at one place in the sky and lights rooms through their windows, casting shadows.
2. Indoor lights are recessed downlights, ceiling fixtures (a fan light and a chandelier) and lamps.
3. Lighting is fixed when the game starts; no light turns on, off or changes.

### Hair and Movement

1. Hair blocks movement. A new game starts in a clearing holding only the garbage bin and the pantry, closed in by hair.
2. A hair area stops blocking when its remaining hair drops below a configured fraction of its starting amount (0.10 in the playground). The leftover hair stays to collect.
3. Blocking hair reaches the ceiling, so jumping never bypasses it.
4. Cleanliness is measured by amount of hair removed, so a big pile counts more than a small one.
5. Doors join rooms. The player opens a door by looking at it and pressing E; an open door stays open for the rest of the game, and its state is saved.
6. A hair pile in front of a door holds it shut, showing `Blocked by hair`, until the pile stops blocking. A door slides into the wall when it opens.
7. Furniture is fixed in place and blocks the player. Hair can lie on furniture as a fur layer over its top and edges; it is collected like a pile and never blocks, because the furniture already does.

### Equipment

1. Every tool is built from two primitives: targeting (one pile or an area) and activation (one use per click with a cooldown, or continuous while held).
2. Tweezers collect one pluck per click. Other click tools, such as the lint roller, use the same primitive.
3. The right mouse button does nothing in Phase 1. Secondary actions are designed in the Phase 2 equipment spec.
4. The container's fill never changes movement speed.
5. A tool always performs its motion when used, on a pile or not; it collects only when the crosshair is filled.
6. The lint roller is the tier 2 tool: an area tool used per click whose hair visibly builds up on the roll.
7. Upgrades apply to every tool or to one named tool. Each tool's attributes (amount per use, reach, area) can be upgraded separately, for example `Bigger Tweezers` taking 4 hair per pinch instead of 2.

### Economy

1. The currency is called coins.
2. Coins are fractional, kept to 0.01 coin and shown to one decimal place. Pantry prices are whole coins.
3. The game keeps running while the pantry panel is open.
4. Purchases are permanent; nothing sells back.
5. The pantry is a cabinet next to the garbage bin, used from outside.
6. The pantry sells from a market of offers. Each kind of offer is a plug-in with a price per level and an outcome, and a new offer joins the market with no change to the market or the pantry.
7. Every playground offer costs 1 coin per level, for development.

### Saves

1. Hair in the container when the player quits stays in the container in the save.

### Audio

1. Every player action has a sound through one cue framework: footsteps, jumps and landings, every tool use, collecting, container warnings, depositing, purchases and rejections, and panels.
2. In Phase 1 every tool shares one collection sound; each tool can get its own later by configuration.
3. Phase 1 sounds are generated placeholders; final audio replaces them in Phase 6.

### House

1. The production house follows `docs/level-design.excalidraw`, with the top of the drawing north. It is built room by room as primitive geometry that functions in play; Blender models are layered on afterwards.
2. The house is entered through an entry with a 20 ft ceiling that opens, with no wall between, north into the Great Room: 88 by 60 ft with a 20 ft ceiling, three rectangular windows side by side across the upper half of its north wall, and recessed lights.
3. The house's front is a pair of grand double doors with a window above them; the player starts just inside them.
4. Interior pieces (furniture, shoes, a coat rack) and architectural trim (baseboards, crown molding) are low-fidelity shapes, each kind with its own identity, so Blender models replace them kind by kind.
5. Every room of the house is drawn with Blender models over its graybox, at the Great Room's quality, with no change to how the house plays. The kitchen and the bathrooms have tile floors, the bedrooms carpet, the pool room a cement floor and every other room the Great Room's oak; the garden has grass and gravel, and its fountain's water flows.

### Final Boss

1. The golden retriever is Goldie, referred to as she.
2. Goldie's room opens when 80% of the house is clean. Until then a sign on a rope hook on her door reads `Clean 80% of the house to get access to Goldie's room`, with the current percentage; at 80% the sign drops and the door opens with E.
3. Goldie's room is bigger on the inside: a barn-style dog house about 50 by 50 m under a vaulted roof, holding only a giant dog bed, lit by its own lights, and built to feel like a boss room.
4. Pressing E at the bed starts the final battle: an intro (Goldie strolls in through a dog flap, looks at the player and barks), then three phases, each won by cleaning all of her hair before its timer ends. Phase 1: she runs around dropping hair. Phase 2: she grows and digs holes that well up with hair and overflow into blocking mounds. Phase 3: she becomes gigantic inside a purple storm cloud and hurls five waves of high-velocity hairballs that land as mounds in the player's path.
5. The player looks around but cannot move during the intro and between phases. The intro can be skipped on retries.
6. Boss hair is collected with the player's own tools and skips the container; it earns no coins.
7. The timers are tuned for the tool a player usually owns at 80% clean, with about 25% of each timer to spare; better tools make the battle easier.
8. A direct hairball hit only splats fur over the screen for 2 s.
9. Running out of time is the only way to lose. A loss puts the player outside Goldie's door with nothing lost, and every attempt starts at Phase 1.
10. Winning ends the game, with no post-game: Goldie shrinks and concedes, the screen fades to white, and a last shot shows Goldie asleep in her bed in the clean house, under skippable credits with the campaign's stats. The campaign timer stops when Goldie concedes. The save is marked complete and offers only a new game.
11. The last 20% of the house's hair is never required.

### Progression

1. No room is locked except Goldie's. Hair piles that hold doors shut suggest a path through the house; no cleanliness threshold opens any other door.
2. The bag line ends at five: Phanny Pack 100, Backpack 500, Portable Bin 2500, Wheelie Bin 12500 and Pocket Dimension 62500 hair.
3. The only timer is the campaign's active playtime, which stops when Goldie concedes. There are no session or speed-run timers. A leaderboard of campaign times comes with the platform services.
4. The dog's state model and the menus and settings are redesigned by the owner before their specs are written.

### Finds

1. Level hair that a tool collects holds finds: every 50 hair rolls a 4% chance of a coin worth 1 coin and a 1% chance of a coin bundle worth 10.
2. A find pops out of the heap onto the floor and stays there, kept in the save, until the player walks within 1.5 m; it then flies to the player with a chime and a rising golden amount, and its coins go straight to the balance.
3. Every new game finds its first coin after its first 30 hair, with no message.
4. The coin and the bundle are Blender models.

### Playground

1. The playground exists only in the Editor and development builds. Release builds never include it.
2. The Phase 1 playground holds five hair piles of 20, 40, 80, 150 and 300 hair. Every pile blocks movement until less than 10% of its hair remains.
3. The player sees placeholder first-person hands holding the equipped tool. The tweezers pinch shut on each click.
4. The Phase 1 container has no model in view; the HUD counter is its only representation. The playground starts with tweezers and the 100-hair `Small Bag` only.
