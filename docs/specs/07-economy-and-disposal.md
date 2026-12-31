# Economy and Disposal

Status: Draft, 2026-12-30.

Builds the wallet and the garbage bin. Depositing empties the container and pays coins at 10 hair per coin. Coins are fractional, exact to 0.01 coin, and shown to one decimal place; hair worth less than 0.01 coin carries over to the next deposit, so no hair is lost to rounding.

## 1. Dependencies

| Leg | Provides | Used as |
|---|---|---|
| `ARC-1` | `GameDefinition`, `GameState`, `GameSession`, `IGameEvents`, `LifetimeStats` (`HairDeposited`, `CoinsEarned`, `Deposits`), `ConfigValidator`, `IGameRootConsumer`, `TestDefinitions` | Extended per `docs/specs/01-architecture-and-data-model.md` section 3.8 |
| `ARC-2` | `BalanceProfile`, `LevelConfig`, `DefinitionBuilder` | Economy config |
| `CTR-1` | `ContainerSystem.ContentsHair`, `ContainerSystem.Empty(): double` | Depositing |
| `INT-1` | `IInteractable` (`Prompt`, `CanInteract(out string)`, `Interact()`), `InteractableHighlight` | The bin station |
| `FND-1` | Layer `Station` (7) | Bin collider |
| `FND-4` | `PlaygroundBuilder.Rebuild()` | Places the bin |
| `HUD-1` | `GameText` in `Golden.Runtime.Text` | Prompt text |
| `HAIR-3` | `Hair.mat` | Particle material |

## 2. Scope

1. `ECO-1`: the economy types and `EconomySystem`, `CoinFormat`, `EconomyConfig`.
2. `ECO-2`: `GarbageBinStation`, `GarbageBinFeedback`, `GarbageBin.prefab` and its place in the playground.
3. Out of scope: spending (`docs/specs/08-pantry-and-upgrades.md`), the HUD coin display (`docs/specs/10-hud-and-devtools.md`).

## 3. Rules

### 3.1 Coins

1. The balance is a `decimal` that only ever holds multiples of 0.01. A new game starts at `StartingCoins`.
2. Deposits add to the balance; purchases (`docs/specs/08-pantry-and-upgrades.md`) subtract through `TrySpend`. The balance never goes below 0.
3. `TrySpend(cost)` throws `ArgumentOutOfRangeException` for a negative cost. It returns false and changes nothing when the balance is below the cost. Otherwise it subtracts the cost, adds it to `Lifetime.CoinsSpent`, and returns true.
4. `CoinFormat.Format(coins, currencyName)` rounds down to one decimal place and formats with thousands separators in the invariant culture, followed by a space and the currency name: 9.57 gives `9.5 coins`, 1204 gives `1,204.0 coins`. `CoinFormat.FormatAmount(coins)` gives the same without the name: `9.5`.

### 3.2 Deposit

`Deposit()`:

1. When the container holds no hair, publishes `DepositRejected(NOTHING_TO_DEPOSIT)` and returns `NOTHING_TO_DEPOSIT` with zeros, changing nothing.
2. Otherwise calls `ContainerSystem.Empty()` and takes the returned hair `h`. With carry `c` and rate `r` hair per coin: `cents = floor((h + c) x 100 / r + 1e-9)`; `earned = cents / 100` as a `decimal`; the new carry is `max(0, (h + c) - cents x r / 100)`.
3. Adds `earned` to the balance; adds `h` to `Lifetime.HairDeposited`, `earned` to `Lifetime.CoinsEarned`, and 1 to `Lifetime.Deposits`.
4. Publishes `HairDeposited(h, earned, balance)` and returns `DEPOSITED` with `h` and `earned`.

### 3.3 Developer Entry Points

1. `DevAddCoins(amount)` adds a non-negative amount rounded down to 0.01 and publishes `BalanceChanged`.
2. `DevSetCoins(amount)` sets the balance to a non-negative amount rounded down to 0.01 and publishes `BalanceChanged`.
3. Deposits and purchases also publish `BalanceChanged` after their own event, so the HUD follows one event.

### 3.4 Garbage Bin

1. `GarbageBinStation` implements `IInteractable`. `Prompt` is `GameText.DepositPrompt(contents)`, which returns `Deposit hair (<contents rounded down>)`. `CanInteract` is false with the reason `GameText.ContainerEmpty`, `Container is empty`, while the container holds no hair.
2. `Interact()` calls `session.Economy.Deposit()`.
3. `GarbageBinFeedback` reacts to `HairDeposited`: the lid rotates open by 100 degrees around its back edge over 0.2 s and closes over 0.2 s; 30 golden particles fall from 1.3 m above the bin's base into it; a `TextMesh` (`LegacyRuntime.ttf`, character size 0.05, golden `#D9A441`) reading `+<CoinFormat.FormatAmount(earned)>` rises 0.5 m above the bin and fades over 1 s, always facing the camera.

## 4. Types

