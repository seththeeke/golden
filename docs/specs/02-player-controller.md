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
   | `Gameplay` | `Sprint` | Button | Left Shift |
   | `Gameplay` | `Jump` | Button | Space |
   | `Gameplay` | `Interact` | Button | E |
   | `Gameplay` | `UsePrimary` | Button | Left mouse button |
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
3. Look is ignored while paused or while the reader has a UI owner.

### 3.5 Pause

1. `Gameplay/Pause` while playing pauses: `session.Paused = true`, the current `Time.timeScale` is remembered and set to 0, `OpenUi(this)` is called, and the overlay shows `GameText.PauseOverlay` (`Paused. Esc to resume. Q to quit.`) centered in white on a translucent black backing.
2. `UI/Cancel` while paused resumes: the overlay hides, `Time.timeScale` returns to the remembered value, `session.Paused = false`, and `CloseUi(this)` is called. Cancel while not paused does nothing in `PauseController`.
3. `UI/Quit` while paused calls `Application.Quit()`, and in the Editor sets `EditorApplication.isPlaying = false`.
4. `OnApplicationFocus(false)` pauses when not already paused.
5. `PauseController` raises `Paused` and `Resumed` C# events for other shell components (`SAVE-4` saves on `Paused`).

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
    public void Pause();
    public void Resume();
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
| `PauseController` | `Golden.Runtime` | `Scripts/Runtime/Player/PauseController.cs` | Rules 3.5 |

`Assets/Prefabs/Player/Player.prefab`: root `Player` on layer `Player` with `CharacterController`, `PlayerInputReader`, `PlayerMotor`, `PlayerLook`, `PauseController`; child `CameraPivot` at (0, 1.65, 0) holding `Camera` (field of view 75, near clip 0.05 m, tag `MainCamera`) and `AudioListener`. The prefab has no renderer.

## 7. Playground

1. `PLR-1` deletes the root `Main Camera`, places `Player.prefab` at (0, 0, -8) with yaw 0 (facing +z), and appends `PlayerMotor`, `PlayerLook` and `PauseController` to the `GameRoot` `consumers` array.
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
| Functional (PlayMode) | `PauseTests` | Esc pauses: playtime stops, W moves nothing, cursor free; Esc resumes; time scale returns to its value before the pause; focus loss pauses; `OpenUi` disables movement and frees the cursor, and `CloseUi` restores both |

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

### PLR-3: Pause

1. Requires: PLR-2.
2. Build: `OpenUi` and `CloseUi` behavior of 3.2.3 in `PlayerInputReader`; `PauseController` with its overlay; add it to the `consumers` array; `Scripts/Runtime/Text/GameText.cs`, `public static class GameText` in `Golden.Runtime.Text`, holding `public const string PauseOverlay = "Paused. Esc to resume. Q to quit.";`. Every player-facing string of later legs is added to `GameText`.
3. Tests: `PauseTests`.
4. Done when: `node scripts/unity.mjs verify` passes.
5. Playground check: Esc pauses and frees the cursor; Esc resumes; Esc then Q leaves Play Mode; clicking another window pauses.

## Appendix: Implementation Progress

1. 2026-12-30, PLR-1: `GoldenInput.inputactions` and its generated class, `MovementMath.TargetSpeed`, `Accelerate` and `ClampInput`, `PlayerInputReader` (the owner set of 3.2 is built here, because `PlayerMotor` and `PlayerLook` read `HasUiOwner`), `PlayerMotor` without sprint and jump, `PlayerLook`, `Player.prefab` at (0, 0, -8), and both consumers on `GameRoot`. `NamingConventionTests` skips the generated `GoldenInput`. `PlayerMoveTests` (walk distance, `WallNorth`, the `MOVE_SPEED` modifier, mouse look) and `MovementMathTests` pass in the Editor.
2. 2026-12-30, PLR-2: `MovementMath.JumpVelocity`, `CoyoteTimer`, sprint, jump and the ceiling stop in `PlayerMotor`, and `TestFeatures` in `PlaygroundBuilder`, rebuilt into the scene. In the Editor: 18 PlayMode tests (including every `PlayerJumpTests` case) and every EditMode test pass.
3. 2026-12-30, PLR-2 fix: batch-mode PlayMode runs exposed the controller's default min move distance and frame-rate-dependent test timing. The prefab now sets min move distance 0 and the movement tests pin frame time. `node scripts/unity.mjs verify` passes: 124 EditMode, coverage 100% for every gated class, 18 PlayMode, development build.
