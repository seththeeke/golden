

# FUR CLEANUP
## Master Game Design & Technical Specification

**Document Version:** 1.0  
**Status:** Approved foundational direction  
**Working Title:** Fur Cleanup  
**Platform:** Windows PC / Steam  
**Genre:** First-Person Incremental / Simulation / Comedy  
**Engine:** Unity 6 / C# / URP  
**Target Playtime:** 90–120 minutes  
**Players:** Single-player  
**Development Approach:** Incremental, prototype-first

---

# 1. PROJECT OVERVIEW

## 1.1 Concept

Build a first-person 3D incremental game in which the player must clean an approximately 5,000-square-foot house that has been completely overwhelmed by golden retriever hair.

The player begins with nothing but a pair of tweezers and gradually acquires increasingly powerful collection equipment, eventually progressing to futuristic technology such as particle accelerators, quantum extractors, and miniature black holes.

Collected hair must be deposited into a collection container, transported to a garbage bin, and exchanged for currency. The currency is used to purchase equipment and upgrades from a pantry located adjacent to the garbage bin.

As rooms are cleaned, doors and previously inaccessible areas become available.

Throughout the experience, the golden retriever responsible for the disaster appears in the background. Initially proud of its accomplishment, the dog becomes increasingly displeased as the player undoes its work.

The final stage of the game culminates in a boss encounter against the golden retriever, who attempts to defend its remaining hair.

The player must ultimately defeat the dog, finish cleaning the house, and trigger a satisfying victory sequence.

## 1.2 Core Game Fantasy

Start with a completely overwhelming problem and gradually become absurdly powerful.

The game should make the player feel:

- Initially overwhelmed.
- Resource constrained.
- Increasingly efficient.
- Rewarded by visible progress.
- Powerful as equipment improves.
- Amused by the absurdity of the situation.
- Satisfied by completing the entire house.

The experience should be approachable, funny, visually satisfying, and short enough to complete in one or two sittings.

## 1.3 Design Pillars

**Incremental progression:** Every upgrade must have a noticeable impact on gameplay.

**Physical interaction:** The player physically explores the house, operates equipment, transports hair, opens doors, and interacts with the environment.

**Visible progress:** Hair must visibly disappear from the environment. Cleaned rooms should look dramatically different from their initial state.

**Comedic absurdity:** The equipment progression and golden retriever character should provide humor without requiring extensive dialogue or narrative exposition.

**Short experience:** The complete game should be balanced for a 90–120-minute first playthrough.

**Technical simplicity:** Prefer systems that provide the intended experience without unnecessary simulation complexity.

---

# 2. TECHNOLOGY STACK

## 2.1 Primary Technology

Use Unity 6 with the Universal Render Pipeline.

| Area | Technology |
|---|---|
| Engine | Unity 6 |
| Language | C# |
| Rendering | Universal Render Pipeline |
| Input | Unity Input System |
| Physics | Unity Physics |
| Player movement | Character Controller |
| Camera | Cinemachine where useful |
| 3D modeling | Blender |
| Animation | Unity Animator |
| Effects | Particle System / VFX Graph |
| Configuration | ScriptableObjects |
| UI | Unity UI / UI Toolkit as appropriate |
| Version control | Git |
| Distribution | Steam |

Pin the exact Unity editor version in the repository.

Prefer stable, maintained packages and avoid unnecessary dependencies.

## 2.2 Steam Integration

The game must ultimately support:

- Steam user identity.
- Steam achievements.
- Steam Cloud.
- Steam leaderboards.
- Steam overlay.
- Windows Steam distribution.

Steam-specific functionality must be abstracted from core gameplay systems.

The game must remain fully playable without an active Steam connection.

Steam Cloud should synchronize local save files when available.

Steam integration should be introduced after the core game is playable.

## 2.3 AWS and Online Services

No AWS infrastructure is required for the initial release architecture.

The game is single-player and offline-first.

Use local persistence and Steam services for the initial implementation.

Potential future AWS infrastructure, only if a concrete requirement develops:

- API Gateway.
- Lambda.
- DynamoDB.
- CloudWatch.

