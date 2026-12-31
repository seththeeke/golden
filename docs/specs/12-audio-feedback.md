# Audio Feedback

Status: Draft, 2026-12-30.

Builds sound as a primitive per action: every player action plays a named cue through one cue bank and one player. In Phase 1 every tool shares one collection sound, every clip is generated in code, and no audio file is committed. A tool gets its own sound, and a cue gets a real clip, by assigning clips in the bank with no code change.

## 1. Dependencies

| Leg | Provides | Used as |
|---|---|---|
| `ARC-1` | `GameSession` (`Events`, `Paused`), `IGameEvents.Subscribe<T>`, `IGameRootConsumer`, `PlayerDefinition.StrideMeters` | Events and binding |
| `COL-2` | `ToolActivated`, `ToolUsed`, `CollectingChanged`, `CollectionDenied` (with `EquipmentId`) | Collection cues |
| `CTR-1` | `ContainerThresholdReached(double Threshold)` | Warning cue |
| `ECO-1` | `HairDeposited` | Deposit cue |
| `UPG-1` | `ItemPurchased`, `PurchaseRejected` | Purchase cues |
| `PLR-2` | `PlayerMotor` grounded, jump and landing logic | Step, jump and land events |
| `PLR-3` | `PauseController.Pause()`, `Resume()` | Pause panel cue, published when `PLR-3` lands |
| `UPG-3` | `PantryPanel.Open()`, `Close()` | Pantry panel cues |
| `HUD-2` | `DevPanel.Toggle()` | Developer panel cues, published when `HUD-2` lands |

## 2. Scope

1. `SND-1`: `AudioCueId`, `AudioCueBank`, `AudioCuePlayer`, `AudioCueRouter`, `PlaceholderClipFactory`, `PanelToggled`, and the collection, container, deposit, purchase and panel cues.
2. `SND-2`: `StrideCounter`, `PlayerStepped`, `PlayerJumped`, `PlayerLanded`, and the footstep, jump and land cues.
3. Out of scope: an audio mixer and volume settings (Phase 2 menus spec), final clips, ambience and music (Phase 6).

## 3. Rules

### 3.1 Cues

| Cue | Plays on |
|---|---|
| `FOOTSTEP` | `PlayerStepped` |
| `JUMP` | `PlayerJumped` |
| `LAND` | `PlayerLanded` with `FallMeters` above 0.5 |
| `TOOL_SWING` | `ToolActivated`: every use of a tool, hit or miss |
| `COLLECT_USE` | `ToolUsed` |
| `COLLECT_LOOP` | Starts on `CollectingChanged` true, stops on `CollectingChanged` false |
| `COLLECT_DENIED` | `CollectionDenied` |
| `CONTAINER_WARNING` | `ContainerThresholdReached`, at pitch `0.5 + 0.75 x Threshold` |
| `DEPOSIT` | `HairDeposited` |
| `PURCHASE` | `ItemPurchased` |
| `PURCHASE_DENIED` | `PurchaseRejected` |
| `UI_OPEN` | `PanelToggled` with `IsOpen` true |
| `UI_CLOSE` | `PanelToggled` with `IsOpen` false |
| `DOOR_OPEN` | `DoorOpened`, added by `DOOR-2` (`docs/specs/13-doors.md` section 4.2) |

1. `AudioCueRouter` subscribes to these events on `Bind` and disposes the subscriptions on destroy. It never reads input or state.
2. For `COLLECT_USE` and `COLLECT_LOOP`, a bank override whose `equipmentId` equals the event's tool and that has clips replaces the cue's clips. Phase 1 has no overrides.
3. Every Phase 1 cue plays without spatialization (`spatialBlend` 0).

### 3.2 Bank and Player

1. Each bank entry has a cue, clips, volume, a pitch range, and a minimum interval between plays.
2. A play picks one clip: with one clip, that clip; with several, a random one other than the last played for that cue. An entry with no clips uses the placeholder for its cue.
3. A play within the cue's minimum interval of its last play is skipped. The pitch is a random value within the pitch range, times any pitch the router passes.
4. `AudioCuePlayer` owns `voiceCount` `AudioSource` components on its object. A one-shot uses a source that is not playing; when all are busy it takes the one-shot source that started earliest. A loop takes a source, sets `loop`, and keeps it until `StopLoop(handle)`. Starting a loop for a cue already looping does nothing.
5. Each frame the player sets `AudioListener.pause` to the session's `Paused`, so every sound pauses and resumes with the game.

