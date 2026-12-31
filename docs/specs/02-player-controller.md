# Player Controller

Status: Approved, 2026-12-30.

Builds the first-person player: the Input Actions asset with every Phase 1 action, walking, sprinting, jumping and looking on a `CharacterController`, and pausing. Ground speed comes from the session's effective stats, so movement upgrades change speed with no change here. Keyboard and mouse are the only devices. There is no crouch.

## 1. Dependencies

| Leg | Provides | Used as |
|---|---|---|
| `FND-1` | Layers `Environment` (6), `Station` (7), `HairBlocker` (9), `Player` (10) and the collision matrix | `Player` layer on the prefab |
| `FND-4` | `PlaygroundBuilder.Rebuild()`, root `Main Camera` in `Playground.unity` | Extended by `PLR-2`; camera replaced by `PLR-1` |
| `ARC-1` | `GameSession` | `session.Paused`, `session.Stats.MoveSpeedMetersPerSecond`, `session.Definition.Player` |
| `ARC-1` | `PlayerDefinition` | `SprintMultiplier`, `JumpHeightMeters`, `GravityMetersPerSecond2`, `GroundAccelerationMetersPerSecond2`, `AirControl`, `LookSensitivityDegreesPerCount`, `CoyoteTimeSeconds` |
| `ARC-1` | `IGameRootConsumer.Bind(GameSession)` in `Golden.Core.Session` | Binding components |
| `ARC-2` | `GameRoot` with its `consumers` array | Binding the player components |

## 2. Scope

1. `GoldenInput.inputactions` and its generated class.
2. `MovementMath` and `CoyoteTimer` in `Golden.Core`.
3. `PlayerInputReader`, `PlayerMotor`, `PlayerLook`, `PauseController` and `Player.prefab`.
4. Steps and jump boxes in the playground.
5. Out of scope: menus and key rebinding (Phase 2), interaction (`docs/specs/03-interaction.md`), tool use (`docs/specs/05-collection-and-equipment.md`), footstep events (`docs/specs/12-audio-feedback.md`).

## 3. Rules

### 3.1 Input Actions

1. `game/Assets/Input/GoldenInput.inputactions` has two maps. Its importer setting Generate C# Class writes `game/Assets/Scripts/Runtime/Input/GoldenInput.cs`, class `GoldenInput`, namespace `Golden.Runtime.Input`. Gameplay code reads input only through this class.

   | Map | Action | Type | Binding |
   |---|---|---|---|
   | `Gameplay` | `Move` | Value, Vector2 | W, A, S, D composite |
   | `Gameplay` | `Look` | Value, Vector2 | Mouse delta |
   | `Gameplay` | `LookKeys` | Value, Vector2 | Up, Down, Left, Right arrow composite |
   | `Gameplay` | `Sprint` | Button | Left Shift |
   | `Gameplay` | `Jump` | Button | Space |
   | `Gameplay` | `Interact` | Button | E |
   | `Gameplay` | `UsePrimary` | Button | Left mouse button, or the C key (added 2026-12-31) |
   | `Gameplay` | `UseSecondary` | Button | Right mouse button |
   | `Gameplay` | `EquipSlot1` to `EquipSlot8` | Button | Keys 1 to 8 |
   | `Gameplay` | `EquipNext` | Button | Mouse scroll down |
   | `Gameplay` | `EquipPrevious` | Button | Mouse scroll up |
   | `Gameplay` | `Pause` | Button | Escape |
   | `Gameplay` | `ToggleDevTools` | Button | F1 |
   | `UI` | `Navigate`, `Submit`, `Point`, `Click`, `ScrollWheel` | Unity UI defaults | Keyboard and mouse defaults |
   | `UI` | `Cancel` | Button | Escape |
   | `UI` | `Interact` | Button | E |
   | `UI` | `Quit` | Button | Q |
   | `UI` | `ToggleDevTools` | Button | F1 |

2. `UseSecondary` is bound and has no effect in Phase 1.

### 3.2 Input Ownership

1. `PlayerInputReader` owns one `GoldenInput` instance, created on first use of `Input` so `Bind` may run before the reader's `Awake`, and keeps a set of UI owners.
2. `OpenUi(owner)` adds the owner; `CloseUi(owner)` removes it. Adding an owner already present or removing one absent does nothing.
3. With no UI owners, the `Gameplay` map is enabled, the `UI` map is disabled, and the cursor is locked and hidden. With one or more owners, `Gameplay` is disabled, `UI` is enabled, and the cursor is free and visible.
4. `UI/ToggleDevTools` exists so F1 works while a panel is open.

