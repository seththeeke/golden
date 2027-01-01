# Final Boss

Status: Approved, 2027-01-01.

Builds the end of the game: Goldie's room and the final battle against Goldie, the golden retriever. Goldie's door carries a sign on a rope hook and stays locked until 80% of the level is clean; at 80% the sign drops and the door opens with E. Behind it a short passage leads into a barn that is bigger on the inside: a 50 by 50 m dog house with a vaulted roof, plank walls and one giant dog bed in the middle. Pressing E at the bed starts the battle. Goldie strolls in through a dog flap, looks at the player and barks, and three timed phases follow, each won by cleaning every pile of boss hair before its timer ends: Phase 1, Goldie runs laps dropping clumps; Phase 2, Goldie grows to three times her size and digs holes that well up with hair; Phase 3, Goldie grows to six times her size inside a purple storm cloud and hurls five waves of hairballs that land as blocking mounds. Running out of time in any phase fades the screen and puts the player outside Goldie's door, with nothing lost; every attempt starts at Phase 1. Winning Phase 3 shrinks Goldie back to normal; she rolls over and concedes, the screen fades to white, and the game ends on a last shot of Goldie asleep in her bed, with skippable credits and the campaign's stats. The save is marked complete, and the end screen offers a new game. The fight is a fixed script over a seeded random source, in `Golden.Core`, so the balance simulator plays it. Boss hair is collected with the player's own tools and skips the container. The battle is built first in the playground, behind a door in the north room, and then in the house, behind `DoorDogBedroom`.

## 1. Dependencies

| Leg | Provides | Used as |
|---|---|---|
| `ARC-1` | `IGameEvents` | `IDisposable Subscribe<T>(Action<T> handler) where T : class`, `void Publish<T>(T gameEvent) where T : class` |
| `ARC-1` | `IRandom` | `int Next(int minInclusive, int maxExclusive)`, `double NextDouble()` |
| `ARC-1` | `GameSession` | `GameSession(GameDefinition definition, GameState state, GameServices services)`, `void Tick(double deltaSeconds)`, `bool Paused { get; set; }`, `GameServices Services { get; }` |
| `ARC-1` | `GameState` | `double ActivePlaytimeSeconds { get; internal set; }`, `LifetimeStats Lifetime { get; }`, `static GameState CreateNew(GameDefinition definition, IClock clock, IRandom random)` |
| `ARC-1` | `LifetimeStats` | `double HairCollected { get; internal set; }` |
| `HAIR-1` | `HairWorld` | `double OverallCleanliness { get; }`, `void ZonesIntersecting(Vector3 center, double radiusMeters, List<ZoneId> results)`, `double Remaining(ZoneId zone)`, `double Remove(ZoneId zone, double amount)` |
| `HAIR-1` | `HairWorldDefinition` | `sealed record HairWorldDefinition(double BlockingThresholdFraction, double CleanEpsilonHair)` |
| `HAIR-1` | `ZoneId` | `ZoneId(string value)`, ids in the lowercase hyphenated id format |
| `HAIR-1` | `OverallCleanlinessChanged` | `sealed record OverallCleanlinessChanged(double Cleanliness)` |
| `HAIR-2` | `HairZoneRegistry` | `bool TryGetZone(Collider collider, out ZoneId zone)` |
| `COL-1` | `CollectionSystem` | `CollectionSystem(GameState state, HairWorld hair, ContainerSystem container, Loadout loadout, StatSheet stats, IGameEvents events, Func<bool> isPaused, EconomySystem? bank = null)`, `CollectionResult Collect(in CollectionRequest request)` |
| `COL-1` | `CollectionRequest` | `ZoneId? TargetZone { get; }`, `Vector3 AreaCenter { get; }` |
| `TOOL-3` | `BlackHoleSystem` | `BlackHoleSystem(GameState state, HairWorld hair, Loadout loadout, StatSheet stats, EconomySystem economy, IGameEvents events, Func<bool> isPaused)` |
| `DOOR-1` | `DoorDefinition` | `sealed record DoorDefinition(DoorId Id, string DisplayName, RoomId FromRoom, RoomId ToRoom, ZoneId? BlockedBy)` |
| `DOOR-1` | `DoorRefusal` | `NONE`, `ALREADY_OPEN`, `BLOCKED_BY_HAIR` |
| `DOOR-1` | `DoorSystem` | `DoorRefusal Check(DoorId door)`, `DoorRefusal Open(DoorId door)`, `bool IsOpen(DoorId door)` |
| `DOOR-2` | `DoorStation`, `DoorAuthoring` | `bool CanInteract(out string reason)`, `DoorDefinition ToDefinition()` |
| `ARC-1` | `LevelDefinition` | `sealed record LevelDefinition(LevelId Id, string DisplayName, string SaveSlot, Catalog<RoomId, RoomDefinition> Rooms, Catalog<ZoneId, HairZoneDefinition> Zones, EquipmentId StartingEquipmentId, ContainerId StartingContainerId, Catalog<DoorId, DoorDefinition> Doors)` |
| `SAVE-1` | `SaveMigrations` | `const int CurrentSchemaVersion` (1) |
| `SAVE-2` | `SaveSystem` | `void SaveNow(SaveTrigger trigger)`, `void StartOver()` |
| `INT-1` | `IInteractable` | `string Prompt { get; }`, `bool CanInteract(out string reason)`, `void Interact()` |
| `HUD-1` | `HudController` | `void SetPrompt(string? text, bool usable)` |
| `HUD-1` | `GameText` | `static string InteractPrompt(string prompt)`, `const string OpenDoor` |
| `PLR-1` | `PlayerMotor` | `void Teleport(Vector3 position)`, `Vector3 Velocity { get; }` |
| `PG-2` | `PlayerLook` | `void SetAim(float yawDegrees, float pitchDegrees)` |
| `PLR-4` | `PlayerInputReader` | `void OpenUi(object owner)`, `void CloseUi(object owner)` |
| `HUD-2` | `IDevCommand`, `DevContext` | `string Group { get; }`, `string Name { get; }`, `void Execute(DevContext context)`; `record DevContext(GameSession Session, Camera ViewCamera, GameRoot Root, DevPanel Panel)` |
| `SND-1` | `AudioCueId`, `PlaceholderClipFactory` | One generated placeholder clip per cue |
| `DOOR-2` | `PlaygroundBuilder` | `NorthRoom` (`north-room`), the north room inside x -10 to 10 and z 10.5 to 24.5 |
| `HOUSE-18` | `DoorDogBedroom` | The fixed placeholder door in the east hall's east wall (x 35.2) at z 2.9 |

