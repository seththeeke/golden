# Pantry and Upgrades

Status: Draft, 2026-12-30.

Builds spending: stat upgrades with levels, a catalog of tools, containers and upgrades with per-level costs and prerequisites, the purchase rule, and the pantry, a cabinet beside the bin that opens a purchase panel. The game keeps running while the panel is open. Purchases are permanent; nothing sells back.

## 1. Dependencies

| Leg | Provides | Used as |
|---|---|---|
| `ARC-1` | `UpgradeId`, `CatalogItemId`, `Catalog<TId, TItem>`, `GameDefinition`, `GameState`, `GameSession`, `IGameEvents`, `StatId`, `IStatModifierSource.Accumulate(StatId, ref double, ref double)`, `StatSheet.AddSource`, `ConfigValidator`, `IGameRootConsumer`, `TestDefinitions` | Extended per `docs/specs/01-architecture-and-data-model.md` section 3.8 |
| `ARC-2` | `BalanceProfile`, `DefinitionBuilder` | Upgrade and catalog assets |
| `COL-1` | `EquipmentId`, `EquipmentConfig`, `Loadout.Owns(EquipmentId)`, `Loadout.Grant(EquipmentId)`, `GameDefinition.Equipment` | Equipment items |
| `CTR-1` | `ContainerId`, `ContainerConfig`, `ContainerSystem.Current`, `ContainerSystem.Replace(ContainerId)`, `GameDefinition.Containers` | Container items |
| `ECO-1` | `EconomySystem.BalanceCoins`, `EconomySystem.TrySpend(decimal): bool`, `BalanceChanged`, `CoinFormat.Format(decimal, string)`, `EconomyDefinition.CurrencyName` | Paying and showing coins |
| `INT-1` | `IInteractable`, `InteractableHighlight` | The pantry station |
| `PLR-3` | `PlayerInputReader.OpenUi(object)`, `CloseUi(object)`, `Input.UI.Cancel`, `Input.UI.Interact`, `PauseController.IsPaused` | Panel input |
| `PLR-3` | `GameText` in `Golden.Runtime.Text` | Text |
| `HUD-1` | `Assets/UI/GoldenPanelSettings.asset` | UI Toolkit panel settings |
| `ECO-2` | Root `Stations` in `PlaygroundBuilder.Rebuild()` | Places the pantry |

## 2. Scope

1. `UPG-1`: upgrade definitions, levels in state, `UpgradeModifierSource`, `UpgradeConfig`.
2. `UPG-2`: catalog items, `PurchaseSystem`, `CatalogItemConfig`, the playground catalog.
3. `UPG-3`: `PantryStation`, `PantryPanel`, `Pantry.prefab`.
4. Out of scope: purchase sounds (`docs/specs/12-audio-feedback.md`).

## 3. Rules

### 3.1 Upgrades

1. An upgrade has a maximum level and one or more stat modifiers, each a stat, a kind (`PERCENT` or `FLAT`) and a value per level. A new game has every upgrade at level 0.
2. `UpgradeModifierSource.Accumulate(stat, ...)` adds `ValuePerLevel x level` of every modifier for that stat to `percentSum` (for `PERCENT`, as a fraction: 0.25 is 25%) or to `flatSum` (for `FLAT`).
3. The session registers one `UpgradeModifierSource` with `Stats` in its constructor.

### 3.2 Catalog

1. A catalog item has an id, a kind, a display order, a cost per level, prerequisites, and exactly one grant matching its kind:

   | Kind | Grant | Levels | Level of the item |
   |---|---|---|---|
   | `EQUIPMENT` | One tool, equipped at once | 1 | 1 when the tool is owned, otherwise 0 |
   | `CONTAINER` | Replaces the carried container, keeping contents | 1 | 1 when the carried container is the granted one, otherwise 0 |
   | `UPGRADE` | One level of an upgrade | the upgrade's `MaxLevel` | The upgrade's level |