### 3.3 Movement

1. The player is a `CharacterController` with height 1.8 m, radius 0.35 m, center (0, 0.9, 0), step offset 0.3 m, slope limit 45 degrees, skin width 0.05 m, min move distance 0 (at high frame rates a frame's move is shorter than Unity's default 0.001 m, which the controller would skip, losing ground contact). The camera sits at local (0, 1.65, 0).
2. Target ground speed is `MovementMath.TargetSpeed(session.Stats.MoveSpeedMetersPerSecond, sprintHeld, SprintMultiplier)`: the move speed, times `SprintMultiplier` while Sprint is held. Sprint applies in any direction.
3. Target horizontal velocity is the `Move` vector, clamped to length 1, rotated into the body's yaw, times target speed.
4. Each frame, horizontal velocity moves toward the target with `MovementMath.Accelerate`, at `GroundAccelerationMetersPerSecond2` when grounded and `GroundAccelerationMetersPerSecond2 x AirControl` in the air.
5. Vertical velocity decreases by `GravityMetersPerSecond2 x dt` each frame. When grounded and not rising, vertical velocity is -2 m/s, which keeps the controller on the ground on slopes and steps.
6. Pressing Jump sets vertical velocity to `MovementMath.JumpVelocity(JumpHeightMeters, GravityMetersPerSecond2)` when `CoyoteTimer.CanJump` is true, then calls `ConsumeJump()`. `CoyoteTimer` allows a jump while grounded and for `CoyoteTimeSeconds` after leaving the ground, once per airtime, and allows none before the player first touches the ground.
7. Hitting a ceiling while rising sets vertical velocity to 0.
8. When `session.Paused` is true or the reader has a UI owner, the motor applies no input, keeps no horizontal velocity, and does not move.
9. Collision with walls, stations and hair blockers comes from the layer collision matrix; the motor holds no layer logic.

### 3.4 Look

1. Each frame, `Look` delta times `LookSensitivityDegreesPerCount` rotates the body around world y (yaw) and the camera around its local x (pitch).
2. Pitch is clamped to plus or minus `pitchLimitDegrees` (85) on `PlayerLook`.
3. Each frame, `LookKeys` turns the view at `keyLookDegreesPerSecond` (`PlayerConfig`, 120 in `PlaygroundPlayer`) times `Time.deltaTime`: Left and Right turn yaw, Up looks up and Down looks down. Mouse and arrow look add together, and the pitch clamp applies to the sum.
4. Look is ignored while paused or while the reader has a UI owner.

### 3.5 Pause Menu

1. `Gameplay/Pause` while playing pauses: `session.Paused = true`, the current `Time.timeScale` is remembered and set to 0, `OpenUi(this)` is called, and the pause menu opens.
2. The menu is a UI Toolkit panel, `PauseMenu.uxml` and `.uss`, on a root `PauseMenu` (sort order 20): a translucent black screen, the title `GameText.PauseTitle` (`Paused`), and four buttons stacked in the center, in this order: `Resume` (`GameText.PauseResume`), `Help` (`GameText.PauseHelp`), `Start Over` (`GameText.PauseStartOver`), `Save and Exit` (`GameText.PauseSaveAndExit`). Text is at least 24 px against a 720 px screen.
3. `Resume`, or `UI/Cancel` with the main page showing, resumes: the menu hides, `Time.timeScale` returns to the remembered value, `session.Paused = false`, and `CloseUi(this)` is called.
4. `Help` replaces the buttons with the help page: the heading `GameText.HelpTitle` (`Controls`) and one line per entry of `GameText.HelpLines`, then a `Back` button (`GameText.HelpBack`). `Back` or `UI/Cancel` returns to the main page.

   | Line |
   |---|
   | `Move: W, A, S, D` |
   | `Look: mouse or arrow keys` |
   | `Sprint: Shift. Jump: Space` |
   | `Use tool: left mouse button` |
   | `Interact, open doors, empty the bag: E` |
   | `Switch tools: 1 to 8 or mouse wheel` |
   | `Pause: Esc` |