### 4.1 ECO-1, Golden.Core

```csharp
// Scripts/Core/Economy/EconomyDefinition.cs, namespace Golden.Core.Economy
public sealed record EconomyDefinition(double HairPerCoin, decimal StartingCoins, string CurrencyName);

// Scripts/Core/Economy/WalletState.cs
public sealed class WalletState
{
    public decimal BalanceCoins { get; internal set; }
    public double CarryHair { get; internal set; }
}

// Scripts/Core/Economy/DepositOutcome.cs, DepositResult.cs
public enum DepositOutcome { DEPOSITED, NOTHING_TO_DEPOSIT }
public readonly struct DepositResult   // constructor (outcome, hairDeposited, coinsEarned) and get-only properties
{ DepositOutcome Outcome; double HairDeposited; decimal CoinsEarned; }

// Scripts/Core/Economy/EconomySystem.cs
public sealed class EconomySystem
{
    public EconomySystem(GameDefinition definition, GameState state, ContainerSystem container, IGameEvents events);
    public decimal BalanceCoins { get; }
    public DepositResult Deposit();
    public bool TrySpend(decimal costCoins);
    public void DevAddCoins(decimal amount);
    public void DevSetCoins(decimal amount);
}

// Scripts/Core/Economy/CoinFormat.cs
public static class CoinFormat
{
    public static string Format(decimal coins, string currencyName);
    public static string FormatAmount(decimal coins);
}

// Scripts/Core/Economy/HairDeposited.cs, DepositRejected.cs, BalanceChanged.cs
public sealed record HairDeposited(double AmountHair, decimal CoinsEarned, decimal BalanceCoins);
public sealed record DepositRejected(DepositOutcome Reason);
public sealed record BalanceChanged(decimal BalanceCoins);
```

| Type | Change |
|---|---|
| `GameDefinition` | Appends `EconomyDefinition Economy` |
| `GameState` | Adds `public WalletState Wallet`; `CreateNew` sets the balance to `StartingCoins` and the carry to 0 |
| `GameSession` | Adds `public EconomySystem Economy`, constructed after `Container` |
| `TestDefinitions` | `Economy()` is `(10, 0m, "coins")`; `Game()` holds it |
| `ConfigValidator` | `HairPerCoin` finite and above 0; `StartingCoins` at least 0 and a multiple of 0.01; currency name not empty |

### 4.2 ECO-1, Golden.Config

```csharp
// Scripts/Config/EconomyConfig.cs
[CreateAssetMenu(menuName = "Golden/Economy Config")]
public sealed class EconomyConfig : ScriptableObject
{
    [SerializeField] private float hairPerCoin;
    [SerializeField] private string currencyName = "";
}
```

`BalanceProfile` adds `[SerializeField] private EconomyConfig? economy`. `LevelConfig` adds `[SerializeField] private float startingCoins`. `DefinitionBuilder` builds `EconomyDefinition(hairPerCoin, (decimal)startingCoins rounded down to 0.01, currencyName)`.

### 4.3 ECO-2, Golden.Runtime and Golden.Presentation

```csharp
// Scripts/Runtime/Stations/GarbageBinStation.cs, namespace Golden.Runtime.Stations
public sealed class GarbageBinStation : MonoBehaviour, IInteractable, IGameRootConsumer { }

// Scripts/Presentation/Stations/GarbageBinFeedback.cs, namespace Golden.Presentation.Stations
public sealed class GarbageBinFeedback : MonoBehaviour, IGameRootConsumer
{
    [SerializeField] private Transform? lidHinge;
    [SerializeField] private Material? hairMaterial;
    public bool IsAnimating { get; }
}
```

`GameText` adds `public static string DepositPrompt(double contentsHair)` and `public const string ContainerEmpty = "Container is empty";`.

## 5. Configuration

| Asset | Path | Field | Playground value |
|---|---|---|---|
| `PlaygroundEconomy` | `Assets/Config/Playground/PlaygroundEconomy.asset` | `hairPerCoin` | 10 |
| | | `currencyName` | `coins` |
| `PlaygroundBalance` | | `economy` | `PlaygroundEconomy` |
| `PlaygroundLevel` | | `startingCoins` | 0 |

## 6. Unity Components

| Component | Assembly | File | Does |
|---|---|---|---|
| `GarbageBinStation` | `Golden.Runtime` | `Scripts/Runtime/Stations/GarbageBinStation.cs` | Rules 3.4.1, 3.4.2 |
| `GarbageBinFeedback` | `Golden.Presentation` | `Scripts/Presentation/Stations/GarbageBinFeedback.cs` | Rule 3.4.3 |