## 2. Scope

1. The door gate: a door that stays locked until the level's overall cleanliness reaches a required fraction, and Goldie's sign.
2. Boss hair: piles the battle creates and removes, collected with the player's tools and never entering the container.
3. The encounter: the intro, three phases, losing, winning, the concession and attempt counting, all in `Golden.Core`.
4. Campaign completion: the complete flag, the stopped campaign timer, save schema 2, the final scene, the credits and the end screen.
5. Goldie's room: the arena, its passage and portal, the dog bed, the gray-box Goldie, the storm cloud, the HUD panel and the sounds, in the playground and in the house.
6. Out of scope: Blender models of the sign, the barn and Goldie (`26-house-art.md` and the Phase 4 character spec), Goldie's mood stages and appearances elsewhere in the house (Phase 2 dog spec), the main menu (`21-menus-and-settings.md`; until it lands, the end screen stands in for it), house-wide hair outside the Great Room and room unlocks (`18-rooms-and-unlocks.md`), and tuning the battle's values (`22-balance-simulator.md`).

## 3. Rules

### 3.1 The Door Gate

1. `DoorDefinition` gains `double RequiredCleanliness`, default 0. A door with a required cleanliness above 0 is gated.
2. `DoorSystem.Check` returns `HOUSE_NOT_CLEAN` for a closed gated door while `HairWorld.OverallCleanliness` is below its `RequiredCleanliness`. `BLOCKED_BY_HAIR` is checked first. An open gated door stays open for the rest of the game, like every door.
3. `DoorSystem` publishes `DoorGateReached(DoorId)` once per session for each closed gated door, when overall cleanliness first reaches its required fraction, and never for a door that starts the session already reached.
4. Goldie's door is the level's one gated door, with `RequiredCleanliness` 0.80. Overall cleanliness counts only the level's hair zones; boss hair never counts.
5. Looking at Goldie's door or its sign while the door refuses with `HOUSE_NOT_CLEAN` shows the reason in the interaction prompt, two lines, the percentage whole and floored: `Clean 80% of the house to get access to Goldie's room` and `64% clean`.
6. At `DoorGateReached`, the sign drops from its rope hook to the floor with the `SIGN_DROP` cue, and the prompt reads `E  Open door`. A session that starts with the gate reached shows the sign already on the floor.

### 3.2 Goldie's Room

1. Goldie's door opens onto a passage 3 m wide and 4 m long. Walking into the portal at the passage's end fades the screen to black over 0.3 s, moves the player to the arena's entrance facing the bed, and fades back in over 0.3 s. The arena's exit portal, behind the entrance, does the same in reverse to the passage.
2. The arena sits 200 m below the level's floor, out of sight of every room. It is a barn 50 by 50 m inside: a straw floor, plank walls 8 m high, a gable roof with its ridge 20 m above the floor running north to south, rafters every 5 m, a high window in each gable, and a dog flap 2 m wide in the wall opposite the entrance.
3. The arena is lit only by its own fixed lights: a warm spot light through each gable window onto the floor and a dim warm fill, with the rafters in shadow. No light changes during the battle.
4. The arena holds only the dog bed: an oval 8 by 6 m and 1.2 m high at the arena's center. The bed blocks movement. Goldie is not in the arena until the battle starts.
5. The arena is the room `goldies-room`. It holds no level hair zones, no garbage bin and no pantry.
6. Within `BedReachMeters` of the bed, with no battle running, the interaction prompt reads `E  Begin the final battle`. Pressing E starts an attempt (rule 3.4.1).
7. While an attempt runs, a gate closes the arena's exit portal and the arena's entrance; it opens again when the attempt ends.

### 3.3 Boss Hair

1. Boss hair lives in `BossHair`, apart from `HairWorld`. Each boss pile has a `ZoneId` of the form `boss-<n>`, with `n` counting up from 1 across the session, a center, a radius, the hair it started with, its remaining hair and a kind: `CLUMP`, `HOLE` or `MOUND`.
2. `CLUMP` and `HOLE` piles never block movement. A `MOUND` blocks movement while its remaining fraction is at or above `HairWorldDefinition.BlockingThresholdFraction`; its collider is a cylinder of its radius, 3 m high.
3. `CollectionSystem` collects boss hair with the rules for level hair: a targeted tool takes from the targeted boss pile, an area tool shares its amount over every level zone and boss pile in its area, and a zone-clearing tool empties them. A black hole takes boss hair in its radius the same way.
4. Boss hair never enters the container. A collection whose candidates are all boss piles never returns `CONTAINER_FULL`, and hair taken from boss piles adds to `LifetimeStats.BossHairCollected`, not to `HairCollected`, the container or coins. A banking tool banks no coins for boss hair.
5. Remaining hair below `CleanEpsilonHair` after a removal becomes 0, and the pile is removed with `BossPileCleared`.
6. An attempt's end removes every boss pile with `BossHairCleared`.

### 3.4 The Encounter

1. `BossEncounter.TryBegin(Vector3 player)` starts an attempt when no attempt runs, the campaign is not complete and the player is within `BedReachMeters` of the bed. It adds 1 to `GameState.Boss.Attempts`, publishes `BossAttemptStarted(int attempt)` and enters `INTRO`.
2. Each attempt runs these steps in order. Goldie's pose (position, facing, scale and action) is simulation state that the scene reads.

   | Step | Length | Goldie | The player |
   |---|---|---|---|
   | `INTRO` | `StrollSeconds` (4), `LookSeconds` (2), `BarkSeconds` (2) | Enters through the dog flap and walks toward the player, stops and faces the player, barks (`BOSS_BARK`) | Looks around, cannot move |
   | `RUN` | Phase 1 timer | Runs routes, drops clumps, then pants by the bed | Moves and collects |
   | `GROW` | `GrowSeconds` (3) | Walks to the arena's center, grows to `DigScale` (3) and barks | Looks around, cannot move |
   | `DIG` | Phase 2 timer | Bounds to each hole as it opens and digs | Moves and collects |
   | `RAGE` | `RageSeconds` (3) | Grows to `StormScale` (6) at the center; the storm cloud forms; roars (`BOSS_ROAR`) | Looks around, cannot move |
   | `STORM` | Phase 3 timer | Stands in the cloud at the center, turning to face the player, hurling waves | Moves and collects |
   | `CONCEDE` | `ConcedeSeconds` (6) | The cloud fades, Goldie shrinks to normal over 2 s, lies down, rolls over belly up and whimpers (`BOSS_WHIMPER`) | Looks around, cannot move |

3. On an attempt after the first, pressing E during `INTRO` skips to the end of the bark. The prompt reads `E  Skip` during a skippable intro.
4. Each phase's timer starts when the phase starts and counts down. A phase is won when every boss pile is cleared and the phase has no more piles to create. Winning a phase publishes `BossPhaseWon(int phase)` and starts the next step. Winning Phase 3 enters `CONCEDE`.
5. A phase is lost when its timer reaches 0 before it is won. Losing publishes `BossAttemptLost(int phase)`, clears boss hair, ends the attempt and returns the encounter to `IDLE`. The scene fades to black over 0.5 s, moves the player to the level's kick-out point outside Goldie's door, facing the door, and fades back in over 0.5 s.
6. Goldie never blocks movement. During `RAGE` and `STORM` the storm cloud, a cylinder of `CloudRadiusMeters` (6) around the arena's center and 20 m high, blocks movement.
7. The encounter ticks inside `GameSession.Tick`, after collection, so pausing pauses the battle. The scene reports the player's position and velocity to `BossEncounter.SetPlayer` every frame before the tick.
8. The encounter is never saved. A game loaded from a save starts with no attempt running, at the level's start.
9. Every random choice of an attempt comes from `GameServices.Random`, in the order the rules below state them.

### 3.5 Phase 1: The Run

1. Goldie follows one of the level's routes, a closed loop of floor points, at `RunSpeedMetersPerSecond` (9). Every `RouteChangeSeconds` (6) she switches to a route chosen at random from the others, starting at its point nearest to her.
2. For the first `DropSeconds` (30) of the phase, she drops `ClumpCount` (40) clumps evenly spaced in time, the first at 0 s: each a `CLUMP` of `ClumpHair` (6) hair and `ClumpRadiusMeters` (0.4) at her position on the floor.
3. After the last drop she runs to the bed's edge nearest to her and pants there until the phase ends.
4. The Phase 1 timer is `RunTimeLimitSeconds` (90).

### 3.6 Phase 2: The Dig

1. A hole opens every `HoleIntervalSeconds` (9) from the phase's start, at most `MaxActiveHoles` (3) at a time, `HoleCount` (12) in all. When three holes are open, the next opens `HoleIntervalSeconds` after one of them is cleared or overflows.
2. Each hole is a `HOLE` of `HoleRadiusMeters` (0.8) at a random floor point within `DigRadiusMeters` (20) of the arena's center, at least 4 m from the bed's edge, from every open hole and mound, and from the player. Goldie bounds to the point and digs there as it opens.
3. A hole starts with `HoleStartHair` (10) hair and gains `HoleGrowthHairPerSecond` (2) while open. Collection from a hole takes from its current amount.
4. A hole whose hair reaches `HoleOverflowHair` (40) overflows: it is removed and a `MOUND` of `MoundHair` (40) hair and `DigMoundRadiusMeters` (1.4) takes its place.
5. The Phase 2 timer is `DigTimeLimitSeconds` (120).

### 3.7 Phase 3: The Storm

1. A wave starts at 0 s and every `WaveIntervalSeconds` (20), `WaveCount` (5) in all.
2. Each wave launches `HairballsPerWave` (15) hairballs from Goldie, spread evenly over `LaunchSpreadSeconds` (2), with the `HAIRBALL_LAUNCH` cue. Each flies for `FlightSeconds` (0.8) in an arc, publishing `HairballLaunched(int id, Vector3 from, Vector3 to, double flightSeconds)`.
3. The first `ceil(HairballsPerWave * AimedFraction)` hairballs of a wave (`AimedFraction` 0.5) aim at the player's position plus the player's velocity times `LeadSeconds` (1.0), moved by a random offset within `AimJitterMeters` (2.5). The rest aim at random floor points within `StormRadiusMeters` (22) of the arena's center. Every target lies outside the cloud and the bed, moved radially outward onto the nearest allowed point.
4. A hairball lands with `HAIRBALL_LAND` and creates a `MOUND` of `StormMoundHair` (14) hair and `StormMoundRadiusMeters` (0.9) at its target. A player within `HitRadiusMeters` (1.0) of the target when it lands is splatted: `PlayerSplatted` is published, fur covers the screen for `SplatSeconds` (2) with the `SPLAT` cue, and nothing else happens.
5. Mounds stay across waves. The phase is won when the fifth wave has landed and every boss pile is cleared.
6. The Phase 3 timer is `StormTimeLimitSeconds` (150).

### 3.8 The HUD in the Battle

1. While an attempt runs, the HUD's container line is replaced by the battle panel: `Phase 1 of 3`, the timer as `m:ss` rounded up, and `<n> piles left`, the number of boss piles. During the storm a third line reads `Wave <k> of 5`, counting waves launched.
2. During `INTRO`, `GROW`, `RAGE` and `CONCEDE` the panel shows the phase line only.
3. The timer turns red at 10 s left.

### 3.9 Victory and the End

1. When `CONCEDE` ends, the campaign is complete: `GameState.Boss.CampaignComplete` becomes true, `BossVictory` is published and the game saves at once with trigger `VICTORY`. From then on `GameSession.Tick` adds no playtime; the campaign time is the playtime when Goldie began to concede.
2. The screen fades to white over 2 s with the `VICTORY_RISE` cue. The view moves to the level's final shot, a fixed camera; Goldie lies asleep in her bed at the level's final bed point. The player cannot move or look.
3. After 3 s, the title card `The house is clean.` fades in for 4 s and out. The credits then roll over the final shot for 30 s, ending with the campaign's stats: `Campaign time <h:mm:ss>`, `Hair collected <n>` (level and boss hair, whole, with thousands separators) and `Final battle attempts <n>`.
4. From 3 s into the credits, Esc skips to their end, with the prompt `Esc  Skip`.
5. After the credits, the end screen shows over the final shot: the title `Golden`, the three stat lines, and two buttons, `New Game`, which runs `SaveSystem.StartOver` and reloads the scene, and `Quit`, which saves and quits.
6. Loading a save whose campaign is complete shows the final shot and the end screen at once, with no credits. The player never plays that save again.

### 3.10 Save Schema 2

1. `SaveMigrations.CurrentSchemaVersion` becomes 2. Schema 2 adds `boss` with `attempts` (int, at least 0) and `campaignComplete` (bool), and `lifetime.bossHairCollected` (number, at least 0).
2. Migrating a schema 1 document adds `boss` with 0 attempts and `campaignComplete` false, and `bossHairCollected` 0.
3. The validator replaces a negative or missing `attempts` with 0 and a negative or missing `bossHairCollected` with 0, logging each repair, following `docs/specs/09-persistence.md` rule 3.3.

## 4. Types

```csharp
// Scripts/Core/Boss/BossPileKind.cs
public enum BossPileKind { CLUMP, HOLE, MOUND }