5. `Save and Exit` raises `Exiting`, then calls `Application.Quit()`, and in the Editor sets `EditorApplication.isPlaying = false`. `SAVE-4` saves on `Exiting`; until then the button only exits.
6. Up and Down arrows, or the mouse, move focus between buttons; `UI/Submit` (Enter) presses the focused one. `Resume` has focus when the menu opens.
7. `OnApplicationFocus(false)` pauses when not already paused.
8. `Start Over` replaces the buttons with a confirmation: the heading `GameText.StartOverTitle` (`Start over?`), the warning `GameText.StartOverWarning`, then `Cancel` (`GameText.StartOverCancel`, focused) and `Delete Progress and Start Over` (`GameText.StartOverConfirm`). `Cancel` or `UI/Cancel` returns to the main page with `Start Over` focused. The confirm button calls `session.Saves.StartOver()` (docs/specs/09-persistence.md rule 3.6.6), resumes, and reloads the active scene, which starts a new game in that level.
9. `PauseController` raises `Paused`, `Resumed` and `Exiting` C# events for other shell components (`SAVE-4` saves on `Paused` and `Exiting`).

## 4. Types

```csharp
// Scripts/Core/Player/MovementMath.cs, namespace Golden.Core.Player
public static class MovementMath
{
    public static double TargetSpeed(double moveSpeedMetersPerSecond, bool sprinting, double sprintMultiplier);
    public static double JumpVelocity(double jumpHeightMeters, double gravityMetersPerSecond2);   // sqrt(2 x g x h)
    public static Vector2 Accelerate(Vector2 current, Vector2 target, double accelerationMetersPerSecond2, double deltaSeconds);
    public static Vector2 ClampInput(Vector2 move);                                              // length at most 1
}

// Scripts/Core/Player/CoyoteTimer.cs
public sealed class CoyoteTimer
{
    public CoyoteTimer(double windowSeconds);
    public void Update(bool grounded, double deltaSeconds);
    public bool CanJump { get; }
    public void ConsumeJump();
    public void Reset();                       // back to a new timer; PlayerMotor.Teleport calls it
}

// Scripts/Runtime/Player/PlayerInputReader.cs, namespace Golden.Runtime.Player
public sealed class PlayerInputReader : MonoBehaviour
{
    public GoldenInput Input { get; }
    public bool HasUiOwner { get; }
    public void OpenUi(object owner);
    public void CloseUi(object owner);
}

// Scripts/Runtime/Player/PlayerMotor.cs
public sealed class PlayerMotor : MonoBehaviour, IGameRootConsumer
{
    [SerializeField] private PlayerInputReader? input;
    [SerializeField] private CharacterController? controller;
    public const float GroundedVerticalVelocity = -2f;
    public bool IsGrounded { get; }
    public Vector3 Velocity { get; }
    public void Teleport(Vector3 position);   // disables the controller, moves, re-enables, zeroes velocity
}

// Scripts/Runtime/Player/PlayerLook.cs
public sealed class PlayerLook : MonoBehaviour, IGameRootConsumer
{
    [SerializeField] private PlayerInputReader? input;
    [SerializeField] private Transform? cameraPivot;
    [SerializeField] private float pitchLimitDegrees = 85f;
    public Camera ViewCamera { get; }
    public float Pitch { get; }                // degrees, positive looking down
}

// Scripts/Runtime/Player/PauseController.cs
public sealed class PauseController : MonoBehaviour, IGameRootConsumer
{
    [SerializeField] private PlayerInputReader? input;
    public bool IsPaused { get; }
    public event Action? Paused;
    public event Action? Resumed;
    public event Action? Exiting;
    public void Pause();
    public void Resume();
    public void ShowHelp();
    public void ShowMain();
    public void SaveAndExit();
    public bool HelpShowing { get; }
}
```

`System.Numerics.Vector2` is used in `Golden.Core`; the runtime converts to and from `UnityEngine.Vector2`.

## 5. Configuration

`PlaygroundPlayer` (`ARC-2`) holds every value this spec reads. Prefab values: controller dimensions of rule 3.3.1, `pitchLimitDegrees` 85.

## 6. Unity Components

| Component | Assembly | File | Does |
|---|---|---|---|
| `PlayerInputReader` | `Golden.Runtime` | `Scripts/Runtime/Player/PlayerInputReader.cs` | Rules 3.2 |
| `PlayerMotor` | `Golden.Runtime` | `Scripts/Runtime/Player/PlayerMotor.cs` | Rules 3.3 |
| `PlayerLook` | `Golden.Runtime` | `Scripts/Runtime/Player/PlayerLook.cs` | Rules 3.4 |
| `PauseController` | `Golden.Runtime` | `Scripts/Runtime/Player/PauseController.cs` | Rules 3.5, on the root `PauseMenu` |