2. Costs are whole coins, one entry per level. The next cost is the entry at the item's current level.
3. A prerequisite is another catalog item at a minimum level.

### 3.3 Purchase

`Purchase(id)` throws `KeyNotFoundException` for an unknown item. It checks in this order and returns the first failure, changing nothing and publishing `PurchaseRejected(id, outcome)`:

1. `ALREADY_OWNED`: an `EQUIPMENT` or `CONTAINER` item at level 1.
2. `MAX_LEVEL`: an `UPGRADE` item at its maximum level.
3. `NOT_AN_UPGRADE_FOR_CONTAINER`: a `CONTAINER` item whose capacity is not above the carried container's.
4. `PREREQUISITE_MISSING`: the first prerequisite, in list order, whose item is below its minimum level; the result names it.
5. `INSUFFICIENT_FUNDS`: `TrySpend(next cost)` returned false; the result carries the shortfall.

On success it has already spent the cost; it applies the grant (`Loadout.Grant`, `ContainerSystem.Replace`, or the upgrade level plus 1), publishes `ItemPurchased(id, new level, cost, balance)`, publishes `BalanceChanged(balance)`, and returns `PURCHASED`.

### 3.4 Describe

`Describe(id)` returns the item's display name and description (from its grant), kind, level, max level, next cost (null at max), status, the blocking prerequisite, and its effect:

1. Status, the first that applies: `OWNED` (`EQUIPMENT` or `CONTAINER` at level 1, or a `CONTAINER` that is not an upgrade), `MAXED`, `LOCKED` (a prerequisite missing), `TOO_EXPENSIVE` (balance below the next cost), `AVAILABLE`.
2. Effect: for `UPGRADE`, kind `STAT_PERCENT` with before `level x ValuePerLevel x 100` and after `(level + 1) x ValuePerLevel x 100` of its first modifier, and that modifier's stat; for `CONTAINER`, kind `CAPACITY` with the carried and the granted capacity; for `EQUIPMENT`, kind `NONE`.
3. `DescribeAll()` returns every item in ascending display order.

### 3.5 Pantry

1. `PantryStation` implements `IInteractable`: `Prompt` is `GameText.OpenPantry`, `Open pantry`; `CanInteract` is always true; `Interact()` calls `PantryPanel.Open()`.
2. `Open()` calls `OpenUi(panel)` and shows the panel. The session keeps running; shopping time counts as playtime.
3. The panel shows the balance at the top as `CoinFormat.Format(balance, currencyName)`, three tab buttons `Equipment`, `Containers` and `Upgrades` (Equipment selected on open), and one row per item of the selected kind from `DescribeAll()`.
4. A row shows the name; the description; for upgrades `Level <level>/<max>`; the effect line from `GameText.EffectLine`; the cost as `<cost> coins`, or `Owned`, or `Maxed`; for `LOCKED`, `Requires <prerequisite display name>`; and a `Buy` button enabled only for `AVAILABLE`.
5. `Buy` calls `Purchase`. Success refreshes every row and flashes the row background `#3A7D44` for 0.3 s. Failure shows `GameText.PurchaseFailure(result)` under the row until the next refresh.
6. `UI/Cancel` or `UI/Interact` closes the panel when the game is not paused: the panel hides and `CloseUi(panel)` is called.
7. `GameText.EffectLine` formats `STAT_PERCENT` as `<stat name> +<before>% to +<after>%` with stat names `Collection power` (`COLLECTION_RATE`), `Reach` (`COLLECTION_RANGE`), `Area` (`COLLECTION_RADIUS`) and `Move speed` (`MOVE_SPEED`); `CAPACITY` as `Capacity <before> to <after>`; `NONE` as an empty string.
8. `GameText.PurchaseFailure` gives: `ALREADY_OWNED` `Already owned.`; `MAX_LEVEL` `Already at max level.`; `NOT_AN_UPGRADE_FOR_CONTAINER` `Your container is already this big.`; `PREREQUISITE_MISSING` `Requires <name>.`; `INSUFFICIENT_FUNDS` `Need <shortfall with one decimal> more coins.`