// Scripts/Core/Boss/BossStep.cs
public enum BossStep { IDLE, INTRO, RUN, GROW, DIG, RAGE, STORM, CONCEDE }

// Scripts/Core/Boss/GoldieAction.cs
public enum GoldieAction { HIDDEN, STROLL, LOOK, BARK, RUN, PANT, GROW, BOUND, DIG, ROAR, HURL, SHRINK, BELLY_UP, ASLEEP }

// Scripts/Core/Boss/GoldiePose.cs
public readonly record struct GoldiePose(Vector3 Position, double FacingRadians, double Scale, GoldieAction Action);

// Scripts/Core/Boss/BossPile.cs
public sealed class BossPile
{
    public ZoneId Id { get; }
    public BossPileKind Kind { get; }
    public Vector3 Center { get; }
    public double RadiusMeters { get; }
    public double InitialHair { get; }
    public double RemainingHair { get; internal set; }
    public bool IsBlocking { get; }
}

// Scripts/Core/Boss/BossHair.cs
public sealed class BossHair
{
    public BossHair(HairWorldDefinition rules, GameState state, IGameEvents events);
    public IReadOnlyList<BossPile> Piles { get; }
    public bool Contains(ZoneId zone);
    public double Remaining(ZoneId zone);
    public double Remove(ZoneId zone, double amount);
    public void PilesIntersecting(Vector3 center, double radiusMeters, List<ZoneId> results);
    internal BossPile Add(BossPileKind kind, Vector3 center, double radiusMeters, double hair);
    internal void Grow(ZoneId zone, double hair);
    internal void ClearAll();
}