### 3.3 Shell Events

1. `PlayerMotor` advances a `StrideCounter` by the horizontal distance moved each grounded frame and publishes one `PlayerStepped` per step it returns. Leaving the ground resets the counter to 0, so the first step after landing comes after a full stride.
2. `PlayerMotor` publishes `PlayerJumped` when a jump starts, and `PlayerLanded(peak height minus landing height)` on the first grounded frame after being airborne.
3. `PantryPanel.Open` and `Close`, `DevPanel.Toggle`, and `PauseController.Pause` and `Resume` publish `PanelToggled(<panel name>, isOpen)` with panel names `pantry`, `dev` and `pause`.
4. These events are records in `Golden.Core.Shell`. The shell publishes them on the session's bus only for facts the simulation cannot see.

### 3.4 Placeholder Clips

`PlaceholderClipFactory.Create(cue)` returns a mono 44,100 Hz `AudioClip` made with `AudioClip.Create` and `SetData`. Noise comes from a `System.Random` seeded with the cue's integer value, so each clip is the same every run. Each clip fades in and out over 5 ms, and the loop's first and last 10 ms crossfade so it loops without a click.

| Cue | Length | Sound | Peak |
|---|---|---|---|
| `FOOTSTEP` | 0.08 s | White noise through a one-pole low-pass (coefficient 0.2), decaying with time constant 0.02 s | 0.6 |
| `JUMP` | 0.12 s | Sine sweeping 300 to 500 Hz, decaying with time constant 0.05 s | 0.5 |
| `LAND` | 0.15 s | White noise through a one-pole low-pass (coefficient 0.08), decaying with time constant 0.04 s | 0.8 |
| `TOOL_SWING` | 0.1 s | White noise minus its one-pole low-pass (coefficient 0.1), shaped by a half-sine envelope over the clip | 0.25 |
| `COLLECT_USE` | 0.06 s | Sine at 1,200 Hz, decaying with time constant 0.015 s | 0.5 |
| `COLLECT_LOOP` | 1.0 s | White noise minus its one-pole low-pass (coefficient 0.05), then low-passed (coefficient 0.5) | 0.35 |
| `COLLECT_DENIED` | 0.15 s | Square wave at 110 Hz | 0.3 |
| `CONTAINER_WARNING` | 0.2 s | Sine at 880 Hz, decaying with time constant 0.08 s | 0.6 |
| `DEPOSIT` | 0.4 s | 0 to 0.1 s: the `LAND` sound; 0.1 to 0.4 s: sine sweeping 660 to 990 Hz, decaying with time constant 0.12 s | 0.8 |
| `PURCHASE` | 0.3 s | Sine at 784 Hz for 0.15 s, then 1,047 Hz for 0.15 s, each decaying with time constant 0.06 s | 0.6 |
| `PURCHASE_DENIED` | 0.25 s | Square wave at 110 Hz | 0.3 |
| `UI_OPEN` | 0.05 s | Sine at 1,500 Hz | 0.4 |
| `UI_CLOSE` | 0.05 s | Sine at 1,000 Hz | 0.4 |

## 4. Types

### 4.1 SND-1