## 4. Types

### 4.1 UPG-1, Golden.Core

```csharp
// Scripts/Core/Upgrades/ModifierKind.cs, namespace Golden.Core.Upgrades
public enum ModifierKind { PERCENT, FLAT }

// Scripts/Core/Upgrades/StatModifier.cs
public sealed record StatModifier(StatId Stat, ModifierKind Kind, double ValuePerLevel);

// Scripts/Core/Upgrades/UpgradeDefinition.cs
public sealed record UpgradeDefinition(UpgradeId Id, string DisplayName, string Description, int MaxLevel, IReadOnlyList<StatModifier> Modifiers);

// Scripts/Core/Upgrades/UpgradeModifierSource.cs
public sealed class UpgradeModifierSource : IStatModifierSource
{
    public UpgradeModifierSource(GameDefinition definition, GameState state);
}
```

| Type | Change |
|---|---|
| `GameDefinition` | Appends `Catalog<UpgradeId, UpgradeDefinition> Upgrades` |
| `GameState` | Adds `public IReadOnlyDictionary<UpgradeId, int> UpgradeLevels`; `CreateNew` sets every upgrade to 0 |
| `GameSession` | Registers `new UpgradeModifierSource(definition, state)` with `Stats` |
| `TestDefinitions` | `Upgrade(string id, StatId stat, double percentPerLevel, int maxLevel)`; `Game()` holds the four playground upgrades of section 5 |
| `ConfigValidator` | `MaxLevel` 1 or more; at least one modifier; values finite; display name not empty |

### 4.2 UPG-1, Golden.Config

```csharp
// Scripts/Config/StatModifierEntry.cs
[Serializable] public sealed class StatModifierEntry { public StatId stat; public ModifierKind kind; public float valuePerLevel; }

// Scripts/Config/UpgradeConfig.cs
[CreateAssetMenu(menuName = "Golden/Upgrade Config")]
public sealed class UpgradeConfig : ScriptableObject
{
    [SerializeField] private string upgradeId = "";
    [SerializeField] private string displayName = "";
    [SerializeField, TextArea] private string description = "";
    [SerializeField] private int maxLevel;
    [SerializeField] private StatModifierEntry[] modifiers = Array.Empty<StatModifierEntry>();
    public UpgradeDefinition ToDefinition();
}
```

`BalanceProfile` adds `[SerializeField] private UpgradeConfig[] upgrades`.

### 4.3 UPG-2, Golden.Core

