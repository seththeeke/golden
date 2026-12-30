# Container

Status: Draft, 2026-12-30.

Builds the one container the player carries: a capacity in hair, contents filled by collection and emptied by depositing, warnings at 75%, 90% and 100% full, and a placeholder sack in view that swells as it fills. Fill never changes movement speed.

## 1. Dependencies

| Leg | Provides | Used as |
|---|---|---|
| `ARC-1` | `ContainerId`, `Catalog<TId, TItem>`, `GameDefinition`, `LevelDefinition`, `GameState`, `GameSession`, `IGameEvents`, `ConfigValidator`, `IGameRootConsumer`, `TestDefinitions` | Extended per `docs/specs/01-architecture-and-data-model.md` section 3.8 |
| `ARC-2` | `BalanceProfile`, `LevelConfig`, `DefinitionBuilder` | Container assets and the starting container |
| `PLR-1` | `Player.prefab` child `CameraPivot` | Parent of the sack |
| `HUD-1` | `HudController.ShowMessage(string)` | Warning messages |
| `COL-3` | `GameText.ContainerFull` in `Golden.Runtime.Text` (`PLR-3`) | Full message text |

## 2. Scope

1. `CTR-1`: container definitions, state, `ContainerSystem`, config and the two container assets.
2. `CTR-2`: `ContainerMessages` and `HeldContainerView`.
3. Out of scope: the HUD container bar (`docs/specs/10-hud-and-devtools.md`), buying containers (`docs/specs/08-pantry-and-upgrades.md`), depositing (`docs/specs/07-economy-and-disposal.md`).

## 3. Rules

1. The player carries exactly one container. A new game carries the level's starting container, empty.
2. `Add(amount)` throws `ArgumentOutOfRangeException` for a negative, NaN or infinite amount. It accepts `min(amount, SpaceHair)`, adds it to the contents, and returns the accepted amount.
3. `SpaceHair` is `capacity - contents`. `FillFraction` is `contents / capacity`.
4. `Empty()` sets the contents to 0 and returns what it removed. Depositing and the developer empty command are its only callers.
5. `Replace(id)` throws `KeyNotFoundException` for an id missing from the catalog. Otherwise it changes the carried container and keeps the contents, clamped to the new capacity.
6. Warning thresholds are an ascending list of fractions (0.75, 0.90, 1.00). Each threshold is armed while `FillFraction` is below it. When a change raises `FillFraction` to or past an armed threshold, `ContainerThresholdReached` is published for it and it disarms. Several thresholds crossed by one change publish in ascending order. A threshold re-arms when `FillFraction` falls below it. On construction, thresholds at or below the current fill start disarmed.
7. Every change of contents or of the carried container publishes `ContainerChanged`. A call that changes nothing publishes nothing.
8. `DevFill()` calls `Add(SpaceHair)`.
9. Fill has no effect on movement.
10. `ContainerMessages` shows `GameText.ContainerWarning(threshold)` through `ShowMessage` for each `ContainerThresholdReached`. `GameText.ContainerWarning` returns `GameText.ContainerFull` for 1.00 and above, `Container almost full.` for 0.90 and above, and otherwise `Container <threshold as a whole percent>% full.`
11. `HeldContainerView` shows a sphere primitive without collider under `CameraPivot` at local (-0.35, -0.35, 0.6), uniformly scaled to `0.12 x (0.6 + 0.4 x FillFraction)` m. Its `_BaseColor`, set through a `MaterialPropertyBlock` on `Wall.mat`, is `#8C8C8C` below a full container and `#C0392B` when full. It updates on `ContainerChanged`.

## 4. Types

### 4.1 CTR-1, Golden.Core

```csharp
// Scripts/Core/Containers/ContainerDefinition.cs, namespace Golden.Core.Containers
public sealed record ContainerDefinition(ContainerId Id, string DisplayName, int Tier, double CapacityHair);

// Scripts/Core/Containers/ContainerRules.cs
public sealed record ContainerRules(IReadOnlyList<double> WarningThresholds);

// Scripts/Core/Containers/ContainerState.cs
public sealed class ContainerState
{
    public ContainerId ContainerId { get; internal set; }
    public double ContentsHair { get; internal set; }
}

// Scripts/Core/Containers/ContainerSystem.cs
public sealed class ContainerSystem
{
    public ContainerSystem(GameDefinition definition, GameState state, IGameEvents events);
    public ContainerDefinition Current { get; }
    public double ContentsHair { get; }
    public double CapacityHair { get; }
    public double SpaceHair { get; }
    public double FillFraction { get; }
    public double Add(double amount);
    public double Empty();
    public void Replace(ContainerId id);
    public void DevFill();
}

// Scripts/Core/Containers/ContainerChanged.cs, ContainerThresholdReached.cs
public sealed record ContainerChanged(ContainerId ContainerId, double ContentsHair, double CapacityHair, double FillFraction);
public sealed record ContainerThresholdReached(double Threshold);
```