```csharp
// Scripts/Core/Shell/PanelToggled.cs, namespace Golden.Core.Shell
public sealed record PanelToggled(string Panel, bool IsOpen);

// Scripts/Presentation/Audio/AudioCueId.cs, namespace Golden.Presentation.Audio
public enum AudioCueId { FOOTSTEP, JUMP, LAND, TOOL_SWING, COLLECT_USE, COLLECT_LOOP, COLLECT_DENIED, CONTAINER_WARNING, DEPOSIT, PURCHASE, PURCHASE_DENIED, UI_OPEN, UI_CLOSE }

// Scripts/Presentation/Audio/AudioCueEntry.cs, ToolCueOverride.cs
// Both keep private serialized fields with getters and a constructor taking every field (NamingConventionTests).
[Serializable] public sealed class AudioCueEntry
{ AudioCueId cue; AudioClip[] clips; float volume = 1f; float pitchMin = 1f; float pitchMax = 1f; float minIntervalSeconds; }
[Serializable] public sealed class ToolCueOverride
{ string equipmentId = ""; AudioClip[] useClips; AudioClip[] loopClips; }

// Scripts/Presentation/Audio/AudioCueBank.cs
[CreateAssetMenu(menuName = "Golden/Audio Cue Bank")]
public sealed class AudioCueBank : ScriptableObject
{
    [SerializeField] private AudioCueEntry[] cues = Array.Empty<AudioCueEntry>();
    [SerializeField] private ToolCueOverride[] toolOverrides = Array.Empty<ToolCueOverride>();
    [SerializeField] private int voiceCount = 12;
    public int VoiceCount { get; }
    public AudioCueEntry Entry(AudioCueId cue);            // throws KeyNotFoundException for a cue without an entry
    public IReadOnlyList<string> Validate();               // one line per cue without an entry, duplicate entry, pitchMin above pitchMax, or volume outside 0 to 1
}

// Scripts/Presentation/Audio/PlaceholderClipFactory.cs
public static class PlaceholderClipFactory { public static AudioClip Create(AudioCueId cue); }

// Scripts/Presentation/Audio/AudioCuePlayer.cs
public sealed class AudioCuePlayer : MonoBehaviour, IGameRootConsumer
{
    [SerializeField] private AudioCueBank? bank;
    public bool Play(AudioCueId cue, float pitchScale = 1f, AudioClip[]? clipsOverride = null);  // false when skipped
    public int StartLoop(AudioCueId cue, AudioClip[]? clipsOverride = null);                  // returns a handle
    public void StopLoop(int handle);
    public int BusyVoices { get; }
    public AudioCueId? LastPlayed { get; }
}

// Scripts/Presentation/Audio/AudioCueRouter.cs
public sealed class AudioCueRouter : MonoBehaviour, IGameRootConsumer
{
    [SerializeField] private AudioCuePlayer? player;
    [SerializeField] private AudioCueBank? bank;
}
```

### 4.2 SND-2

```csharp
// Scripts/Core/Shell/StrideCounter.cs, namespace Golden.Core.Shell
public sealed class StrideCounter
{
    public StrideCounter(double strideMeters);
    public int Advance(double meters);   // steps completed by this advance; throws for negative or non-finite meters
    public void Reset();
}

// Scripts/Core/Shell/PlayerStepped.cs, PlayerJumped.cs, PlayerLanded.cs
public sealed record PlayerStepped();
public sealed record PlayerJumped();
public sealed record PlayerLanded(double FallMeters);
```

## 5. Configuration

`Assets/Audio/CueBank.asset`, no clips assigned, no tool overrides, `voiceCount` 12:

| Cue | Volume | Pitch range | Minimum interval |
|---|---|---|---|
| `FOOTSTEP` | 0.4 | 0.9 to 1.1 | 0.1 s |
| `JUMP` | 0.5 | 1.0 to 1.0 | 0 |
| `TOOL_SWING` | 0.4 | 0.9 to 1.1 | 0 |
| `LAND` | 0.5 | 0.95 to 1.05 | 0.1 s |
| `COLLECT_USE` | 0.6 | 0.95 to 1.05 | 0 |
| `COLLECT_LOOP` | 0.5 | 1.0 to 1.0 | 0 |
| `COLLECT_DENIED` | 0.5 | 1.0 to 1.0 | 0.5 s |
| `CONTAINER_WARNING` | 0.7 | 1.0 to 1.0 | 0 |
| `DEPOSIT` | 0.8 | 1.0 to 1.0 | 0 |
| `PURCHASE` | 0.7 | 1.0 to 1.0 | 0 |
| `PURCHASE_DENIED` | 0.6 | 1.0 to 1.0 | 0.3 s |
| `UI_OPEN` | 0.5 | 1.0 to 1.0 | 0 |
| `UI_CLOSE` | 0.5 | 1.0 to 1.0 | 0 |

`PlaygroundPlayer.strideMeters` is 1.6 m (`ARC-2`).

## 6. Unity Components

