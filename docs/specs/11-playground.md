# Playground

Status: Draft, 2026-12-30.

Builds the scenario system that replays the Phase 1 loop in all three test tiers, the `smoke` gate that runs it in a built development player, and the Phase 1 sign-off. The playground scene itself is assembled by the specs that own each feature; section 7 lists where each lives. The playground exists only in the Editor and development builds.

## 1. Dependencies

| Leg | Provides | Used as |
|---|---|---|
| `FND-3` | `scripts/unity.mjs` (`runGate`, the `build` gate, `verify`), `BuildPlayer.Development()` writing `game/Builds/Development/Golden.app` with `Playground.unity` only | Smoke gate |
| `ARC-1` | `GameSession`, `GameDefinition`, `TestDefinitions.Services()`, `ZoneId`, `EquipmentId`, `CatalogItemId` | Running steps |
| `ARC-2` | `GameRoot.Session`, `DefinitionBuilder.Build(LevelConfig, IReadOnlyList<HairZoneDefinition>)` | Sessions in each tier |
| `HAIR-1` | `HairWorld.IsBlocking(ZoneId)`, `HairWorld.Remaining(ZoneId)`, `HairZoneDefinition.Center`, `RadiusMeters` | Blocking checks, aiming |
| `HAIR-2` | `HairZoneRegistry.CollectDefinitions()`, `GameRoot.ZoneRegistry` | Zones for EditMode and PlayMode |
| `COL-2` | `CollectionSystem.Collect(in CollectionRequest)`, `CooldownRemainingSeconds`, `EndHold()`, `Loadout.Equip`, `Loadout.Equipped` | Collection steps |
| `CTR-1` | `ContainerSystem.SpaceHair` | `collectUntilFull` |
| `ECO-1` | `EconomySystem.Deposit()` | `interact garbage-bin` |
| `UPG-1` | `MarketSystem.Purchase(CatalogItemId)` | `buy` |
| `UPG-3` | `PantryPanel.Open()`, `ClickBuy(CatalogItemId)`, `Close()` | `buy` in PlayMode |
| `SAVE-3` | `SaveSystem.SaveNow(SaveTrigger)`, `SaveLoader.Load`, `SaveMapper.ToSave`, `SaveJson.Serialize` | `saveAndReload`, `expect` |
| `SAVE-4` | `DeleteSaveCommand` behavior: `Delete(slot)` then scene reload | `newGame` in PlayMode |
| `PLR-1` | `PlayerLook`, `PlayerInputReader`, `GoldenInput` bindings | Driving the player |

## 2. Scope

1. `PG-1`: scenario model, JSON parser, `ScenarioRunner`, `SimulationScenarioWorld`, `phase1-loop.json`, the EditMode scenario test.
2. `PG-2`: `PlayerScenarioWorld`, `PlayerLook.SetAim`, station ids, the PlayMode scenario test.
3. `PG-3`: `ScenarioBoot` for the player, the `smoke` gate, `verify` including it.
4. `PG-4`: Phase 1 sign-off.

## 3. Rules

### 3.1 Scenario Files

1. A scenario is a JSON file in `game/Assets/DevTools/Scenarios/` named `<name>.json`: `{ "name": "<name>", "steps": [ <step>, ... ] }`. Each step is an object with `op` and the arguments below.
2. `ScenarioLibrary` (`Assets/DevTools/Scenarios/ScenarioLibrary.asset`) lists every scenario as a `TextAsset`, so development players include them.
3. `ScenarioParser.Parse(json)` returns a `Scenario` or throws `ScenarioFormatException` naming the step index and the problem: unknown `op`, missing or wrongly typed argument, or an id that fails the id format.