```csharp
// Scripts/Core/Pantry/CatalogItemKind.cs, namespace Golden.Core.Pantry
public enum CatalogItemKind { EQUIPMENT, CONTAINER, UPGRADE }

// Scripts/Core/Pantry/Prerequisite.cs, CatalogItem.cs
public sealed record Prerequisite(CatalogItemId ItemId, int MinLevel);
public sealed record CatalogItem(
    CatalogItemId Id, CatalogItemKind Kind, int DisplayOrder,
    IReadOnlyList<decimal> CostsCoins, IReadOnlyList<Prerequisite> Prerequisites,
    EquipmentId? GrantsEquipmentId, ContainerId? GrantsContainerId, UpgradeId? GrantsUpgradeId);

// Scripts/Core/Pantry/PurchaseOutcome.cs, PurchaseResult.cs
public enum PurchaseOutcome { PURCHASED, ALREADY_OWNED, MAX_LEVEL, NOT_AN_UPGRADE_FOR_CONTAINER, PREREQUISITE_MISSING, INSUFFICIENT_FUNDS }
public readonly record struct PurchaseResult(PurchaseOutcome Outcome, decimal CostCoins, CatalogItemId? MissingPrerequisite, decimal ShortfallCoins);

// Scripts/Core/Pantry/ItemStatus.cs, EffectKind.cs, ItemEffect.cs, ItemDescription.cs
public enum ItemStatus { AVAILABLE, TOO_EXPENSIVE, LOCKED, OWNED, MAXED }
public enum EffectKind { NONE, STAT_PERCENT, CAPACITY }
public sealed record ItemEffect(EffectKind Kind, StatId? Stat, double Before, double After);
public sealed record ItemDescription(
    CatalogItemId Id, string DisplayName, string Description, CatalogItemKind Kind,
    int Level, int MaxLevel, decimal? NextCostCoins, ItemStatus Status,
    CatalogItemId? LockedBy, ItemEffect Effect);

// Scripts/Core/Pantry/PurchaseSystem.cs
public sealed class PurchaseSystem
{
    public PurchaseSystem(GameDefinition definition, GameState state, EconomySystem economy,
                          Loadout loadout, ContainerSystem container, IGameEvents events);
    public int Level(CatalogItemId id);
    public PurchaseResult Purchase(CatalogItemId id);
    public ItemDescription Describe(CatalogItemId id);
    public IReadOnlyList<ItemDescription> DescribeAll();
    public void DevGrantFree(CatalogItemId id);       // applies the grant without spending; publishes ItemPurchased with cost 0
    public void DevSetUpgradeLevel(UpgradeId id, int level);   // clamped to 0..MaxLevel
}

// Scripts/Core/Pantry/ItemPurchased.cs, PurchaseRejected.cs
public sealed record ItemPurchased(CatalogItemId ItemId, int NewLevel, decimal CostCoins, decimal BalanceCoins);
public sealed record PurchaseRejected(CatalogItemId ItemId, PurchaseOutcome Outcome);
```

| Type | Change |
|---|---|
| `GameDefinition` | Appends `Catalog<CatalogItemId, CatalogItem> Pantry` |
| `GameSession` | Adds `public PurchaseSystem Pantry`, constructed after `Economy` |
| `TestDefinitions` | `Pantry()` builds the eight items of section 5; `Game()` holds them |
| `ConfigValidator` | Costs not empty, each a whole number above 0; `EQUIPMENT` and `CONTAINER` have one cost; `UPGRADE` has `MaxLevel` costs; exactly one grant, matching the kind and present in its catalog; prerequisites name existing items with a minimum level from 1 to that item's level count; no prerequisite cycle |

### 4.4 UPG-2, Golden.Config

```csharp
// Scripts/Config/PrerequisiteEntry.cs
[Serializable] public sealed class PrerequisiteEntry { public CatalogItemConfig? item; public int minLevel = 1; }

// Scripts/Config/CatalogItemConfig.cs
[CreateAssetMenu(menuName = "Golden/Catalog Item Config")]
public sealed class CatalogItemConfig : ScriptableObject
{
    [SerializeField] private string itemId = "";
    [SerializeField] private CatalogItemKind kind;
    [SerializeField] private int displayOrder;
    [SerializeField] private int[] costs = Array.Empty<int>();
    [SerializeField] private PrerequisiteEntry[] prerequisites = Array.Empty<PrerequisiteEntry>();
    [SerializeField] private EquipmentConfig? equipment;
    [SerializeField] private ContainerConfig? container;
    [SerializeField] private UpgradeConfig? upgrade;
    public CatalogItem ToDefinition();
}
```

`BalanceProfile` adds `[SerializeField] private CatalogItemConfig[] pantry`.

### 4.5 UPG-3, Golden.Runtime

```csharp
// Scripts/Runtime/Stations/PantryStation.cs
public sealed class PantryStation : MonoBehaviour, IInteractable, IGameRootConsumer
{
    [SerializeField] private PantryPanel? panel;
}

// Scripts/Runtime/Pantry/PantryPanel.cs, namespace Golden.Runtime.Pantry
public sealed class PantryPanel : MonoBehaviour, IGameRootConsumer
{
    [SerializeField] private UIDocument? document;
    [SerializeField] private PlayerInputReader? input;
    [SerializeField] private PauseController? pause;
    public bool IsOpen { get; }
    public void Open();
    public void Close();
    public void SelectTab(CatalogItemKind kind);
    public void ClickBuy(CatalogItemId id);   // the Buy button's handler, public for tests
}
```