Do not implement Cognito, API Gateway, or other backend infrastructure speculatively.

---

# 3. GAMEPLAY LOOP

The primary gameplay loop:

1. Explore an accessible area of the house.
2. Locate visible accumulations of golden retriever hair.
3. Use collection equipment.
4. Accumulate hair in the player's container.
5. Return to the garbage bin.
6. Deposit collected hair.
7. Receive currency.
8. Visit the adjacent pantry.
9. Purchase equipment or upgrades.
10. Return to cleaning.
11. Unlock additional rooms.
12. Repeat with increasingly powerful equipment.
13. Encounter and defeat the golden retriever.
14. Complete the remaining cleanup.
15. Trigger the victory sequence.

The collection-to-disposal-to-upgrade loop is the most important gameplay system.

It must be implemented and validated before expanding the environment.

---

# 4. PLAYER CONTROLS AND MOVEMENT

Use a conventional first-person controller.

Initial controls:

| Input | Action |
|---|---|
| WASD | Movement |
| Mouse | Camera |
| Shift | Sprint |
| Space | Jump |
| E | Interact |
| Left mouse | Primary equipment |
| Right mouse | Secondary equipment |
| Escape | Pause |

Requirements:

- Configurable movement speed.
- Sprinting.
- Jumping.
- Collision with environmental objects.
- Configurable interaction distance.
- Remappable controls.
- First-person camera.
- Optional head movement and camera effects.

Use Unity's Character Controller initially.

Movement upgrades may be purchased through the pantry.

Avoid allowing the player to bypass intended progression by jumping over hair barriers or exploiting collision.

---

# 5. HOUSE AND ENVIRONMENT

## 5.1 Environment Overview

The game takes place inside one connected residential house of approximately 5,000 square feet.

The house should feel like a large, attractive modern home that has been completely overtaken by dog hair.

The house is a continuous explorable environment.

Room-level loading and optimization are permitted, but artificial transitions between rooms should be avoided.

The initial environment can use primitive geometry.

Visual design and detailed architectural decisions should not block implementation of core mechanics.

## 5.2 Initial House Layout

The following layout is provisional:

| Room | Approximate area |
|---|---:|
| Living room | 800 sq ft |
| Kitchen | 500 sq ft |
| Dining room | 400 sq ft |
| Main hallway | 400 sq ft |
| Bedrooms | 1,200 sq ft |
| Bathrooms | 400 sq ft |
| Office | 500 sq ft |
| Upstairs / bonus areas | 800 sq ft |
| **Total** | **5,000 sq ft** |

The final floor plan should be designed around a natural progression path.

The starting room is the living room.

The garbage bin and pantry should be located in a convenient central or starting-area location.

## 5.3 Room Progression

Each room has:

- Unique room ID.
- Initial hair quantity.
- Remaining hair quantity.
- Cleanliness percentage.
- Accessibility state.
- Associated hair zones.
- Unlock conditions.

Doors and passages may be blocked by accumulated hair.

Cleaning a room to a configured threshold unlocks additional areas.

Example progression:

- Living room: starting area.
- Kitchen: living room 70% clean.
- Dining room: kitchen 70% clean.
- Main hallway: dining room 70% clean.
- Bedrooms: hallway 70% clean.
- Remaining rooms: progressively unlocked.
- Final area: available near campaign completion.

The actual dependency graph must avoid circular unlock requirements.

The player should understand why an area is inaccessible through environmental presentation.

## 5.4 Environmental Appearance

Initially:

- Floors are buried in hair.
- Furniture is partially or completely obscured.
- Doorways are blocked.
- Hair accumulates in corners.
- Some hair hangs from or accumulates on elevated surfaces.
- The house appears absurdly overwhelmed.

As the player cleans:

- Hair piles shrink.
- Floors become visible.
- Furniture is revealed.
- Doorways become navigable.
- Rooms become increasingly recognizable.

The transformation of the house is one of the game's primary rewards.

---

# 6. HAIR SIMULATION AND COLLECTION

## 6.1 Foundational Architecture

Do not represent every unit of hair as an independent GameObject.

Implement a logical hair simulation using spatial zones.