| `op` | Arguments | Passes when |
|---|---|---|
| `newGame` | none | A fresh session exists |
| `walkTo` | `x` and `z`, or `zone`, or `station` | The player is within 0.5 m of the destination (rule 3.2.3) |
| `target` | `zone` | Later collection steps aim at the zone |
| `click` | `count` | `count` uses each returned `COLLECTED` |
| `hold` | `seconds` | The hold ran for `seconds` |
| `collectUntilFull` | `maxSeconds` | Container space is 0 within `maxSeconds` |
| `interact` | `station` (`garbage-bin` or `pantry`) | The station's action ran |
| `buy` | `item` | `Purchase` returned `PURCHASED` |
| `equip` | `equipment` | The tool is equipped |
| `saveAndReload` | none | The reloaded state's save JSON equals the JSON before, ignoring `lastSavedAtUtc` |
| `expect` | `path`, `cmp` (`==`, `>=`, `<=`, `>`, `<`), `value` | The value at `path` compares true |
| `expectBlocked` | `zone`, `blocked` | `IsBlocking(zone)` equals `blocked`, plus rule 3.3.6 in PlayMode |
| `measureRate` | `label` | Always; the next `click`, `hold` or `collectUntilFull` records `label` as collected hair over that step's elapsed time |
| `expectRatio` | `numerator`, `denominator`, `min` | `rate(numerator) / rate(denominator)` is at least `min` |
| `collectFinds` | none | Collects every find waiting on the floor through `FindSystem.Collect`, as walking over each does (`docs/specs/32-hair-finds.md` rule 3.5); fails when one is refused |

4. `expect` paths address the save JSON of the current state (`SaveJson.Serialize(SaveMapper.ToSave(state, now))`) with dots, such as `wallet.balanceCoins`, `container.contentsHair`, `loadout.equipped`, `zones.pg-pile-04`. Numbers compare within 1e-6; strings support `==` only.

### 3.2 Runner

1. `ScenarioRunner(scenario, world)` runs steps in order. `Update(deltaSeconds)` advances the current step and returns `RUNNING`, `PASSED` (after the last step) or `FAILED`. A failure stores `FailedStepIndex` and `FailureDetail`, and the runner stops.
2. Each step fails when it has not passed within its own limit: `maxSeconds` for `collectUntilFull`, `seconds + 2` for `hold`, 2 s per click for `click`, and 30 s for every other step.
3. `walkTo` destinations: `x`, `z` as given; a zone's destination is the point at distance `radius + 0.5` m from its center on the line toward the player; a station's is the point 1.5 m in front of it.
4. `click` waits until `CooldownRemainingSeconds` is 0 before each use, so clicks come at the tool's fastest rate.
5. Rates are hair collected during the step divided by the step's elapsed time, including the wait after the last click until its cooldown ends.

### 3.3 Worlds

1. `IScenarioWorld` performs each step against a session; `ScenarioRunner` holds no Unity code.
2. `SimulationScenarioWorld` (EditMode) builds sessions from a given `GameDefinition` with `TestDefinitions.Services()`, and advances time by calling `session.Tick(1/60)` per update. `walkTo` passes at once. `target` records the zone. A `click` use is `Collect(USE)` with `TargetZone` the target, `HitDistanceMeters` 1.0 and `AreaCenter` the zone center. A `hold` frame is `Collect(HOLD_FRAME, 1/60, ...)` with the same aim. `interact garbage-bin` calls `Deposit()`; `interact pantry` does nothing. `buy` calls `Purchase`. `saveAndReload` calls `SaveNow(MANUAL)` and builds a new session from `SaveLoader.Load` on the same storage.
3. `PlayerScenarioWorld` (PlayMode and the player) drives the real game. It adds a virtual `Keyboard` and `Mouse` with `InputSystem.AddDevice` and presses keys and buttons by queuing state events. Aiming calls `PlayerLook.SetAim(yaw, pitch)` toward a zone's aim point, its center moved horizontally toward the player by half its radius and raised 0.2 m, or toward a station's center at 1.0 m. Walking aims with pitch 0 and holds W until the destination is reached. `newGame` deletes the playground save and reloads the scene. `interact` walks to the station, aims, and presses E for one frame. `buy` interacts with the pantry, calls `PantryPanel.ClickBuy(item)`, then `Close()`. `equip` presses the slot key of the tool's position among the owned tools in tier order, since upgrades retire the tools below. `saveAndReload` calls `SaveNow(MANUAL)` and reloads the scene. Each step waits for `GameRoot.Session` after a reload.
4. `PlayerLook.SetAim(yaw, pitch)` sets the body yaw and clamped camera pitch directly. It is a development affordance used only by scenarios.
5. `GarbageBinStation.StationId` is `garbage-bin` and `PantryStation.StationId` is `pantry`.
6. In `PlayerScenarioWorld`, `expectBlocked` with `blocked` true also walks toward the zone center for 1 s and fails when the player gets closer to the center than the zone radius.

### 3.4 Player Scenario Mode