| Type | Change |
|---|---|
| `LevelDefinition` | Appends `ContainerId StartingContainerId` |
| `GameDefinition` | Appends `Catalog<ContainerId, ContainerDefinition> Containers, ContainerRules ContainerRules` |
| `GameState` | Adds `public ContainerState Container`; `CreateNew` sets the starting container with contents 0 |
| `GameSession` | Adds `public ContainerSystem Container`, constructed before `Collection` |
| `TestDefinitions` | `SmallBag()` and `LaundrySack()` with the values of section 5; `Game()` holds both and `ContainerRules([0.75, 0.90, 1.00])`; `Level()` starts with `small-bag` |
| `ConfigValidator` | Capacity finite and above 0; tier 1 or more; display name not empty; thresholds each above 0 and at most 1, strictly ascending; starting container in the catalog |

### 4.2 CTR-1, Golden.Config

```csharp
// Scripts/Config/ContainerConfig.cs
[CreateAssetMenu(menuName = "Golden/Container Config")]
public sealed class ContainerConfig : ScriptableObject
{
    [SerializeField] private string containerId = "";
    [SerializeField] private string displayName = "";
    [SerializeField] private int tier;
    [SerializeField] private float capacity;
    public ContainerDefinition ToDefinition();
}
```

`BalanceProfile` adds `[SerializeField] private ContainerConfig[] containers` and `[SerializeField] private float[] containerWarningThresholds`. `LevelConfig` adds `[SerializeField] private ContainerConfig? startingContainer`.

### 4.3 CTR-2, Golden.Runtime and Golden.Presentation

```csharp
// Scripts/Runtime/Containers/ContainerMessages.cs, namespace Golden.Runtime.Containers
public sealed class ContainerMessages : MonoBehaviour, IGameRootConsumer
{
    [SerializeField] private HudController? hud;
}

// Scripts/Presentation/Containers/HeldContainerView.cs, namespace Golden.Presentation.Containers
public sealed class HeldContainerView : MonoBehaviour, IGameRootConsumer
{
    [SerializeField] private Material? sackMaterial;
    public float DisplayedScale { get; }
}
```

`GameText` adds `public static string ContainerWarning(double threshold)`.

## 5. Configuration

Container assets in `Assets/Config/Catalog/Containers/`, both listed in `PlaygroundBalance.containers`:

| Asset | `containerId` | `displayName` | Tier | Capacity |
|---|---|---|---|---|
| `SmallBag` | `small-bag` | `Small Bag` | 1 | 100 hair |
| `LaundrySack` | `laundry-sack` | `Laundry Sack` | 2 | 500 hair |

`PlaygroundBalance.containerWarningThresholds` is 0.75, 0.90, 1.00. `PlaygroundLevel.startingContainer` is `SmallBag`.

## 6. Unity Components

| Component | Assembly | File | Does |
|---|---|---|---|
| `ContainerMessages` | `Golden.Runtime` | `Scripts/Runtime/Containers/ContainerMessages.cs` | Rule 10 |
| `HeldContainerView` | `Golden.Presentation` | `Scripts/Presentation/Containers/HeldContainerView.cs` | Rule 11 |

`ContainerMessages` sits on the `Player` prefab root and `HeldContainerView` on a `HeldContainer` child of `CameraPivot`; both are appended to `consumers`.

## 7. Playground

No new objects.

## 8. Tests

| Tier | Class | Cases |
|---|---|---|
| Unit (EditMode) | `ContainerSystemTests` | A new game carries an empty small bag; `Add` accepts up to space and returns it; negative, NaN, infinite throw; `Empty` returns the contents; `Replace` keeps contents and clamps to a smaller capacity; unknown id throws; `ContainerChanged` on each change and none for a zero add |
| Unit (EditMode) | `ContainerThresholdTests` | Adding 80 publishes 0.75; adding 100 to an empty bag publishes 0.75, 0.90, 1.00 in order; no repeat while above; `Empty` re-arms all three; construction with 95 contents arms only 1.00; `Replace` with a larger container re-arms thresholds now above the fill |
| Unit (EditMode) | `ContainerValidatorTests` | Each `ConfigValidator` rule of section 4.1 |
| Unit (EditMode) | `ContainerConfigTests` (Config) | `ToDefinition` values; thresholds conversion; a missing `startingContainer` is reported |
| Functional (PlayMode) | `ContainerFeedbackTests` | `DevFill` shows `Container full. Empty it at the bin.` in the message feed; adding 76 shows `Container 75% full.`; the sack scale grows with fill and turns red when full; walking speed is the same with a full and an empty container |

## 9. Legs

### CTR-1: Container simulation

1. Requires: COL-1.
2. Build: sections 4.1 and 4.2; the two container assets; the `PlaygroundBalance` and `PlaygroundLevel` fields.
3. Tests: `ContainerSystemTests`, `ContainerThresholdTests`, `ContainerValidatorTests`, `ContainerConfigTests`.
4. Done when: `node scripts/unity.mjs verify` passes.
5. Playground check: None.

### CTR-2: Container feedback

1. Requires: COL-3.
2. Build: section 4.3 following rules 10 and 11; both components on the prefab and in `consumers`.
3. Tests: `ContainerFeedbackTests`.
4. Done when: `node scripts/unity.mjs verify` passes.
5. Playground check: Pluck a ring pile with tweezers until the bag is full: see the 75%, almost full and full messages, and the sack in the lower left swell and turn red.

## Appendix: Implementation Progress

None yet.