Each zone tracks the amount of hair remaining in a particular environmental area.

Example:

```csharp
public class HairZone
{
    public string ZoneId;
    public string RoomId;

    public float InitialHair;
    public float RemainingHair;

    public bool IsAccessible;

    public float Cleanliness =>
        InitialHair <= 0
            ? 1f
            : 1f - RemainingHair / InitialHair;
}
```

This is a conceptual starting model. The final implementation may use optimized data structures and interfaces.

The underlying simulation must remain independent of visual mesh representation.

## 6.2 Visual Hair Representation

Use actual visible hair piles and clumps.

Possible representations:

- Modular hair pile meshes.
- Layered meshes.
- Instanced decorative hair clumps.
- Particle effects.
- Animated collection effects.

Each logical hair zone should map to one or more visual representations.

Suggested visual states:

| Remaining quantity | Appearance |
|---|---|
| 100–80% | Extremely dense |
| 80–60% | Heavy |
| 60–40% | Medium |
| 40–20% | Light |
| 20–1% | Scattered |
| 0% | Clean |

Use smooth visual transitions when practical.

Large piles should visibly shrink rather than simply disappear at arbitrary thresholds.

The player's actions should produce immediate visible feedback.

## 6.3 Hair Collection

Collection supports two behaviors:

**Targeted collection:** The player aims at a hair pile and actively collects it.

**Area collection:** Equipment automatically collects hair within a defined radius or area.

Equipment determines which behaviors are available.

Collection must account for:

- Equipment rate.
- Equipment range.
- Collection radius.
- Available hair.
- Container capacity.
- Relevant upgrade multipliers.
- Delta time.

Conceptual calculation:

```text
Requested Collection =
    Base Collection Rate
    × Delta Time
    × Applicable Multipliers

Actual Collection =
    Minimum of:
      Requested Collection
      Available Hair
      Remaining Container Capacity
```

The system must never collect more hair than exists or more than the container can hold.

## 6.4 Collection Feedback

Different equipment tiers must have distinct collection presentations.

Examples:

- Tweezers: Individual hairs are pulled toward the player.
- Lint roller: Hair visibly adheres to the roller.
- Handheld vacuum: Small clumps are sucked into the nozzle.
- Industrial vacuum: Large piles visibly collapse.
- Backpack vacuum: Wide-area suction.
- Particle accelerator: Distant hair follows visible attraction streams.
- Quantum extractor: Multiple piles are collected simultaneously.
- Mini black hole: Nearby hair is pulled into a gravitational effect.

Collection feedback should become increasingly exaggerated as equipment improves.

---

# 7. EQUIPMENT PROGRESSION

## 7.1 Equipment Tiers

Initial equipment progression:

| Tier | Equipment | Behavior |
|---|---|---|
| 1 | Tweezers | Individual targeted collection |
| 2 | Lint roller | Small surface-area collection |
| 3 | Handheld vacuum | Targeted suction |
| 4 | Industrial vacuum | Stronger suction and larger piles |
| 5 | Backpack vacuum | Continuous wide-area collection |
| 6 | Particle accelerator | Long-range attraction |
| 7 | Quantum extractor | Large-area collection |
| 8 | Mini black hole | Massive area absorption |

Each equipment tier must introduce a meaningful improvement.

Do not make equipment feel like a purely numerical increase.

## 7.2 Equipment Attributes

Each equipment definition should support:

- Unique equipment ID.
- Display name.
- Description.
- Purchase cost.
- Collection rate.
- Collection range.
- Collection radius.
- Behavior type.
- Cooldown, if applicable.
- Upgrade prerequisites.
- Visual prefab.
- Audio effects.
- Collection effects.

Use ScriptableObjects for static equipment configuration.

Runtime equipment state must remain separate from configuration assets.

## 7.3 Equipment Architecture

Use a shared collection framework with equipment-specific behavior implementations.

The equipment system should support adding new equipment without rewriting the underlying hair simulation.

---

# 8. CONTAINER SYSTEM

The player must collect hair into a container before disposing of it.

Initial container progression:

| Tier | Container | Capacity |
|---|---|---:|
| 1 | Small bag | 100 |
| 2 | Laundry sack | 500 |
| 3 | Contractor bag | 2,500 |
| 4 | Industrial bin | 10,000 |
| 5 | Compressed storage | 50,000 |
| 6 | Dimensional storage | Effectively unlimited |

All capacities are balancing placeholders.

Container attributes:

- Container ID.
- Display name.
- Capacity.
- Current contents.
- Visual representation.

When the container is full:

- Stop collection.
- Display a clear HUD notification.
- Provide an audio or visual warning.
- Require the player to deposit hair or upgrade capacity.

Recommended warning thresholds:

- 75%.
- 90%.
- 100%.

The container's visual appearance should communicate how full it is.

---

# 9. ECONOMY AND DISPOSAL

## 9.1 Single Currency

The game uses one currency.

Currency is earned by depositing collected hair into the garbage bin.

There are no secondary resources in the initial design.

## 9.2 Garbage Bin

The garbage bin is a physical interactive object.

When the player interacts:

1. Validate that the container contains hair.
2. Calculate the payout.
3. Award currency.
4. Reset container contents.
5. Trigger disposal feedback.
6. Update the HUD.
7. Save significant state changes.

Conceptual payout:

```text
Currency Earned =
    Deposited Hair Quantity
    × Hair Value
```

Initial proposed base value:

```text
1 currency unit per 10 hair units.
```

Currency precision should avoid losing small deposits through rounding.

## 9.3 Pantry

The pantry is located adjacent to the garbage bin.

It functions as the primary upgrade purchasing station.

Interacting with it opens a dedicated purchasing interface.

Categories:

- Equipment.
- Containers.
- Collection rate.
- Collection radius.
- Movement speed.
- Special abilities.
- Utility upgrades.

Each upgrade has:

- Unique ID.
- Description.
- Purchase cost.
- Prerequisites.
- Current level.
- Maximum level.
- Resulting effects.

The UI should clearly communicate the improvement provided by a purchase.

Purchases must validate currency and prerequisites before committing.

---

# 10. GOLDEN RETRIEVER CHARACTER

## 10.1 Narrative Role

The golden retriever is a recurring background character and secondary antagonist.

The dog should be a focal point of the game's identity without constantly interrupting gameplay.

It should appear unexpectedly in the environment, watching the player's progress.

The character should be recognizable and expressive.

Use one consistent character model with multiple animations and facial expressions.

## 10.2 Character Progression

Four stages:

### Stage 1: Proud Creator
0–20% house cleaned.

- Happy expression.
- Tail wagging.
- Sits proudly in massive piles of fur.
- Appears pleased with its accomplishment.

### Stage 2: Suspicious Observer
20–45% house cleaned.

- Hides behind furniture.
- Watches from doorways.
- Disappears when approached.
- Appears increasingly suspicious.

### Stage 3: Disgruntled Victim
45–80% house cleaned.

- Annoyed expressions.
- Occasional barking.
- Aggressive side-eye.
- Refuses to move when spotted.

### Stage 4: Final Shedder
80–100% house cleaned.

- Stops hiding.
- Confronts the player.
- Becomes visibly defensive of remaining hair.
- Triggers the final boss encounter.

Stage progression must be monotonic.

## 10.3 Dog Appearance System

Use authored environmental locations.

Each appearance location defines:

- Position.
- Orientation.
- Animation.
- Expression.
- Visibility requirements.
- Required character stage.

Avoid complicated procedural AI.

The dog should not continuously follow the player.

It should not obstruct normal gameplay.

The character's appearances should feel intentional and occasionally surprising.

---

# 11. FINAL BOSS

## 11.1 Concept

The final boss is the golden retriever, internally named The Ultimate Shedder.

The encounter should be a hybrid of collection gameplay and simple arcade-style boss mechanics.

The dog attempts to defend its remaining hair through increasingly exaggerated fur-based attacks.

The player uses their accumulated collection equipment to defeat the dog.

The encounter should remain funny rather than violent.

## 11.2 Encounter Progression

### Phase 1: Confrontation
The dog reveals itself and initiates the encounter.