1. `ScenarioBoot` on the `DevTools` object reads the command line. With `-scenario <name>` it sets `Application.targetFrameRate` to 60 and `Time.captureDeltaTime` to 1/60, seeds the session's random with 1 (`GameRoot.RandomSeedOverride`), the seed of the simulation world, so both worlds meet the same finds, finds the scenario in `ScenarioLibrary`, and runs it with a `PlayerScenarioWorld` after the session starts.
2. It logs `[Scenario] PASS <name>` or `[Scenario] FAIL <name> step <index>: <detail>`. With `-quit-on-complete` it then calls `Application.Quit(0)` or `Application.Quit(1)`. An unknown scenario name logs `[Scenario] FAIL <name> step -1: unknown scenario` and quits with 1.

### 3.5 Smoke Gate

1. `node scripts/unity.mjs smoke` runs the `build` gate when `game/Builds/Development/Golden.app` is missing or older than the newest file under `game/Assets/`, `game/Packages/` or `game/ProjectSettings/`.
2. It runs `game/Builds/Development/Golden.app/Contents/MacOS/Golden -batchmode -scenario phase1-loop -quit-on-complete -logFile build/unity/smoke.log`, killing it after 300 s.
3. It passes when the exit code is 0 and the log contains `[Scenario] PASS phase1-loop`, and prints the `[Scenario]` line either way.
4. `verify` runs `compile`, `test:edit`, `coverage`, `test:play`, `build`, `smoke`.
5. The `smoke` gate prints the not-run message and exits 3 when an Editor has `game/` open, like the other test gates.

### 3.6 phase1-loop

`game/Assets/DevTools/Scenarios/phase1-loop.json` holds these steps, which are the Phase 1 acceptance test:

1. `newGame`; `expect wallet.balanceCoins == 0`; `expect loadout.equipped == tweezers`; `expectBlocked pg-pile-04 true`.
2. `walkTo zone pg-pile-04`; `target pg-pile-04`; `measureRate tweezers`; `click 20`; `expect container.contentsHair == 40`.
3. `collectUntilFull 60`; `expect container.contentsHair == 100`; `expect zones.pg-pile-04 == 50`; `expectBlocked pg-pile-04 true`; `collectFinds`, taking the first coin of rule 3.3 of spec 32.
4. `interact garbage-bin`; `expect wallet.balanceCoins == 11`; `expect container.contentsHair == 0`.
5. `buy lint-roller`; `expect loadout.equipped == lint-roller`; `expect wallet.balanceCoins == 10`.
6. `walkTo zone pg-pile-04`, back from the pantry; `target pg-pile-04`; `click 9`; `expect zones.pg-pile-04 == 0`; `expectBlocked pg-pile-04 false`; `collectFinds`.
7. `interact garbage-bin`; `expect wallet.balanceCoins == 15`, emptying the 50 hair of item 6 so the ten clicks below fit the 100-hair bag.
8. `walkTo zone pg-pile-05`; `target pg-pile-05`; `measureRate lint-roller`; `click 10`; `expectRatio lint-roller tweezers 1.75`.
9. `saveAndReload`.

With the playground values, tweezers collect 8 hair per second at their fastest click rate and the lint roller 15, a ratio of 1.875. At 60 updates a second a cooldown finishes one frame late, so the runner measures 7.5 and 14.4, a ratio of 1.92.

### 3.7 Phase 1 Sign-off

The owner plays from a new save in the Editor without opening the developer panel, then records agree or disagree, with a note, for each statement in this spec's progress appendix:

1. Within the first minute it is clear what to do, and that the hair ring keeps the player in.
2. Plucking with tweezers feels slow in a funny way, not a tedious way.
3. The jump from tweezers to the lint roller feels big.
4. The container warnings, seen and heard, arrive before a full bag stops play.
5. The walk to the bin is short enough not to feel like a chore.
6. The room visibly looks cleaner after 5 minutes.
7. Every action has a sound, and no sound grows annoying.
8. After quitting and relaunching, everything is where it was.

Each disagree becomes a spec change or a backlog item (`docs/playbooks/log-backlog-item.md`). `docs/specs/README.md` section 4 then records `Phase 1 complete` with the date.

## 4. Types

### 4.1 PG-1, Golden.Core