`Assets/Prefabs/Player/Player.prefab`: root `Player` on layer `Player` with `CharacterController`, `PlayerInputReader`, `PlayerMotor`, `PlayerLook`; child `CameraPivot` at (0, 1.65, 0) holding `Camera` (field of view 75, near clip 0.05 m, tag `MainCamera`) and `AudioListener`. The prefab has no renderer.

## 7. Playground

1. `PLR-1` deletes the root `Main Camera`, places `Player.prefab` at (0, 0, -8) with yaw 0 (facing +z), and appends `PlayerMotor` and `PlayerLook` to the `GameRoot` `consumers` array. `PLR-3` adds the root `PauseMenu`, holding the menu's `UIDocument` and `PauseController` (with `input` set to the player's `PlayerInputReader`), and appends it to the `consumers` array.
2. `PLR-2` extends `PlaygroundBuilder.Rebuild()` to create a root `TestFeatures` object on layer `Environment`, using `Wall.mat`, holding:

   | Object | Center | Size (x, y, z) |
   |---|---|---|
   | `Step1` to `Step5` | (13, 0.1 x n, -6.2 + 0.4 x n) for n = 1 to 5 | (2, 0.2 x n, 0.4) |
   | `BoxLow` | (13, 0.5, -3) | (1.2, 1.0, 1.2) |
   | `BoxHigh` | (13, 0.75, -1.2) | (1.2, 1.5, 1.2) |

3. `Rebuild()` deletes and recreates `TestFeatures` the same way it does `Room`.

## 8. Tests

| Tier | Class | Cases |
|---|---|---|
| Unit (EditMode) | `MovementMathTests` | `TargetSpeed` with and without sprint; `JumpVelocity(1, 20)` is `sqrt(40)`; `Accelerate` reaches the target without overshoot, moves at most `a x dt`, and decelerates toward zero |
| Unit (EditMode) | `CoyoteTimerTests` | Can jump while grounded; can jump within the window after leaving ground; cannot after the window; one jump per airtime; landing re-arms |
| Functional (PlayMode) | `PlayerMoveTests` | Holding W for 1.0 s from rest moves `v - v^2 / (2a)` within 0.15 m, with `v` 4.5 and `a` 40; walking into `WallNorth` stops at it; with a stat source adding 100% `MOVE_SPEED`, the same hold moves within 0.15 m of the value for `v` 9 |
| Functional (PlayMode) | `PlayerJumpTests` | Sprint plus W for 1.0 s moves the formula's value for `v` 7.2 within 0.15 m; the player climbs `Step1` to `Step5` by walking; jumping onto `BoxLow` succeeds; `BoxHigh` cannot be climbed; jump during the coyote window after walking off `BoxLow` succeeds |
| Functional (PlayMode) | `PauseTests` | Esc pauses: playtime stops, W moves nothing, cursor free, the menu shows its three buttons readable with `Resume` focused; clicking `Resume` resumes; Esc on the main page resumes; time scale returns to its value before the pause; `Help` shows every help line readable and Esc or `Back` returns to the buttons; `SaveAndExit` raises `Exiting` once; focus loss pauses; `OpenUi` disables movement and frees the cursor, and `CloseUi` restores both |
| Functional (PlayMode) | `KeyLookTests` | Holding Right for 1.0 s turns yaw by 120 degrees within 1; Up raises the view; Down past the limit stops at 85; arrows do nothing while paused |

PlayMode tests drive input through `InputTestFixture` with a `Keyboard` and a `Mouse` device added, set `Time.captureDeltaTime` to 1/60 s so every frame lasts the same on any machine (and restore it to 0 in `TearDown`), advance with `yield return null`, and measure time from `Time.deltaTime` sums.

## 9. Legs

### PLR-1: Walk and look

1. Requires: ARC-2.
2. Build: `GoldenInput.inputactions` and `GoldenInput.cs`; `MovementMath.TargetSpeed` and `Accelerate`; `PlayerInputReader`; `PlayerMotor` with rules 3.3.1, 3.3.3, 3.3.4, 3.3.5, 3.3.8 and 3.3.9, and rule 3.3.2 without sprint; `PlayerLook`; `Player.prefab`; playground changes of 7.1.
3. Tests: `MovementMathTests` for the two methods; `PlayerMoveTests`.
4. Done when: `node scripts/unity.mjs verify` passes.
5. Playground check: Press Play, walk with W, A, S, D and look with the mouse; the walls stop you.