### Phase 2: Fur Blast
The dog shakes violently and launches hair toward the player.

The player must avoid incoming attacks.

### Phase 3: Fur Barrier
The dog generates piles of hair that obstruct movement and collection paths.

The player must clear or navigate around them.

### Phase 4: Repositioning
The dog moves around the encounter area.

The player uses equipment range and collection abilities.

### Phase 5: Final Extraction
The dog becomes exhausted.

The player collects the remaining boss hair using their equipment.

Completing the required collection objective defeats the boss.

## 11.3 Boss Rules

- The boss uses the same underlying collection framework as normal hair.
- Boss hair is tracked independently from ordinary room hair.
- The encounter tracks phases, remaining hair, cooldowns, and completion.
- Player attacks should not cause permanent loss of campaign progress.
- The encounter must be completable with normal endgame equipment.
- Avoid traditional player death mechanics.

## 11.4 Campaign Completion

The boss should be triggered near the end of the campaign.

The dog encounter introduces a final hair-cleanup challenge.

The final victory condition requires:

- All required rooms completely clean.
- All remaining environmental hair removed.
- Boss encounter completed.
- Final cleanup objective satisfied.

The exact order of final room cleanup and boss completion should be designed so the dog can plausibly produce the final remaining hair.

---

# 12. TIMER AND SPEED RUNS

The game tracks:

1. Total campaign playtime.
2. Current session duration.
3. Active speed-run time.

The campaign timer persists across sessions.

Pause time should not count toward active gameplay duration.

Use a monotonic elapsed-time source for active timing.

## 12.1 Speed-Run Mode

Players should be able to initiate a separate speed-run attempt without destroying their existing campaign progress.

Track:

- Run start.
- Elapsed active time.
- Completion time.
- Milestone timestamps.
- Completion status.
- Eligibility status.

Speed-run eligibility rules must prevent manipulation through arbitrary save loading.

The final Steam leaderboard rules should be defined before leaderboard implementation.

---

# 13. SAVE AND PERSISTENCE

## 13.1 Local Persistence

Local saving is authoritative.

Use a structured, versioned serialization format.

Suggested save structure:

```json
{
  "schemaVersion": 1,
  "campaignId": "campaign-id",
  "createdAtUtc": "ISO-8601",
  "lastSavedAtUtc": "ISO-8601",
  "currency": 0,
  "totalPlaytimeSeconds": 0,
  "equippedEquipmentId": "tweezers",
  "container": {
    "capacity": 100,
    "currentContents": 0
  },
  "purchasedUpgrades": [],
  "rooms": [],
  "unlockedDoors": [],
  "dogProgressionStage": 0,
  "campaignCompleted": false
}
```

The final schema must include all necessary runtime state.

## 13.2 Save Requirements

- Save to Unity's persistent data directory.
- Use atomic file writes.
- Maintain a backup of the last valid save.
- Validate loaded data.
- Support schema migrations.
- Handle corruption gracefully.
- Autosave after significant progression events.
- Support manual saving.

Save relevant state after:

- Deposits.
- Purchases.
- Equipment changes.
- Room unlocks.
- Major progression milestones.
- Boss phase transitions.
- Campaign completion.

## 13.3 Steam Cloud

Steam Cloud should synchronize local save files.

Conflict resolution must avoid silently overwriting newer valid progress.

The game must work without Steam Cloud.

---

# 14. UI AND UX

## 14.1 HUD

The gameplay HUD should display:

- Overall cleanliness percentage.
- Progress bar.
- Elapsed time.
- Current equipment.
- Container capacity.
- Current currency.
- Interaction prompts.

The HUD should be visually clean and unobtrusive.

The game should communicate collection and upgrade feedback through both visual effects and UI.

## 14.2 Pantry Interface

The pantry UI should display:

- Equipment upgrades.
- Container upgrades.
- Utility upgrades.
- Current currency.
- Purchase prices.
- Upgrade descriptions.
- Purchase requirements.
- Current upgrade levels.

The player should be able to quickly understand what an upgrade accomplishes.

## 14.3 Menus

Required menus:

- Main menu.
- Pause menu.
- Settings.
- Save/load or continue.
- Pantry.
- Final results.

Settings should support:

- Audio volume.
- Mouse sensitivity.
- Graphics quality.
- Resolution.
- Fullscreen/windowed.
- Key bindings.

---

# 15. AUDIO AND PRESENTATION

The game should use stylized 3D visuals.

Audio should reinforce the satisfaction of collecting hair.

Important audio categories:

- Equipment operation.
- Hair suction.
- Hair disposal.
- Currency earned.
- Upgrade purchases.
- Door unlocking.
- Environmental ambience.
- Dog barking.
- Dog movement.
- Boss encounter.
- Victory sequence.

Equipment audio should become increasingly exaggerated and satisfying.

The golden retriever should have recognizable character sounds.

Avoid overloading the experience with constant audio.

---

# 16. ART AND ASSET PIPELINE

## 16.1 Blender

Use Blender for custom 3D modeling and animation.

Primary custom assets:

- Golden retriever.
- Collection equipment.
- Specialized futuristic equipment.
- Hair pile meshes.
- Special effects meshes.
- Unique environmental objects.

## 16.2 Unity

Use Unity for:

- Scene composition.
- Materials.
- Lighting.
- Physics.
- Animation controllers.
- Particle effects.
- Game logic.
- UI.
- Builds.

## 16.3 Asset Strategy

Use commercially licensed asset packs where appropriate for:

- Furniture.
- House components.
- Generic interior objects.
- Decorative objects.

Invest custom art effort in the dog, equipment, hair piles, and unique effects.

Maintain consistent stylized proportions, materials, and visual language.

Do not allow asset creation to delay the first playable prototype.

---

# 17. PROJECT ARCHITECTURE

Recommended directory structure:

```text
Assets/
├── Art/
│   ├── Characters/
│   │   └── GoldenRetriever/
│   ├── Equipment/
│   ├── Environment/
│   ├── Materials/
│   └── VFX/
├── Audio/
├── Prefabs/
├── Scenes/
│   ├── MainMenu/
│   ├── Prototype/
│   ├── MainHouse/
│   └── BossArena/
├── ScriptableObjects/
│   ├── Equipment/
│   ├── Upgrades/
│   ├── Rooms/
│   └── Economy/
├── Scripts/
│   ├── Core/
│   ├── Player/
│   ├── Collection/
│   ├── Hair/
│   ├── Equipment/
│   ├── Container/
│   ├── Economy/
│   ├── Upgrades/
│   ├── Environment/
│   ├── Characters/
│   ├── Boss/
│   ├── Persistence/
│   ├── UI/
│   ├── Audio/
│   └── Steam/
└── Settings/
```

Avoid monolithic scripts.

Recommended system boundaries:

- GameManager.
- PlayerController.
- PlayerInteraction.
- CollectionSystem.
- HairWorldSystem.
- EquipmentSystem.
- ContainerSystem.
- EconomySystem.
- UpgradeSystem.
- EnvironmentProgressionSystem.
- GoldenRetrieverController.
- BossController.
- SaveSystem.
- UIController.

Recommended interfaces:

- ICollectible.
- ICollectionTool.
- IInteractable.
- IUpgrade.
- ISaveable.

Use interfaces where they provide meaningful extensibility rather than introducing abstractions unnecessarily.

Use ScriptableObjects for static configuration.

Keep runtime state separate from configuration assets.

---

# 18. DEVELOPMENT ROADMAP

Development must proceed in independently playable milestones.

Do not attempt to build the entire game before validating the foundational mechanics.

## PHASE 0: PROJECT FOUNDATION

Objectives:

- Create Unity project.
- Configure URP.
- Configure input.
- Establish Git repository.
- Establish directory structure.
- Configure basic scene.
- Implement first-person movement.

Acceptance criteria:

- Project builds successfully.
- Player can move and look around.
- Basic collision works.
- Controls are configurable.
- Project structure is established.

## PHASE 1: GRAYBOX GAMEPLAY PROTOTYPE

This is the highest-priority milestone.

Create one large rectangular room using primitive geometry.

Include:

- Floor.
- Walls.
- Ceiling.
- Placeholder hair piles.
- Player.
- Tweezers.
- Vacuum.
- Container.
- Garbage bin.
- Pantry.

Implement:

- Hair zone model.
- Targeted collection.
- Area collection.
- Container capacity.
- Hair deposit.
- Currency.
- Pantry purchasing.
- Equipment switching.
- Visual hair reduction.
- Basic HUD.
- Local save/load.

Acceptance criteria:

A player can:

1. Start the game.
2. Move around.
3. Collect hair using tweezers.
4. Fill a container.
5. Deposit hair.
6. Earn currency.
7. Purchase a vacuum.
8. Collect hair significantly faster.
9. See the environment become cleaner.
10. Save and reload progress.

Do not proceed to extensive environmental development until this loop works.

## PHASE 2: PROGRESSION SYSTEMS

Implement:

- All equipment tiers.
- Container upgrades.
- Upgrade economy.
- Equipment-specific collection behavior.
- Room cleanliness.
- Door unlocking.
- Overall cleanliness.
- Timer.
- Speed-run tracking.
- Dog progression state model.

Acceptance criteria:

The player can progress through the complete equipment and upgrade framework.

All relevant state is configurable.

The game can be balanced without rewriting gameplay code.

## PHASE 3: HOUSE ENVIRONMENT

Implement:

- Full connected house layout.
- Room-specific hair zones.
- Environmental barriers.
- Unlockable doors.
- Furniture.
- Visual hair variations.
- Environmental cleanliness transitions.

Acceptance criteria:

The house is navigable and progressively cleanable.

The player can move through the intended progression path.

## PHASE 4: GOLDEN RETRIEVER

Implement:

- Dog character model.
- Rigging.
- Animation controller.
- Character stages.
- Expression changes.
- Authored appearance locations.
- Background appearances.
- Audio.
- Progression triggers.

Acceptance criteria:

The dog appears throughout the campaign and visibly changes personality as the house becomes clean.

## PHASE 5: FINAL BOSS

Implement:

- Boss introduction.
- Fur blast.
- Fur barrier.
- Repositioning.
- Final extraction.
- Encounter state tracking.
- Completion conditions.
- Victory sequence.

Acceptance criteria:

The encounter is fully completable using normal campaign progression.

The boss integrates with the existing collection framework.

## PHASE 6: POLISH

Implement:

- Final art direction.
- Lighting.
- Materials.
- Particle effects.
- Equipment animations.
- Audio.
- Environmental details.
- UI polish.
- Performance optimization.

Acceptance criteria:

The game feels cohesive and visually complete.

## PHASE 7: STEAM INTEGRATION

Implement:

- Steam initialization.
- Achievements.
- Steam Cloud.
- Leaderboards.
- Overlay support.
- Application lifecycle handling.
- Packaging.
- Testing.

Acceptance criteria:

The game runs through Steam, maintains saves, and supports its advertised Steam features.

## PHASE 8: BALANCING AND RELEASE

Implement:

- Full campaign playtesting.
- Economy tuning.
- Difficulty tuning.
- Speed-run validation.
- QA.
- Performance testing.
- Release build.
- Store assets.
- Release checklist.

Acceptance criteria:

The first-time campaign can be completed in approximately 90–120 minutes.

---

# 19. GAME BALANCING

The following values are placeholders, not final balance commitments.

The entire game must be configurable.

Centralized configuration must include:

- Total hair quantity.
- Hair value.
- Equipment purchase costs.
- Equipment collection rates.
- Collection radii.
- Container capacities.
- Upgrade costs.
- Upgrade multipliers.
- Room hair distributions.
- Room unlock thresholds.
- Player movement speed.
- Boss difficulty.

Target playtime:

| Campaign stage | Target elapsed time |
|---|---:|
| Introduction | 0–5 minutes |
| Early game | 5–20 minutes |
| Mid game | 20–45 minutes |
| Advanced game | 45–70 minutes |
| Endgame | 70–100 minutes |
| Final encounter and victory | 100–120 minutes |

These milestones should be measured during playtesting.

Avoid artificial time gates or mandatory waiting periods.