```csharp
// Scripts/Core/Scenarios/ScenarioOp.cs, namespace Golden.Core.Scenarios
public enum ScenarioOp { NEW_GAME, WALK_TO, TARGET, CLICK, HOLD, COLLECT_UNTIL_FULL, INTERACT, BUY, EQUIP, SAVE_AND_RELOAD, EXPECT, EXPECT_BLOCKED, MEASURE_RATE, EXPECT_RATIO }

// Scripts/Core/Scenarios/ScenarioStep.cs, Scenario.cs
public sealed record ScenarioStep(int Index, ScenarioOp Op, IReadOnlyDictionary<string, string> Args);
public sealed record Scenario(string Name, IReadOnlyList<ScenarioStep> Steps);

// Scripts/Core/Scenarios/ScenarioParser.cs, ScenarioFormatException.cs
public static class ScenarioParser { public static Scenario Parse(string json); }
public sealed class ScenarioFormatException : Exception { public ScenarioFormatException(int stepIndex, string message); }

// Scripts/Core/Scenarios/StepStatus.cs, IScenarioWorld.cs
public enum StepStatus { RUNNING, PASSED, FAILED }
public interface IScenarioWorld
{
    GameSession Session { get; }
    void Advance(double deltaSeconds);     // the runner calls it first in every Update; the simulation ticks the session, the player world does nothing
    StepStatus NewGame();
    StepStatus WalkTo(Vector3 destination);
    void SetTarget(ZoneId zone);
    StepStatus Use();                      // one click; RUNNING until the use happened
    StepStatus HoldFrame(bool held);       // held false ends the hold
    StepStatus Interact(string stationId);
    StepStatus Buy(CatalogItemId item);
    StepStatus Equip(EquipmentId equipment);
    StepStatus SaveAndReload();
    StepStatus CheckBlocked(ZoneId zone, bool blocked, out string detail);
    Vector3 PlayerPosition { get; }
    Vector3 StationPosition(string stationId);
}

// Scripts/Core/Scenarios/ScenarioRunner.cs
public sealed class ScenarioRunner
{
    public ScenarioRunner(Scenario scenario, IScenarioWorld world);
    public StepStatus Update(double deltaSeconds);
    public int FailedStepIndex { get; }
    public string FailureDetail { get; }
    public IReadOnlyDictionary<string, double> Rates { get; }
}

// Scripts/Core/Scenarios/SimulationScenarioWorld.cs
public sealed class SimulationScenarioWorld : IScenarioWorld
{
    public SimulationScenarioWorld(GameDefinition definition);
}
```

### 4.2 PG-2 and PG-3, Golden.DevTools and Golden.Runtime

```csharp
// Scripts/DevTools/Scenarios/ScenarioLibrary.cs, namespace Golden.DevTools.Scenarios
[CreateAssetMenu(menuName = "Golden/Scenario Library")]
public sealed class ScenarioLibrary : ScriptableObject
{
    [SerializeField] private TextAsset[] scenarios = Array.Empty<TextAsset>();
    public bool TryGet(string name, out Scenario scenario);
}

// Scripts/DevTools/Scenarios/PlayerScenarioWorld.cs
public sealed class PlayerScenarioWorld : IScenarioWorld
{
    public PlayerScenarioWorld(Func<GameRoot?> findRoot);
}

// Scripts/DevTools/Scenarios/ScenarioBoot.cs
public sealed class ScenarioBoot : MonoBehaviour
{
    [SerializeField] private ScenarioLibrary? library;
    public StepStatus Status { get; }
}
```

`PlayerLook` adds `public void SetAim(float yawDegrees, float pitchDegrees)`. `GarbageBinStation` and `PantryStation` add `public string StationId { get; }`.

## 5. Configuration

The playground balance is the sum of the specs' configuration sections:

| Values | Owner |
|---|---|
| Movement and look | `docs/specs/01-architecture-and-data-model.md` section 5 |
| Blocking threshold, zones, pile visuals | `docs/specs/04-hair-world.md` sections 5 and 7 |
| Four tools | `docs/specs/05-collection-and-equipment.md` section 5 |
| Two containers, warnings | `docs/specs/06-container.md` section 5 |
| 10 hair per coin, 0 starting coins | `docs/specs/07-economy-and-disposal.md` section 5 |
| Five market offers at 1 coin each | `docs/specs/08-pantry-and-upgrades.md` section 5 |
| Save slot, autosave every 60 s | `docs/specs/09-persistence.md` section 5 |
| HUD timings and colors | `docs/specs/10-hud-and-devtools.md` section 5 |
| Cue bank and stride | `docs/specs/12-audio-feedback.md` section 5 |
| Doors and the north room's piles | `docs/specs/13-doors.md` section 5 |