// Scripts/Core/Boss/BossRefusal.cs
public enum BossRefusal { NONE, NO_BOSS, RUNNING, COMPLETE, TOO_FAR }

// Scripts/Core/Boss/BossEncounter.cs
public sealed class BossEncounter
{
    public BossEncounter(GameDefinition definition, GameState state, BossHair hair, IRandom random, IGameEvents events);
    public BossStep Step { get; }
    public int Phase { get; }                       // 1 to 3 while an attempt runs, else 0
    public double TimeRemainingSeconds { get; }     // the running phase's timer, else 0
    public int WavesLaunched { get; }
    public GoldiePose Goldie { get; }
    public bool CanSkipIntro { get; }
    public bool MovementLocked { get; }             // INTRO, GROW, RAGE, CONCEDE
    public BossRefusal Check(Vector3 player);
    public BossRefusal TryBegin(Vector3 player);
    public void SkipIntro();
    public void SetPlayer(Vector3 position, Vector3 velocity);
    public void Tick(double deltaSeconds);
    public void DevBegin(int phase);
    public void DevWinPhase();
    public void DevLosePhase();
}

// Scripts/Core/Boss/BossState.cs
public sealed class BossState
{
    public int Attempts { get; internal set; }
    public bool CampaignComplete { get; internal set; }
}

// Scripts/Core/Boss/BossDefinition.cs
public sealed record BossDefinition(
    DoorId Door, RoomId ArenaRoom, double RequiredCleanliness,
    Vector3 ArenaCenter, Vector3 BedCenter, Vector3 BedHalfExtents, double BedReachMeters,
    Vector3 DogFlap, Vector3 KickOutPoint, double KickOutYawDegrees,
    Vector3 FinalBedPoint, Vector3 FinalShotPosition, Vector3 FinalShotEulerDegrees,
    BossIntroDefinition Intro, BossRunDefinition Run, BossDigDefinition Dig, BossStormDefinition Storm,
    double CloudRadiusMeters, double ConcedeSeconds);

public sealed record BossIntroDefinition(double StrollSeconds, double LookSeconds, double BarkSeconds, double GrowSeconds, double RageSeconds);
public sealed record BossRunDefinition(double TimeLimitSeconds, double SpeedMetersPerSecond, double RouteChangeSeconds, double DropSeconds, int ClumpCount, double ClumpHair, double ClumpRadiusMeters, IReadOnlyList<IReadOnlyList<Vector3>> Routes);
public sealed record BossDigDefinition(double TimeLimitSeconds, double Scale, double IntervalSeconds, int MaxActiveHoles, int HoleCount, double HoleRadiusMeters, double DigRadiusMeters, double StartHair, double GrowthHairPerSecond, double OverflowHair, double MoundHair, double MoundRadiusMeters);
public sealed record BossStormDefinition(double TimeLimitSeconds, double Scale, int WaveCount, double WaveIntervalSeconds, int HairballsPerWave, double LaunchSpreadSeconds, double FlightSeconds, double AimedFraction, double LeadSeconds, double AimJitterMeters, double StormRadiusMeters, double MoundHair, double MoundRadiusMeters, double HitRadiusMeters, double SplatSeconds);