`Assets/UI/PantryPanel.uxml` and `PantryPanel.uss`: a centered panel 900 by 600 px, background `#202020` at 95% opacity, white system font 18 px; header row with the balance; tab row; a `ScrollView` of rows separated by 1 px `#444444` lines. `GameText` adds `OpenPantry`, `EffectLine(ItemEffect)`, `PurchaseFailure(PurchaseResult, string prerequisiteName)`.

## 5. Configuration

Upgrade assets in `Assets/Config/Catalog/Upgrades/`, all listed in `PlaygroundBalance.upgrades`:

| Asset | `upgradeId` | `displayName` | Description | Max level | Modifier |
|---|---|---|---|---|---|
| `SteadyHands` | `steady-hands` | `Steady Hands` | `Every tool collects more.` | 5 | `COLLECTION_RATE`, `PERCENT`, 0.25 |
| `LongReach` | `long-reach` | `Long Reach` | `Reach piles from farther away.` | 3 | `COLLECTION_RANGE`, `PERCENT`, 0.20 |
| `WideNozzle` | `wide-nozzle` | `Wide Nozzle` | `Area tools cover more ground.` | 3 | `COLLECTION_RADIUS`, `PERCENT`, 0.25 |
| `ComfySlippers` | `comfy-slippers` | `Comfy Slippers` | `Walk faster.` | 3 | `MOVE_SPEED`, `PERCENT`, 0.10 |

Catalog item assets in `Assets/Config/Catalog/Pantry/`, all listed in `PlaygroundBalance.pantry`:

| Asset | `itemId` | Kind | Order | Costs | Prerequisite | Grant |
|---|---|---|---|---|---|---|
| `BuyBroom` | `broom` | `EQUIPMENT` | 1 | 5 | none | `Broom` |
| `BuyHandheldVacuum` | `handheld-vacuum` | `EQUIPMENT` | 2 | 10 | none | `HandheldVacuum` |
| `BuyBackpackVacuum` | `backpack-vacuum` | `EQUIPMENT` | 3 | 80 | `handheld-vacuum` at 1 | `BackpackVacuum` |
| `BuyLaundrySack` | `laundry-sack` | `CONTAINER` | 4 | 25 | none | `LaundrySack` |
| `BuySteadyHands` | `steady-hands` | `UPGRADE` | 5 | 5, 10, 20, 40, 80 | none | `SteadyHands` |
| `BuyLongReach` | `long-reach` | `UPGRADE` | 6 | 10, 25, 50 | none | `LongReach` |
| `BuyWideNozzle` | `wide-nozzle` | `UPGRADE` | 7 | 30, 60, 120 | `backpack-vacuum` at 1 | `WideNozzle` |
| `BuyComfySlippers` | `comfy-slippers` | `UPGRADE` | 8 | 10, 20, 40 | none | `ComfySlippers` |

## 6. Unity Components

| Component | Assembly | File | Does |
|---|---|---|---|
| `PantryStation` | `Golden.Runtime` | `Scripts/Runtime/Stations/PantryStation.cs` | Rule 3.5.1 |
| `PantryPanel` | `Golden.Runtime` | `Scripts/Runtime/Pantry/PantryPanel.cs` | Rules 3.5.2 to 3.5.6 |

`Assets/Prefabs/Stations/Pantry.prefab`: root `Pantry` on layer `Station` with `BoxCollider` center (0, 1.0, 0) size (1.2, 2.0, 0.6), `PantryStation` and `InteractableHighlight`; child `Body`, a cube primitive without collider at (0, 1.0, 0), scale (1.2, 2.0, 0.6), material `Pantry.mat` (URP Lit, `#8B5A2B`); child `DoorLine`, a cube without collider at (0, 1.0, 0.305), scale (0.02, 1.9, 0.01), material `PantryTrim.mat` (URP Lit, `#3B2412`). The `PantryPanel` lives on a root `PantryPanel` object with a `UIDocument` using `GoldenPanelSettings` and `PantryPanel.uxml`, sort order 10.