## 6. Unity Components

| Component | Assembly | File | Does |
|---|---|---|---|
| `ScenarioBoot` | `Golden.DevTools` | `Scripts/DevTools/Scenarios/ScenarioBoot.cs` | Rules 3.4 |

## 7. Playground

The finished `Playground.unity` holds, each from its spec:

| Feature | Position | Spec |
|---|---|---|
| Room 30 by 20 m, 4 m high | Centered on the origin | `docs/specs/00-foundation.md` |
| Player spawn | (0, 0, -8), facing +z | `docs/specs/02-player-controller.md` |
| Steps and jump boxes | East wall, z from -6 to -0.6 | `docs/specs/02-player-controller.md` |
| Five piles | Section 7 of the hair spec | `docs/specs/04-hair-world.md` |
| Garbage bin | (-1.5, 0, -9.3) | `docs/specs/07-economy-and-disposal.md` |
| Pantry cabinet | (1.5, 0, -9.3) | `docs/specs/08-pantry-and-upgrades.md` |
| North room, two doors, four more piles | North of the north wall; doors at x = -6 and 6 | `docs/specs/13-doors.md` |
| HUD, developer panel, audio | Screen and root objects | `docs/specs/10-hud-and-devtools.md`, `docs/specs/12-audio-feedback.md` |

`PG-2` adds `ScenarioBoot` with `ScenarioLibrary` to the `DevTools` object.

## 8. Tests

| Tier | Class | Cases |
|---|---|---|
| Unit (EditMode) | `ScenarioParserTests` | Parses every `op` with its arguments; an unknown op, a missing argument, a wrong type and a bad id each throw naming the step index |
| Unit (EditMode) | `ScenarioRunnerTests` | With `SimulationScenarioWorld` on `TestDefinitions.Game()`: each op passes and fails on its own; a step over its limit fails; `measureRate` and `expectRatio`; `expect` path lookup and each comparison; the runner stops at the first failure |
| Functional (PlayMode) | `Phase1LoopSimulationTests` | Loads the playground for its definition, built from `PlaygroundLevel` and the scene's zones and doors, and `phase1-loop` from `ScenarioLibrary` passes with `SimulationScenarioWorld`; it runs in PlayMode because `Golden.Config.Tests` cannot reach the scene's zones |
| Functional (PlayMode) | `Phase1LoopPlayModeTests` | `phase1-loop` passes with `PlayerScenarioWorld` in `Playground.unity` |
| Unit (Node) | `scripts/tests/unity.test.mjs` | The `smoke` gate rebuilds when stale and skips when fresh; passes on exit 0 with the PASS line; fails on exit 1 or a missing PASS line; kills at the timeout; exits 3 with an open Editor; `verify` runs `smoke` last |
| Integration (player) | `smoke` gate | `phase1-loop` passes in the development player |

## 9. Legs

### PG-1: Scenarios in EditMode

1. Requires: HUD-3, SND-2.
2. Build: section 4.1 following rules 3.1 to 3.3.2; `phase1-loop.json` of rule 3.6; `ScenarioLibrary` and its asset.
3. Tests: `ScenarioParserTests`, `ScenarioRunnerTests`, `Phase1LoopSimulationTests`.
4. Done when: `node scripts/unity.mjs verify` passes.
5. Playground check: None.

### PG-2: Scenarios in PlayMode

1. Requires: PG-1.
2. Build: `PlayerScenarioWorld` following rules 3.3.3 to 3.3.6; `PlayerLook.SetAim`; station ids.
3. Tests: `Phase1LoopPlayModeTests`.
4. Done when: `node scripts/unity.mjs verify` passes.
5. Playground check: Run `Phase1LoopPlayModeTests` from the Test Runner and watch the Game view play the loop by itself.

### PG-3: Smoke gate