If the player spends too much time returning to the garbage bin, improve capacity or collection efficiency.

If players cannot afford the next meaningful upgrade, revisit the economy.

If equipment upgrades do not create noticeable changes, revisit their behavior and presentation.

---

# 20. PERFORMANCE REQUIREMENTS

Initial target:

- 60 FPS at 1080p on a reasonable midrange gaming PC.
- Stable first-person movement.
- No significant frame spikes during collection.
- Efficient rendering of hair.
- Controlled particle counts.
- Reasonable memory usage.
- No unnecessary runtime object creation.

Use:

- Object pooling.
- Mesh reuse.
- GPU instancing where appropriate.
- LODs.
- Efficient collision geometry.
- Controlled effect lifetimes.

Do not optimize prematurely.

Profile actual bottlenecks.

---

# 21. TESTING REQUIREMENTS

Test the following systems independently:

### Collection
- Valid collection.
- Invalid targets.
- Collection range.
- Collection rate.
- Container capacity.
- Hair exhaustion.

### Economy
- Deposits.
- Payout calculations.
- Purchase validation.
- Insufficient currency.
- Duplicate purchase prevention.

### Progression
- Room cleanliness.
- Door unlocks.
- Equipment unlocks.
- Dog stage progression.
- Boss prerequisites.

### Persistence
- Save.
- Load.
- Autosave.
- Corrupt save handling.
- Schema migration.
- Backup recovery.

### Timer
- Pause.
- Resume.
- Save/load.
- Session transitions.
- Speed-run eligibility.

### Boss
- Phase progression.
- Attack behavior.
- Collection interactions.
- Completion.
- Save/load recovery.

---

# 22. DEVELOPMENT GUIDELINES FOR CODING AGENTS

These instructions apply to all AI coding agents working on the project.

1. Read this entire specification before implementing features.
2. Treat this document as the authoritative game design reference.
3. Do not attempt to implement the entire game in one pass.
4. Follow the development roadmap in order.
5. Prioritize a working playable prototype.
6. Use primitive geometry and placeholder assets initially.
7. Keep systems modular and maintainable.
8. Use configuration assets for balance values.
9. Do not hardcode equipment or room progression throughout gameplay scripts.
10. Do not introduce AWS or mandatory networking.
11. Do not introduce multiplayer functionality.
12. Do not simulate individual hair strands.
13. Preserve the ability to save and restore game progress.
14. Write tests for important gameplay calculations.
15. Do not introduce unnecessary frameworks or dependencies.
16. Avoid creating placeholder functionality that is disconnected from the actual game systems.
17. Maintain clear documentation of architectural decisions.
18. Ensure the project compiles after each meaningful implementation milestone.
19. Do not silently change established game design decisions.
20. If a design decision materially conflicts with technical requirements, document the issue and recommend a solution before making a significant architectural change.

## Initial Agent Instructions

Begin with Phase 0 and Phase 1 only.

Do not start building the complete house.

Do not spend time producing final art assets.

Do not implement Steam or AWS integration.

The first deliverable must be a playable graybox prototype that demonstrates the complete collection, disposal, currency, purchasing, and progression loop.

The prototype should use the same underlying hair-zone architecture intended for the final game.

Once Phase 1 acceptance criteria are met, document the implementation and move to Phase 2.

---

# 23. DEFINITION OF A COMPLETE GAME

The game is considered complete when:

- The player can start a new campaign.
- The player can explore the connected house.
- All rooms can be progressively unlocked.
- All equipment tiers function.
- Containers and upgrades function.
- Hair can be collected and deposited.
- The economy is balanced.
- The house visibly transitions from filthy to clean.
- The golden retriever appears throughout the campaign.
- The dog's expressions and behavior evolve.
- The final boss encounter is completable.
- The house can be completely cleaned.
- The victory sequence plays.
- Campaign progress persists across sessions.
- Speed-run timing works.
- Steam integration functions.
- Performance meets target requirements.

**The ultimate objective:**

Take a house completely buried in golden retriever hair, start with a pair of tweezers, and turn it into a perfectly clean home while defeating the furry mastermind responsible.