## 7. Playground

`UPG-3` extends the builder's `Stations` step to place a `Pantry.prefab` instance at (1.5, 0, -9.3) facing +z, create the root `PantryPanel` object, wire `PantryStation.panel`, and append `PantryStation` and `PantryPanel` to `consumers`.

## 8. Tests

| Tier | Class | Cases |
|---|---|---|
| Unit (EditMode) | `UpgradeModifierTests` | Level 0 adds nothing; `steady-hands` at 2 makes tweezers 3 per pluck and the handheld vacuum 45 per second; `FLAT` adds to the flat sum; two upgrades on one stat add; `comfy-slippers` at 3 gives move speed 5.85 |
| Unit (EditMode) | `PurchaseTests` | Buying `handheld-vacuum` at 10 coins leaves 0, owns and equips it, publishes `ItemPurchased` then `BalanceChanged`; each failure outcome with its order (an owned, locked, unaffordable item reports `ALREADY_OWNED`); `PREREQUISITE_MISSING` names `handheld-vacuum`; `INSUFFICIENT_FUNDS` carries the shortfall; `laundry-sack` keeps 60 contents; upgrade levels climb to max then `MAX_LEVEL`; unknown id throws; failures change nothing and publish `PurchaseRejected` |
| Unit (EditMode) | `DescribeTests` | Status for each of the five cases; next cost per level and null at max; `STAT_PERCENT` before and after; `CAPACITY` 100 to 500; `DescribeAll` order; locked item names its prerequisite |
| Unit (EditMode) | `PantryValidatorTests` | Each `ConfigValidator` rule of sections 4.1 and 4.3, including a two-item prerequisite cycle |
| Unit (EditMode) | `PantryConfigTests` (Config) | `UpgradeConfig` and `CatalogItemConfig` conversion; a missing grant reference is reported |
| Unit (EditMode) | `DevPantryTests` | `DevGrantFree` grants without spending; `DevSetUpgradeLevel` clamps |
| Functional (PlayMode) | `PantryTests` | From spawn, looking at the pantry shows `E  Open pantry`; E opens the panel, frees the cursor and keeps playtime running; with 10 coins, `ClickBuy("handheld-vacuum")` equips it and its row reads `Owned`; `backpack-vacuum` shows `Requires Handheld Vacuum` before; Esc closes and restores movement; focus loss while open pauses, and Esc then resumes and closes |

## 9. Legs

### UPG-1: Stat upgrades

1. Requires: ECO-1.
2. Build: sections 4.1 and 4.2; the four upgrade assets; `PlaygroundBalance.upgrades`.
3. Tests: `UpgradeModifierTests`, the `UpgradeConfig` cases of `PantryConfigTests`, the upgrade cases of `PantryValidatorTests`.
4. Done when: `node scripts/unity.mjs verify` passes.
5. Playground check: None.

### UPG-2: Catalog and purchases

1. Requires: UPG-1.
2. Build: sections 4.3 and 4.4; the eight catalog assets; `PlaygroundBalance.pantry`.
3. Tests: `PurchaseTests`, `DescribeTests`, `DevPantryTests`, the remaining `PantryValidatorTests` and `PantryConfigTests`.
4. Done when: `node scripts/unity.mjs verify` passes.
5. Playground check: None.

### UPG-3: Pantry

1. Requires: ECO-2.
2. Build: section 4.5 following rule 3.5; `Pantry.mat`, `PantryTrim.mat`, `Pantry.prefab`, the panel documents; the builder change of section 7; rebuild and commit the scene.
3. Tests: `PantryTests`.
4. Done when: `node scripts/unity.mjs verify` passes.
5. Playground check: Earn 10 coins at the bin, press E at the brown cabinet, buy the Handheld Vacuum, close with Esc, and hold the mouse on `pg-ring-04` to open the ring.

## Appendix: Implementation Progress

None yet.