1. Requires: PG-2.
2. Build: `ScenarioBoot` following rule 3.4 on the `DevTools` object; the `smoke` gate and `verify` change of rule 3.5 in `scripts/unity.mjs`; its tests; `AGENTS.md` section 4 lists `smoke`.
3. Tests: the `smoke` cases of `scripts/tests/unity.test.mjs`; the gate itself.
4. Done when: with the Editor closed, `node scripts/unity.mjs verify` passes all six gates.
5. Playground check: Close the Editor, run `node scripts/unity.mjs smoke`, and see `[Scenario] PASS phase1-loop`.

### PG-4: Phase 1 sign-off

1. Requires: PG-3.
2. Build: the owner's playtest of rule 3.7, recorded in this appendix; resulting spec changes or backlog items; the milestone row in `docs/specs/README.md`.
3. Tests: all gates.
4. Done when: every statement has an answer, every disagree has a spec change or backlog item, and `node scripts/unity.mjs verify` passes.
5. Playground check: The playtest of rule 3.7.

## Appendix: Implementation Progress

1. 2026-12-31, PG-1: Section 4.1 following rules 3.1 to 3.3.2, written by a parallel agent and unit tested in a dotnet harness at 100% line coverage, then `ScenarioLibrary` and `ScenarioLibrary.asset` beside it. `IScenarioWorld` gains `Advance(deltaSeconds)`, since nothing else in the interface lets time pass. Step indexes count from 0 and a file problem is index -1; steps that pass at once chain within one `Update`; an exception in a step fails it with the exception's message; a station's walk point is 1.5 m from it toward the player. `phase1-loop` gains the deposit of item 7: ten lint-roller clicks on top of item 6's 50 hair overflowed the bag. Its `saveAndReload` found a save bug: the validator added the starting tool back to any save without it, so a reload returned the tweezers that the lint roller had retired; rule 3.3 of `docs/specs/09-persistence.md` now adds it only when no tool survives. Measured rates: tweezers 7.50 hair/s, lint roller 14.40 hair/s. Batch verify: EditMode 818 of 818, coverage lowest 100%, PlayMode 457 of 457, build passes.
2. 2026-12-31, PG-2: `PlayerScenarioWorld` following rules 3.3.3 to 3.3.6, `PlayerLook.SetAim`, and `StationId` on `GarbageBinStation` and `PantryStation`. The world adds a `ScenarioKeyboard` and `ScenarioMouse` and queues their full state when a key or button changes; a click holds the button 2 frames, and a click counts once the session's lifetime hair rose after its press. Walking or retargeting clears a click left mid-press, so a `collectUntilFull` that fills the bag during a press does not count a phantom click in the next step. `saveAndReload` sets `Time.timeScale` to 0 from the save until the reloaded session exists, so playtime matches, and restores it on the next update. `phase1-loop` gains `walkTo zone pg-pile-04` in item 6: after the pantry the pile is out of reach, which the simulation world, whose `walkTo` passes at once, could not show. `Phase1LoopPlayModeTests` shares one in-memory save across the run's reloads. Measured with the player: tweezers 7.08 hair/s, lint roller 13.90 hair/s, a ratio of 1.96. Scenario PlayMode tests 2 of 2 pass in the Editor; batch verify: EditMode 818 of 818, coverage lowest 100%, PlayMode 458 of 458, build passes.
3. 2026-12-31, PG-3: `ScenarioBoot` following rule 3.4 on the `DevTools` object with `ScenarioLibrary`, and the `smoke` gate of rule 3.5. Before the first scene loads, a player started with `-scenario` sets 60 frames per second, `Time.captureDeltaTime`, `runInBackground`, input that ignores window focus (a batch-mode player never has focus, and the virtual devices would stop) and an in-memory save, so a smoke run never touches the owner's playground save, which the player shares with the Editor. Because scenarios reload the scene, the scene's boot hands the run to a `ScenarioRun` object kept across loads, and later boots stand aside. The runner runs in `LateUpdate`, after every component, as the PlayMode test does. `scripts/unity.mjs` gains `smokeArgs`, `buildStale` (player binary older than any file under `Assets`, `Packages` or `ProjectSettings`) and `runSmoke`, with the player run injected for tests; `Golden.Runtime` grants internals to `Golden.DevTools` for the save override. Script tests 55 of 55 at 100% line coverage of `unity.mjs`. Batch verify: EditMode 818 of 818, coverage lowest 100%, PlayMode 458 of 458, build passes, smoke passes in 41.5 s with `[Scenario] PASS phase1-loop`.

