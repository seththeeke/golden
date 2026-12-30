# Interaction

Status: Draft, 2026-12-30.

Builds the one way the player operates objects: look at a station within reach, see its prompt under the crosshair, press E. The garbage bin (`ECO-2`) and the pantry (`UPG-3`) implement it; later doors and switches use the same contract.

## 1. Dependencies

| Leg | Provides | Used as |
|---|---|---|
| `FND-1` | Layers `Environment` (6), `Station` (7) | Focus ray mask |
| `ARC-1` | `IGameRootConsumer.Bind(GameSession)` in `Golden.Core.Session` | Binding the scanner |
| `ARC-1` | `PlayerDefinition.InteractDistanceMeters` | Focus ray length |
| `PLR-1` | `PlayerInputReader.Input.Gameplay.Interact`, `PlayerInputReader.HasUiOwner`, `PlayerLook.ViewCamera` | Press and ray origin |
| `ARC-1` | `GameSession.Paused` | No focus while paused |
| `HUD-1` | `HudController.SetPrompt(string? text, bool usable)` | Prompt display |

## 2. Scope

1. `IInteractable`, `InteractionScanner` and `InteractableHighlight`, all in `Golden.Runtime`.
2. Out of scope: what each station does (its own spec).

## 3. Rules

1. Every frame, when the session is not paused and the input reader has no UI owner, the scanner casts one ray from `ViewCamera`'s position along its forward axis, of length `InteractDistanceMeters`, against layers `Environment` and `Station`, ignoring triggers.
2. When the first hit is on layer `Station` and `GetComponentInParent<IInteractable>()` on the hit collider returns a component, that component is focused. Otherwise nothing is focused. An `Environment` collider in front of a station therefore blocks it.
3. While paused or while the input reader has a UI owner, nothing is focused.
4. When the focus changes, the scanner calls `SetHighlighted(false)` on the old focus's `InteractableHighlight` and `SetHighlighted(true)` on the new one's, when present, and raises `FocusChanged`.
5. Every frame the scanner sets the prompt: with no focus, `SetPrompt(null, false)`; when `CanInteract(out reason)` is true, `SetPrompt("E  " + Prompt, true)`; otherwise `SetPrompt(reason, false)`.
6. When `Interact` was pressed this frame and the focus's `CanInteract` is true, the scanner calls `Interact()` once. Holding E does not repeat.
7. Interactables call simulation methods on the session and never change `GameState` themselves.
8. `InteractableHighlight.SetHighlighted(true)` sets `_BaseColor` on each of its renderers through a `MaterialPropertyBlock` to the shared material's base color blended 35% toward white. `SetHighlighted(false)` clears the property block.

## 4. Types

```csharp
// Scripts/Runtime/Interaction/IInteractable.cs, namespace Golden.Runtime.Interaction
public interface IInteractable
{
    string Prompt { get; }
    bool CanInteract(out string reason);
    void Interact();
}

// Scripts/Runtime/Interaction/InteractionScanner.cs
public sealed class InteractionScanner : MonoBehaviour, IGameRootConsumer
{
    [SerializeField] private PlayerInputReader? input;
    [SerializeField] private PlayerLook? look;
    [SerializeField] private HudController? hud;
    public IInteractable? Focused { get; }
    public event Action<IInteractable?>? FocusChanged;
}

// Scripts/Runtime/Interaction/InteractableHighlight.cs
public sealed class InteractableHighlight : MonoBehaviour
{
    [SerializeField] private Renderer[] renderers = Array.Empty<Renderer>();
    public bool IsHighlighted { get; }
    public void SetHighlighted(bool highlighted);
}
```

## 5. Configuration

`PlaygroundPlayer.interactDistance` 2.5 m (`ARC-2`).

## 6. Unity Components

| Component | Assembly | File | Does |
|---|---|---|---|
| `InteractionScanner` | `Golden.Runtime` | `Scripts/Runtime/Interaction/InteractionScanner.cs` | Rules 1 to 7 |
| `InteractableHighlight` | `Golden.Runtime` | `Scripts/Runtime/Interaction/InteractableHighlight.cs` | Rule 8 |

`InteractionScanner` sits on the `Player` prefab root, with `input`, `look` and `hud` assigned, and is appended to the `GameRoot` `consumers` array.

## 7. Playground

No station yet. The bin arrives in `ECO-2` and the pantry in `UPG-3`.

## 8. Tests

| Tier | Class | Cases |
|---|---|---|
| Functional (PlayMode) | `InteractionTests` | A `TestInteractable` cube on layer `Station` 2.0 m ahead is focused and highlighted; at 3.0 m it is not; a wall cube on `Environment` between them blocks focus; of two stations in line the nearer is focused; one E press calls `Interact` exactly once and holding E for 30 frames adds no calls; with `CanInteract` false the prompt shows the reason with `usable` false and E calls nothing; while paused nothing is focused and the prompt is hidden; turning away clears the highlight |

`TestInteractable` lives in `Assets/Tests/PlayMode/Interaction/` and counts `Interact` calls, with settable `Prompt`, `CanInteract` result and reason.

## 9. Legs

### INT-1: Interaction

1. Requires: PLR-2, HUD-1.
2. Build: the three types of section 4; the scanner on `Player.prefab` and in `consumers`.
3. Tests: `InteractionTests`.
4. Done when: `node scripts/unity.mjs verify` passes.
5. Playground check: None. The bin in `ECO-2` is the first thing to interact with.

## Appendix: Implementation Progress

1. 2026-12-30, INT-1: Section 4: `IInteractable`, `InteractionScanner` and `InteractableHighlight`. `PlaygroundBuilder.WirePlayer` adds the scanner to `Player.prefab` with its `PlayerInputReader` and `PlayerLook`. The scene instance points `hud` at the playground `Hud`, an override on the prefab instance, because a prefab cannot reference a scene object. The scanner is bound after `PlayerLook` in `consumers`. The 8 `InteractionTests` pass in the Editor.