### PLR-2: Sprint and jump

1. Requires: PLR-1.
2. Build: `MovementMath.JumpVelocity`; `CoyoteTimer`; sprint, jump and ceiling rules 3.3.2, 3.3.6, 3.3.7 in `PlayerMotor`; `TestFeatures` of 7.2 in `PlaygroundBuilder`; rebuild and commit the scene.
3. Tests: remaining `MovementMathTests`; `CoyoteTimerTests`; `PlayerJumpTests`.
4. Done when: `node scripts/unity.mjs verify` passes.
5. Playground check: Sprint across the room with Shift; climb the steps; jump onto the low box; fail to get onto the high box.

### PLR-3: Pause menu

1. Requires: PLR-2, HUD-1.
2. Build: `OpenUi` and `CloseUi` behavior of 3.2.3 in `PlayerInputReader`; `PauseController` with the menu of rule 3.5; `PauseMenu.uxml` and `.uss`; add it to the `consumers` array; `PauseTitle`, `PauseResume`, `PauseHelp`, `PauseSaveAndExit`, `HelpTitle`, `HelpLines` and `HelpBack` in `GameText`.
3. Tests: `PauseTests`.
4. Done when: `node scripts/unity.mjs verify` passes.
5. Playground check: Esc opens the menu and frees the cursor; Resume or Esc resumes; Help lists the controls and Back returns; Save and Exit leaves Play Mode; clicking another window pauses.

### PLR-4: Arrow-key look

1. Requires: PLR-1.
2. Build: the `LookKeys` action; `keyLookDegreesPerSecond` on `PlayerConfig` and `PlayerDefinition`, 120 in `PlaygroundPlayer`; rule 3.4.3 in `PlayerLook`.
3. Tests: `KeyLookTests`.
4. Done when: `node scripts/unity.mjs verify` passes.
5. Playground check: Look around with the arrow keys alone; the mouse still works.

## Appendix: Implementation Progress

1. 2026-12-30, PLR-1: `GoldenInput.inputactions` and its generated class, `MovementMath.TargetSpeed`, `Accelerate` and `ClampInput`, `PlayerInputReader` (the owner set of 3.2 is built here, because `PlayerMotor` and `PlayerLook` read `HasUiOwner`), `PlayerMotor` without sprint and jump, `PlayerLook`, `Player.prefab` at (0, 0, -8), and both consumers on `GameRoot`. `NamingConventionTests` skips the generated `GoldenInput`. `PlayerMoveTests` (walk distance, `WallNorth`, the `MOVE_SPEED` modifier, mouse look) and `MovementMathTests` pass in the Editor.
2. 2026-12-30, PLR-2: `MovementMath.JumpVelocity`, `CoyoteTimer`, sprint, jump and the ceiling stop in `PlayerMotor`, and `TestFeatures` in `PlaygroundBuilder`, rebuilt into the scene. In the Editor: 18 PlayMode tests (including every `PlayerJumpTests` case) and every EditMode test pass.
3. 2026-12-30, PLR-2 fix: batch-mode PlayMode runs exposed the controller's default min move distance and frame-rate-dependent test timing. The prefab now sets min move distance 0 and the movement tests pin frame time. `node scripts/unity.mjs verify` passes: 124 EditMode, coverage 100% for every gated class, 18 PlayMode, development build.
4. 2026-12-30, PLR-4, PLR-3: PLR-4: the `Gameplay/LookKeys` arrow composite, `keyLookDegreesPerSecond` (120 in `PlaygroundPlayer`) on `PlayerConfig`, `PlayerDefinition` and `ConfigValidator`, and rule 3.4.3 in `PlayerLook`. PLR-3: `PauseController` on the root `PauseMenu` with `PauseMenu.uxml` and `.uss` (Resume, Help with the controls list, Save and Exit raising `Exiting` once through a quit seam tests replace), focus on Resume, and the pause and help text in `GameText`. Focus loss is ignored in batch mode so a batch test run never pauses itself. `KeyLookTests` (7) and `PauseTests` (8) pass; EditMode 376 of 376, PlayMode 167 of 167 in the Editor.