// Events, Scripts/Core/Boss/
public sealed record DoorGateReached(DoorId Door);
public sealed record BossAttemptStarted(int Attempt);
public sealed record BossStepChanged(BossStep Step);
public sealed record BossPhaseWon(int Phase);
public sealed record BossAttemptLost(int Phase);
public sealed record BossPileAdded(ZoneId Pile, BossPileKind Kind, Vector3 Center, double RadiusMeters, double Hair);
public sealed record BossPileChanged(ZoneId Pile, double RemainingFraction);
public sealed record BossPileCleared(ZoneId Pile);
public sealed record BossHairCleared();
public sealed record HairballLaunched(int Id, Vector3 From, Vector3 To, double FlightSeconds);
public sealed record HairballLanded(int Id, ZoneId Mound);
public sealed record PlayerSplatted();
public sealed record BossVictory(double CampaignSeconds);
```

Changed types:

1. `DoorDefinition` gains `double RequiredCleanliness = 0` as its last parameter. `DoorRefusal` gains `HOUSE_NOT_CLEAN`.
2. `LevelDefinition` gains `BossDefinition? Boss = null` as its last parameter.
3. `GameState` gains `BossState Boss { get; }`; `LifetimeStats` gains `double BossHairCollected { get; internal set; }`.
4. `GameSession` gains `BossHair BossHair { get; }` and `BossEncounter Boss { get; }`, built after `Hair` and passed to `CollectionSystem` and `BlackHoleSystem` as a new last constructor parameter `BossHair? bossHair = null`. `Tick` ticks `Boss` after `BlackHoles` and adds playtime only while the campaign is not complete.
5. `SaveTrigger` gains `VICTORY`.
6. `ConfigValidator` reports a boss whose door is not among the level's doors, when the level has doors (a level checked without its scene has none), whose required cleanliness is not above 0 and at most 1, whose run has no route or a route of fewer than three points, or any count, time, speed, hair or radius not above 0.

## 5. Configuration

Each level's boss is a `BossConfig` asset referenced by `LevelConfig.boss`; the playground's is `Assets/Config/Levels/PlaygroundBoss.asset` and the house's `Assets/Config/Levels/HouseBoss.asset`. Both hold the same values but for positions, which the builders write from the arena's placement (section 7).

| Asset | Field | Type | Playground value |
|---|---|---|---|
| `BossConfig` | `doorId` | `string` | `pg-door-goldie` (house: `house-door-goldie`) |
| `BossConfig` | `requiredCleanliness` | `float` | 0.80 |
| `BossConfig` | `bedReachMeters` | `float` | 2.5 m from the bed's edge |
| `BossConfig` | `strollSeconds`, `lookSeconds`, `barkSeconds` | `float` | 4, 2, 2 s |
| `BossConfig` | `growSeconds`, `rageSeconds`, `concedeSeconds` | `float` | 3, 3, 6 s |
| `BossConfig` | `runTimeLimitSeconds` | `float` | 90 s |
| `BossConfig` | `runSpeedMetersPerSecond` | `float` | 9 m/s |
| `BossConfig` | `routeChangeSeconds` | `float` | 6 s |
| `BossConfig` | `dropSeconds` | `float` | 30 s |
| `BossConfig` | `clumpCount` | `int` | 40 |
| `BossConfig` | `clumpHair`, `clumpRadiusMeters` | `float` | 6 hair, 0.4 m |
| `BossConfig` | `routes` | `RouteEntry[]` | Three loops around the bed (section 7.3) |
| `BossConfig` | `digTimeLimitSeconds` | `float` | 120 s |
| `BossConfig` | `digScale` | `float` | 3 |
| `BossConfig` | `holeIntervalSeconds` | `float` | 9 s |
| `BossConfig` | `maxActiveHoles`, `holeCount` | `int` | 3, 12 |
| `BossConfig` | `holeRadiusMeters`, `digRadiusMeters` | `float` | 0.8 m, 20 m |
| `BossConfig` | `holeStartHair`, `holeGrowthHairPerSecond`, `holeOverflowHair` | `float` | 10 hair, 2 hair/s, 40 hair |
| `BossConfig` | `digMoundHair`, `digMoundRadiusMeters` | `float` | 40 hair, 1.4 m |
| `BossConfig` | `stormTimeLimitSeconds` | `float` | 150 s |
| `BossConfig` | `stormScale` | `float` | 6 |
| `BossConfig` | `waveCount` | `int` | 5 |
| `BossConfig` | `waveIntervalSeconds`, `launchSpreadSeconds`, `flightSeconds` | `float` | 20 s, 2 s, 0.8 s |
| `BossConfig` | `hairballsPerWave` | `int` | 15 |
| `BossConfig` | `aimedFraction`, `leadSeconds`, `aimJitterMeters` | `float` | 0.5, 1.0 s, 2.5 m |
| `BossConfig` | `stormRadiusMeters`, `cloudRadiusMeters` | `float` | 22 m, 6 m |
| `BossConfig` | `stormMoundHair`, `stormMoundRadiusMeters` | `float` | 14 hair, 0.9 m |
| `BossConfig` | `hitRadiusMeters`, `splatSeconds` | `float` | 1.0 m, 2 s |

`22-balance-simulator.md` replaces these values with ones the tool a player owns at 80% cleanliness beats with 25% of each timer to spare.

## 6. Unity Components

| Component | Assembly | File | Does |
|---|---|---|---|
| `GoldieDoorSign` | `Golden.Runtime` | `Scripts/Runtime/Boss/GoldieDoorSign.cs` | An `IInteractable` on the sign and on Goldie's door's `DoorStation`: while `Doors.Check` is `HOUSE_NOT_CLEAN`, returns false from `CanInteract` with the two-line reason of rule 3.1.5 |
| `ArenaPortal` | `Golden.Runtime` | `Scripts/Runtime/Boss/ArenaPortal.cs` | A trigger that fades, teleports the player through `PlayerMotor.Teleport` and `PlayerLook.SetAim` to its destination, and fades in; ignored while its gate is closed |
| `DogBedStation` | `Golden.Runtime` | `Scripts/Runtime/Boss/DogBedStation.cs` | An `IInteractable` on the bed: prompt `Begin the final battle`, `Interact` calls `Boss.TryBegin`; during a skippable intro, prompt `Skip`, calling `Boss.SkipIntro` |
| `BossDriver` | `Golden.Runtime` | `Scripts/Runtime/Boss/BossDriver.cs` | Each frame calls `Boss.SetPlayer` with the player's position and `PlayerMotor.Velocity`; locks movement while `Boss.MovementLocked`; closes the arena gates while an attempt runs; on `BossAttemptLost`, fades and teleports the player to the kick-out point |
| `BossPileRegistry` | `Golden.Runtime` | `Scripts/Runtime/Boss/BossPileRegistry.cs` | Creates a pile object on `BossPileAdded` on layer `HairZoneAuthoring.HairLayer` with a collider the collection ray hits, a blocking cylinder for a blocking mound, and removes it on `BossPileCleared`; `TryGetZone` answers for boss piles beside `HairZoneRegistry` |
| `BossHudPanel` | `Golden.Runtime` | `Scripts/Runtime/Boss/BossHudPanel.cs` | Shows the battle panel of rule 3.8 in place of the container line |
| `EndSequence` | `Golden.Runtime` | `Scripts/Runtime/Boss/EndSequence.cs` | On `BossVictory`, or at load of a complete save, runs rule 3.9: fades, the final shot, the title card, the credits, the end screen and its buttons |
| `GoldieView` | `Golden.Presentation` | `Scripts/Presentation/Boss/GoldieView.cs` | Poses the gray-box Goldie from `Boss.Goldie` each frame: position, facing, scale and a pose per action |
| `BossPileView` | `Golden.Presentation` | `Scripts/Presentation/Boss/BossPileView.cs` | Draws each boss pile with the hair pile placeholder, scaled by remaining fraction; a hole as a dark ring with hair welling up |
| `StormCloudView` | `Golden.Presentation` | `Scripts/Presentation/Boss/StormCloudView.cs` | The purple cloud around Goldie during `RAGE` and `STORM`: a swirling particle column of the cloud's radius |
| `HairballView` | `Golden.Presentation` | `Scripts/Presentation/Boss/HairballView.cs` | Flies a hairball along its arc for each `HairballLaunched` |
| `SplatOverlay` | `Golden.Presentation` | `Scripts/Presentation/Boss/SplatOverlay.cs` | Covers the screen with fur for `SplatSeconds` on `PlayerSplatted`, fading out |
| `DoorSignView` | `Golden.Presentation` | `Scripts/Presentation/Boss/DoorSignView.cs` | Hangs the sign tilted 8 degrees on its hook; on `DoorGateReached` drops it to the floor over 0.5 s |

The audio cues `SIGN_DROP`, `BOSS_BARK`, `BOSS_ROAR`, `BOSS_WHIMPER`, `HAIRBALL_LAUNCH`, `HAIRBALL_LAND`, `SPLAT`, `BOSS_PHASE_WON` and `VICTORY_RISE` join `AudioCueId` with generated placeholder clips, routed from the events above.

## 7. Playground

1. The north room's north wall gains `pg-door-goldie`, `Goldie's Door`, at x 0, z 24.75, from `north-room` to `goldies-room`, gated at 0.80, with the sign on its south face, where the player approaches from the north room, and the passage north of it. The playground's passage casts no shadow, because it stands in the sun's path to the north room's north-east window.
2. `BossArenaBuilder.Build(Scene scene, Transform parent, Vector3 entrancePortal, Vector3 arenaCenter)` builds the arena of rule 3.2 with primitives and the materials `Straw.mat`, `BarnPlank.mat`, `BarnRafter.mat` and `DogBed.mat`. The playground's arena center is (0, -200, 60); its entrance is on the arena's south wall, facing north.
3. The three run routes are loops around the bed: a circle of radius 12 m, an ellipse of 20 by 14 m, and a figure-eight of two 8 m circles centered 9 m east and west of the bed, each as 16 points.
4. The level's kick-out point is (0, 0, 23.5), facing north; its final shot looks from (0, 1.7, 0) toward the pantry corner, with the final bed point 3 m in front of it. The house's are set in `BOSS-6`.
5. The gray-box Goldie is the house's placeholder dog of boxes, with no collider.
6. The developer panel gains a `Boss` group, in this order:
   1. `Go to Goldie's room`: teleports the player into the arena at its entrance, facing the bed, whatever the level's cleanliness.
   2. `Fight from Phase 1`, `Fight from Phase 2` and `Fight from Phase 3`: end any running attempt, teleport the player beside the bed (for Phase 3, 1 m outside the storm cloud, which covers the bed) and call `BossEncounter.DevBegin(phase)`, which starts an attempt at that phase's opening step with no intro, whatever the level's cleanliness. Phase 2 opens with `GROW` and Phase 3 with `RAGE`.
   3. `Win phase` and `Lose phase`: `DevWinPhase` clears boss hair and wins the running phase; `DevLosePhase` sets its timer to 0.
   4. `Set cleanliness to 80%`: removes level hair in zone id order until overall cleanliness is at least 0.80.
   5. `Complete campaign`: runs the victory of rule 3.9 at once.