`Assets/Prefabs/Stations/GarbageBin.prefab`: root `GarbageBin` on layer `Station` with `BoxCollider` center (0, 0.5, 0) size (0.6, 1.0, 0.6), `GarbageBinStation`, `GarbageBinFeedback` and `InteractableHighlight`; children `Body` and `Liner` at (0, 0, 0), drawing the `Body` and `Liner` meshes and materials of the `GarbageBin` model (`docs/specs/22-art-pipeline.md` section 4.3); child `LidHinge` at (0, 1.0, -0.3) holding `Lid` at local (0, 0.025, 0.3), drawing the model's `Lid`. None has a collider. `InteractableHighlight.renderers` lists `Body`, `Lid` and `Liner`.

## 7. Playground

`ECO-2` extends `PlaygroundBuilder.Rebuild()` to delete and recreate a root `Stations` object and place a `GarbageBin.prefab` instance in it at (-1.5, 0, -9.3) facing +z, then append its `GarbageBinStation` and `GarbageBinFeedback` to `consumers`. The bin stands inside the starting clearing, against the south wall.

## 8. Tests

| Tier | Class | Cases |
|---|---|---|
| Unit (EditMode) | `DepositTests` | 100 hair pays 10.00 and empties the container; 95 pays 9.50; 0.04 carry plus 99.99 pays 10.00 with 0.03 carry; 3 deposits of 0.05 hair pay 0.00, 0.01 and 0.00 cumulatively, keeping every hair; an empty container returns `NOTHING_TO_DEPOSIT` and publishes `DepositRejected`; lifetime totals update; `HairDeposited` then `BalanceChanged` |
| Unit (EditMode) | `DepositInvariantTests` | Over 1,000 deposits of amounts from `SeededRandom(11)`: balance x rate plus carry equals total hair deposited within 1e-6, carry stays below 0.01 x rate, balance is always a multiple of 0.01 |
| Unit (EditMode) | `WalletTests` | `TrySpend` exact balance succeeds to 0; above balance fails and changes nothing; negative throws; `DevAddCoins` and `DevSetCoins` round down and publish `BalanceChanged` |
| Unit (EditMode) | `CoinFormatTests` | 0 gives `0.0 coins`; 9.57 gives `9.5 coins`; 9.99 gives `9.9 coins`; 1204 gives `1,204.0 coins`; `FormatAmount(42.35)` gives `42.3` |
| Unit (EditMode) | `EconomyValidatorTests` and `EconomyConfigTests` (Config) | Each `ConfigValidator` rule of section 4.1; conversion; starting coins rounding |
| Functional (PlayMode) | `GarbageBinTests` | From spawn, after `DevFill`, looking at the bin shows `E  Deposit hair (100)`; E pays 10 coins and empties the bag; with an empty bag the prompt shows `Container is empty` and E pays nothing; the lid animation runs after a deposit |

## 9. Legs

### ECO-1: Wallet and deposit

1. Requires: COL-2.
2. Build: sections 4.1 and 4.2; `PlaygroundEconomy`; the `PlaygroundBalance` and `PlaygroundLevel` fields.
3. Tests: `DepositTests`, `DepositInvariantTests`, `WalletTests`, `CoinFormatTests`, `EconomyValidatorTests`, `EconomyConfigTests`.
4. Done when: `node scripts/unity.mjs verify` passes.
5. Playground check: None.

### ECO-2: Garbage bin

1. Requires: INT-1, CTR-2.
2. Build: section 4.3 following rule 3.4; `Bin.mat`; `GarbageBin.prefab`; the builder change of section 7; rebuild and commit the scene.
3. Tests: `GarbageBinTests`.
4. Done when: `node scripts/unity.mjs verify` passes.
5. Playground check: Fill the bag with tweezers, turn to the green bin, press E, and watch the lid flip, `+10.0` rise, and the HUD balance read `10.0 coins`.

## Appendix: Implementation Progress

1. 2026-12-30, ECO-1: Sections 4.1 and 4.2, `PlaygroundEconomy`, `PlaygroundBalance.economy` and `PlaygroundLevel.startingCoins`. `HairDeposited` names its hair member `AmountHair`, because a record member cannot share its type name. `DepositResult` is a `readonly struct`. `TrySpend` publishes `BalanceChanged` on success. `DevAddCoins` and `DevSetCoins` throw `ArgumentOutOfRangeException` for a negative amount. Validator paths: `Economy.HairPerCoin` `must be finite and above 0`, `Economy.StartingCoins` `must be at least 0 and a multiple of 0.01`, `Economy.CurrencyName` `is empty`. 266 EditMode tests pass in the Editor.
2. 2026-12-30, ECO-2: Section 4.3 following rule 3.4. `PlaygroundBuilder.BuildStations` writes `Bin.mat` and `GarbageBin.prefab` per section 6, places it under the root `Stations` at (-1.5, 0, -9.3) facing +z, and binds `GarbageBinStation` and `GarbageBinFeedback` last in `consumers`. `HudTests.SetPromptAndSetCrosshairUpdateTheElements` turns off the player's `InteractionScanner` and `CollectionDriver`, because both now write the prompt and crosshair every frame. 282 EditMode tests and 79 PlayMode tests pass in the Editor.