| Component | Assembly | File | Does |
|---|---|---|---|
| `AudioCuePlayer` | `Golden.Presentation` | `Scripts/Presentation/Audio/AudioCuePlayer.cs` | Rules 3.2 |
| `AudioCueRouter` | `Golden.Presentation` | `Scripts/Presentation/Audio/AudioCueRouter.cs` | Rules 3.1 |
| `PlayerMotor` changes | `Golden.Runtime` | `Scripts/Runtime/Player/PlayerMotor.cs` | Rules 3.3.1, 3.3.2 |
| Panel changes | `Golden.Runtime` | `PantryPanel.cs`; `PauseController.cs` with `PLR-3` and `DevPanel.cs` with `HUD-2` | Rule 3.3.3 |

## 7. Playground

`SND-1` adds a root `Audio` object holding `AudioCuePlayer` and `AudioCueRouter` with `CueBank`, both appended to `consumers`. The `Player` keeps its `AudioListener`.

## 8. Tests

| Tier | Class | Cases |
|---|---|---|
| Unit (EditMode) | `StrideCounterTests` | 1.5 m gives 0 steps then 0.2 m gives 1; 3.3 m at once gives 2; `Reset` clears; negative and NaN throw |
| Functional (PlayMode) | `AudioBankTests` | `CueBank.Validate()` is empty; every cue's placeholder has the length of its table row and a peak within 0.01 of its row |
| Functional (PlayMode) | `AudioCueTests` | A tweezers click on nothing plays `TOOL_SWING` only; a tweezers click on a pile plays `TOOL_SWING` and `COLLECT_USE`; a lint roller roll plays `TOOL_SWING`; a full-container click plays `COLLECT_DENIED` and a second within 0.5 s is skipped; `DevFill` plays three `CONTAINER_WARNING`s; a deposit plays `DEPOSIT`; a purchase plays `PURCHASE` and an unaffordable one `PURCHASE_DENIED`; opening and closing the pantry play `UI_OPEN` and `UI_CLOSE`; 13 simultaneous one-shots never exceed 12 voices; setting the session paused sets `AudioListener.pause`. `COL-5` adds: holding the vacuum keeps one loop voice busy until release |
| Functional (PlayMode) | `FootstepTests` | Walking for 2 s publishes 5 or 6 `PlayerStepped` (9 m at 4.5 m/s over a 1.6 m stride, less acceleration); sprinting for 2 s publishes more; a jump publishes `PlayerJumped`; landing from `BoxLow` publishes `PlayerLanded` with about 1.0 m and plays `LAND`; standing still publishes none |

## 9. Legs

### SND-1: Cue framework

1. Requires: UPG-3.
2. Build: section 4.1 following rules 3.1, 3.2, 3.3.3 and 3.4; `CueBank.asset`; the `Audio` object; `PanelToggled` from `PantryPanel`.
3. Tests: `AudioBankTests`, `AudioCueTests`.
4. Done when: `node scripts/unity.mjs verify` passes.
5. Playground check: Click at nothing and hear a swing; pluck, fill the bag, deposit, buy something and roll with the lint roller, and hear a sound for each; open and close the pantry and hear the clicks.

### SND-2: Footsteps

1. Requires: SND-1.
2. Build: section 4.2 following rules 3.3.1 and 3.3.2.
3. Tests: `StrideCounterTests`, `FootstepTests`.
4. Done when: `node scripts/unity.mjs verify` passes.
5. Playground check: Walk, sprint and jump; footsteps quicken when sprinting and a landing thuds off the low box.

## Appendix: Implementation Progress

1. 2026-12-30, SND-1: `AudioCueBank`, `AudioCuePlayer` (12 voices, minimum intervals, loops, listener pause), `AudioCueRouter` on every collection, container, deposit, purchase and pantry event, `TOOL_SWING` on every tool use, generated placeholder clips, `CueBank.asset` and the root `Audio` object; `PantryPanel` publishes `PanelToggled("pantry")`. `AudioBankTests` and `AudioCueTests` pass. Committed with SND-2, since the router subscribes to its events.
2. 2026-12-30, SND-2: `StrideCounter`, `PlayerStepped`, `PlayerJumped`, `PlayerLanded`; `PlayerMotor` publishes a step every 1.6 m on the ground, the jump and the landing with its fall height. `StrideCounterTests` and `FootstepTests` pass; EditMode 357 of 357, PlayMode 135 of 135.