7. A development player started with `-boss <phase>` runs `Fight from Phase <phase>` once the session starts, so a build opens straight into the fight.

## 8. Tests

| Tier | Class | Cases |
|---|---|---|
| Unit (EditMode) | `DoorGateTests` | A gated door refuses `HOUSE_NOT_CLEAN` below its required cleanliness and opens at it; `BLOCKED_BY_HAIR` wins over it; `DoorGateReached` fires once on crossing and never when the session starts past it; boss hair never changes overall cleanliness |
| Unit (EditMode) | `BossHairTests` | Ids count `boss-1` up; removal clamps, zeroes below the epsilon and clears the pile with its events; only a mound at or above the threshold blocks; `PilesIntersecting` lists piles with hair in id order; `ClearAll` removes every pile |
| Unit (EditMode) | `BossCollectionTests` | Targeted, area, zone-clearing and black hole collection take boss hair; none enters the container or coins, it adds to `BossHairCollected`, and a full container never denies it |
| Unit (EditMode) | `BossEncounterTests` | `Check` refusals; `TryBegin` counts attempts; the step order and lengths of rule 3.4.2; movement locks; the intro skips only after the first attempt; a phase won by clearing every pile; a phase lost at 0 s clears hair, ends the attempt and publishes the loss; pausing stops the battle; every attempt starts at Phase 1 |
| Unit (EditMode) | `BossRunTests` | 40 clumps over 30 s at Goldie's position; route changes every 6 s to another route; panting after the last drop |
| Unit (EditMode) | `BossDigTests` | Holes open every 9 s, at most 3 at once, 12 in all; placement keeps its distances; growth; overflow into a mound |
| Unit (EditMode) | `BossStormTests` | Five waves of 15 hairballs 20 s apart; aimed targets lead the player; every target lies outside the cloud and the bed; landing makes a mound; a hit publishes `PlayerSplatted` and changes nothing else |
| Unit (EditMode) | `BossDevTests` | `DevBegin` starts each phase at its opening step with no intro and no cleanliness check, counting an attempt; it ends a running attempt first; `DevWinPhase` and `DevLosePhase` win and lose the running phase; each throws for a phase outside 1 to 3 or with no attempt running |
| Unit (EditMode) | `VictoryTests` | Conceding completes the campaign, saves with `VICTORY` and stops playtime; a complete campaign refuses `TryBegin` |
| Unit (EditMode) | `SaveSchemaTwoTests` | Schema 1 migrates with defaults; schema 2 round-trips attempts, completion and boss hair; negative and missing values are repaired with a log |
| Unit (EditMode) | `BossConfigTests` | Both boss assets build the section 5 values and pass the validator; each validator rule of section 4 reports its problem |
| Unit (EditMode) | `BossSimulationTests` | A scripted player that walks to the nearest boss pile and collects it with the market's top tool beats every phase of the playground boss; one that never collects loses Phase 1 at 90 s |
| Functional (PlayMode) | `GoldieDoorTests` | Below 80% the prompt shows both sign lines and E does nothing; `Set cleanliness to 80%` drops the sign and the door opens; the passage portal moves the player into the arena facing the bed |
| Functional (PlayMode) | `BossBattleTests` | E at the bed begins; the player cannot move in the intro; the HUD panel replaces the container line; collecting clumps leaves the container unchanged; `Lose phase` puts the player outside Goldie's door; `Win phase` three times reaches the concession; `Go to Goldie's room` reaches the arena below 80%; each `Fight from Phase <n>` begins that phase beside the bed, Phase 3 just outside the cloud |
| Functional (PlayMode) | `EndSequenceTests` | Victory fades to the final shot, shows the title card and credits, skips on Esc after 3 s, and shows the end screen; `New Game` starts over; loading a complete save shows the end screen |

## 9. Legs

### BOSS-1: Door gate and boss hair

1. Requires: `TOOL-5`, `SAVE-4`.
2. Build: rules 3.1.1 to 3.1.4 and 3.3 in `Golden.Core`; `BossPileKind`, `BossPile`, `BossHair`, `DoorGateReached` and the pile events; the `DoorDefinition`, `DoorRefusal`, `LifetimeStats`, `CollectionSystem`, `BlackHoleSystem` and `GameSession` changes of section 4; `TestDefinitions.BossGame()`.
3. Tests: `DoorGateTests`, `BossHairTests`, `BossCollectionTests`.
4. Done when: the definition of done passes, with every gated file at 90% or more.
5. Playground check: None.

### BOSS-2: The encounter and completion

1. Requires: `BOSS-1`.
2. Build: rules 3.4 to 3.7, 3.9.1 and 3.10 in `Golden.Core`; `BossStep`, `GoldieAction`, `GoldiePose`, `BossState`, `BossDefinition` and its four phase records, `BossRefusal`, `BossEncounter` and the remaining events; the `LevelDefinition`, `GameState`, `GameSession`, `SaveTrigger`, `ConfigValidator` and save schema 2 changes.
3. Tests: `BossEncounterTests`, `BossRunTests`, `BossDigTests`, `BossStormTests`, `BossDevTests`, `VictoryTests`, `SaveSchemaTwoTests`.
4. Done when: the definition of done passes, with every gated file at 90% or more.
5. Playground check: None.

### BOSS-3: Goldie's room in the playground

1. Requires: `BOSS-2`.
2. Build: `BossConfig`, `RouteEntry`, `LevelConfig.boss` and `DefinitionBuilder` support; `PlaygroundBoss.asset`; `BossArenaBuilder` and section 7 in `PlaygroundBuilder`; `GoldieDoorSign`, `ArenaPortal`, `DogBedStation`, `BossDriver`, `BossPileRegistry`, `BossHudPanel`, `GoldieView`, `BossPileView` and `DoorSignView`; the `Boss` developer group and the `-boss` argument; the `SIGN_DROP`, `BOSS_BARK`, `BOSS_PHASE_WON` cues.
3. Tests: `BossConfigTests`, `BossSimulationTests`, `GoldieDoorTests`, `BossBattleTests`.
4. Done when: the definition of done passes and the scenes are rebuilt from the builders.
5. Playground check: Press F1 and `Fight from Phase 2` to land beside the bed in Phase 2. Then, in the north room, look at Goldie's door and read both sign lines; press `Set cleanliness to 80%` and watch the sign drop; walk through the passage into the barn; press E at the bed, watch Goldie stroll in and bark, clean her trail within 90 s, then clear her holes in Phase 2; let a timer run out and find yourself outside Goldie's door.

### BOSS-4: The storm

1. Requires: `BOSS-3`.
2. Build: `StormCloudView`, `HairballView` and `SplatOverlay`; the cloud's blocking cylinder in `BossDriver`; the `BOSS_ROAR`, `HAIRBALL_LAUNCH`, `HAIRBALL_LAND` and `SPLAT` cues.
3. Tests: `BossBattleTests` gains: the cloud blocks the player during the storm; a hairball landing on the player shows the splat for 2 s.
4. Done when: the definition of done passes.
5. Playground check: Use `Begin battle` and `Win phase` twice; watch Goldie grow inside the purple cloud and hurl five waves; cut a path through the mounds; stand under a landing hairball and see the fur splat.

### BOSS-5: Victory and the end

1. Requires: `BOSS-4`.
2. Build: rules 3.9.2 to 3.9.6; `EndSequence`; the concession poses in `GoldieView`; the `BOSS_WHIMPER` and `VICTORY_RISE` cues; `Complete campaign` in the developer panel.
3. Tests: `EndSequenceTests`.
4. Done when: the definition of done passes.
5. Playground check: Win all three phases; watch Goldie shrink, roll over and whimper; see the white fade, the last shot with Goldie asleep, the title card and the credits; skip them with Esc; press `New Game`.

### BOSS-6: Goldie's room in the house

1. Requires: `BOSS-5`, `HOUSE-19`.
2. Build: the placeholder `DoorDogBedroom` gives way to `house-door-goldie`, `Goldie's Door`, a working door of `HouseDoors` at (35.2, 0, 2.9) from `house-hall-east` to `goldies-room`, gated at 0.80, with the sign on its hall face; `HouseGoldie` builds the passage east of it (inside x 35.3 to 39.3 and z 1.4 to 4.4, 3 m high, the portal at x 38.8), the arena at (66, -200, 2.9) with its entrance on its west wall, and `HouseBoss.asset` with the kick-out point at (34.2, 0, 2.9) facing east and the final shot from (0, 2.2, -3.5) toward the final bed point on the hearth at (0, 0, 3.6); `HouseBuilder` runs `HouseGoldie` after the developer tools and wires the `Boss` root's consumers.
3. Tests: `HouseGoldieTests`: the house boss is gated at 0.80 on `house-door-goldie` and validates; the passage portal leads into the arena; `Go to Goldie's room` reaches it. `HouseHallTests`: Goldie's door is a gated station with its sign on the hall face that stops the player below 80%. `HouseDoorTests` drops the closed placeholder cases: the house has none.
4. Done when: the definition of done passes and the house scene is rebuilt.
5. Playground check: In the house, walk the east hall to Goldie's door and read the sign; use `Set cleanliness to 80%`, open the door and enter the barn; use `Complete campaign` and see Goldie asleep by the fireplace.

## Appendix: Implementation Progress

1. 2027-01-01, BOSS-1: `BossHair`, `BossPile` and the pile events; the door gate with `HOUSE_NOT_CLEAN` and `DoorGateReached`; `CollectionSystem` and `BlackHoleSystem` take boss piles, and only level hair needs container space or banks coins; `BossHair.Remove` adds to `LifetimeStats.BossHairCollected`; `ToolUsed` and `CollectionResult` count boss hair. `DoorRegistry` keeps a door's required cleanliness with hair off. `DefinitionBuilder` gives the boss's door the boss's required cleanliness. Shares one commit with `BOSS-2`, whose types the session needs.
2. 2027-01-01, BOSS-2: `BossEncounter` with rules 3.4 to 3.7 and the developer entry points `DevBegin`, `DevWinPhase`, `DevLosePhase` (loses at once) and `DevCompleteCampaign`; the first hole opens at 0 s; `BossGeometry` holds the placement math. Save schema 2 with `BossSave`, the `v2.json` fixture and the migration from schema 1; a missing `attempts` or `bossHairCollected` is repaired to 0. `ConfigValidator` also checks both scales and `AimedFraction`. `BossConfig` and `RouteEntry` land here for `BossConfigTests`. EditMode 1003 of 1003, coverage lowest `BossGeometry` 96.43%, PlayMode 462 of 462, build and smoke pass.
3. 2027-01-01, BOSS-3: `BossConfig` assets and `PlaygroundBoss.asset`; `BossArenaBuilder` (`Build`, `BuildSystems`, `BuildSign`, `WriteBossConfig`, `Routes`) and `pg-door-goldie` in the north room's north wall with the sign on its south face; `GoldieDoorSign`, `ArenaPortal`, `DogBedStation` (on layer Station, so the focus ray finds the bed), `BossDriver` (`TeleportToArena`, `TeleportBesideBed`, which stands the player 1 m outside the cloud for Phase 3), `BossPileRegistry`, `BossHudPanel`, `ScreenFader`, `GoldieView`, `BossPileView`, `DoorSignView`; `PlayerMotor.MovementLocked`; the `Boss` developer group and `BossBoot` for `-boss <phase>`. The playground's passage casts no shadow. The house level carries no boss until `BOSS-6`. The bark, roar and whimper cues play when Goldie's action changes to `BARK`, `ROAR` and `BELLY_UP`. Shares one commit with `BOSS-4` and `BOSS-5`.
4. 2027-01-01, BOSS-4: `StormCloudView` with its blocking capsule sized at runtime, `HairballView`, `SplatOverlay`, and the storm cues.
5. 2027-01-01, BOSS-5: `EndSequence` with `EndStage`, the concession poses, the victory cues and `Complete campaign`. The credits hold three placeholder lines (`Golden`, `A game about a golden retriever and her hair`, `Thank you for playing.`) before the stats. EditMode 1004 of 1004, coverage lowest `BossGeometry` 96.43%, PlayMode 489 of 489, build and smoke pass.
6. 2027-01-01, BOSS-6: `house-door-goldie` joins `HouseDoors` in place of the placeholder `DoorDogBedroom`, with its sign on the hall face; `HouseGoldie` builds the passage, the arena at (66, -200, 2.9) and `HouseBoss.asset`. The room kits follow: `Halls.json` drops the placeholder's piece and type (its model stays in `Halls.blend` until the art track removes it), and `Doors.json` gains the new door's `Panel`. `HouseTrimCheck` and `HouseTrimCoverageTests` leave Goldie's plank barn untrimmed; `HouseSkinTests` leaves the placeholder sign unskinned. The sign stands 0.3 m proud of the door at head height, so a player walking at the door stops at the sign. House counts: 18 doors, 20 rooms, 222 lights. EditMode 1004 of 1004, coverage lowest `BossGeometry` 96.43%, PlayMode 489 of 489, build and smoke pass.

