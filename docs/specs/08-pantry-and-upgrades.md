# Pantry and Upgrades

Status: Approved, 2026-12-30.

Builds spending as a primitive. The market holds a list of offers and owns everything they share: levels, a price per level, prerequisites, the purchase rule, descriptions and events. An offer is a plug-in that supplies its outcome. Stat upgrades, tools and containers are the first three plug-ins; a new kind of offer is one new `IMarketOffer` class and one new `MarketOfferConfig` subclass, with no change to the market or the pantry panel. The pantry, a cabinet beside the bin, opens a panel that lists every offer. The game keeps running while the panel is open. Purchases are permanent; nothing sells back. A development market, on only in the Editor and development builds, lists the free Mjolnir and prices every other offer at 1 coin.

## 1. Dependencies

| Leg | Provides | Used as |
|---|---|---|
| `ARC-1` | `CatalogItemId`, `Catalog<TId, TItem>` (`Items`, `Count`, `TryGet`, indexer), `GameDefinition`, `GameState`, `GameSession`, `IGameEvents.Publish<T>`, `StatId`, `IStatModifierSource.Accumulate(StatId stat, ref double percentSum, ref double flatSum)`, `StatSheet.AddSource(IStatModifierSource)`, `StatSheet.Effective(StatId, double baseValue)` (base x (1 + percent) + flat), `ConfigValidator`, `ConfigProblem(string Path, string Message)`, `IGameRootConsumer`, `TestDefinitions` | Extended per `docs/specs/01-architecture-and-data-model.md` section 3.8 |
| `ARC-2` | `BalanceProfile`, `DefinitionBuilder`, `Exact.Of(float)` | Offer assets |
| `COL-1` | `EquipmentId`, `EquipmentConfig`, `Loadout.Owns(EquipmentId)`, `Loadout.Grant(EquipmentId)` (owns and equips), `Loadout.Equipped`, `GameDefinition.Equipment` | Tool offers and tool-scoped upgrades |
| `COL-6` | `LintRoller` equipment asset | The playground tool offer |
| `CTR-1` | `ContainerId`, `ContainerConfig`, `ContainerSystem.Current`, `ContainerSystem.Replace(ContainerId)`, `GameDefinition.Containers` | Container offers |
| `CTR-3` | `LaundrySack` container asset | The playground container offer |
| `ECO-1` | `EconomySystem.BalanceCoins`, `EconomySystem.TrySpend(decimal): bool` (publishes `BalanceChanged`), `CoinFormat.Format(decimal, string)`, `EconomyDefinition.CurrencyName` | Paying and showing coins |
| `INT-1` | `IInteractable` (`Prompt`, `CanInteract(out string)`, `Interact()`), `InteractableHighlight` | The pantry station |
| `PLR-1` | `PlayerInputReader.OpenUi(object)`, `CloseUi(object)`, `Input.UI.Cancel`, `Input.UI.Interact` | Panel input |
| `HUD-1` | `GameText` in `Golden.Runtime.Text`, `Assets/UI/GoldenPanelSettings.asset` | Text and panel settings |
| `ECO-2` | Root `Stations` in `PlaygroundBuilder.Rebuild()` | Places the pantry |
| `COL-7` | `Mjolnir` equipment asset, `TestDefinitions.Mjolnir()`, `TestDefinitions.DevGame()` | The dev-only offer |

## 2. Scope

1. `UPG-1`: the market: `IMarketOffer`, `MarketContext`, `MarketSystem`, offer levels in state, `MarketOfferConfig`.
2. `UPG-2`: the three plug-ins (`StatUpgradeOffer`, `EquipmentOffer`, `ContainerOffer`), their configs, and the five playground offers.
3. `UPG-3`: `PantryStation`, `PantryPanel`, `Pantry.prefab`.
4. `UPG-4`: the development market: dev-only offers, the development price, `DevMarket`, `Golden/Dev Market`, and the `BuyMjolnir` offer.
5. Out of scope: pausing while the panel is open (`PLR-3` adds it); purchase sounds (`docs/specs/12-audio-feedback.md`); house prices (the production house spec). Playground prices are 1 coin per level.

## 3. Rules

### 3.1 Market

1. An offer has an id, a display name, a description, a category, a display order, one cost per level (so its maximum level is the number of costs), and prerequisites. A prerequisite is another offer at a minimum level.
2. The market keeps each offer's level in `GameState.OfferLevels`. A new game has every offer at level 0; level `n` means `n` purchases.
3. `Purchase(id)` throws `KeyNotFoundException` for an unknown offer. It checks in this order and returns the first failure, changing nothing and publishing `PurchaseRejected(id, outcome)`:
   1. `MAX_LEVEL`: the level equals the maximum level.
   2. `NOT_APPLICABLE`: the offer's `CanApply` returns a refusal other than `NONE`; the result carries it.
   3. `PREREQUISITE_MISSING`: the first prerequisite, in list order, whose offer is below its minimum level; the result names it.
   4. `INSUFFICIENT_FUNDS`: `TrySpend(next cost)` returned false; the result carries the shortfall.
4. On success the cost is spent, the level rises by 1, the offer's `Apply(context, newLevel)` runs, and the market publishes `ItemPurchased(id, newLevel, cost, balance)` and returns `PURCHASED`. The next cost is the cost entry at the current level.
5. `Describe(id)` returns the display name, description, category, level, maximum level, next cost (null at maximum), status, the blocking prerequisite, the refusal, and the offer's effect. Status is the first that applies: `MAXED`, `UNAVAILABLE` (a refusal), `LOCKED` (a prerequisite missing), `TOO_EXPENSIVE` (balance below the next cost), `AVAILABLE`.
6. `DescribeAll()` returns every offer in ascending display order, then by id. `Categories()` returns each distinct category once, in the order its first offer appears in `DescribeAll()`.
7. The session calls every offer's `Attach(context)` once, in display order, after the market is built. An offer that changes stats registers its `IStatModifierSource` there.
8. The market never names an offer type. It reads offers only through `IMarketOffer`.

### 3.2 Plug-ins

1. `StatUpgradeOffer`: modifiers, each a stat, a kind (`PERCENT` or `FLAT`) and a value per level, and an optional tool scope. Its source adds `ValuePerLevel x level` of each modifier for the asked stat to `percentSum` (`PERCENT`, a fraction: 0.25 is 25%) or `flatSum` (`FLAT`), only when it has no scope or the equipped tool is its scope. `CanApply` never refuses. `Apply` does nothing, because the source reads the level live. Its effect is its first modifier with its label: `PERCENT` before `level x value x 100`, after `(level + 1) x value x 100`; `FLAT` before `level x value`, after `(level + 1) x value`.
2. `EquipmentOffer`: one tool, one level. `CanApply` refuses with `ALREADY_OWNED` when the loadout owns the tool. `Apply` calls `Loadout.Grant`, which owns and equips it. Its effect is `NONE`.
3. `ContainerOffer`: one container, one level. `CanApply` refuses with `ALREADY_OWNED` when the carried container is the granted one, and `NOT_AN_UPGRADE` when the granted capacity is not above the carried capacity. `Apply` calls `ContainerSystem.Replace`, which keeps contents. Its effect is `COUNT` labeled `Capacity` from the carried to the granted capacity.
4. A tool-scoped upgrade is a `StatUpgradeOffer` with a scope: `Bigger Tweezers`, a `FLAT` 2 on `COLLECTION_RATE` scoped to `tweezers`, makes a pinch take 4 hair while tweezers are equipped and leaves every other tool unchanged.

### 3.3 Pantry

`docs/specs/28-pantry-menu.md` replaces the panel's tabs, rows and flash of rules 2 to 5 with an upgrade grid and a detail panel; rules 1 and 6 to 8 stand.

1. `PantryStation` implements `IInteractable`: `Prompt` is `GameText.OpenPantry`, `Open pantry`; `CanInteract` is always true; `Interact()` calls `PantryPanel.Open()`.
2. `Open()` calls `OpenUi(panel)` and shows the panel on its first category tab. The session keeps running; shopping time counts as playtime.
3. The panel shows the balance at the top as `CoinFormat.Format(balance, currencyName)`, one tab button per entry of `Categories()`, and one row per offer of the selected category from `DescribeAll()`.
4. A row shows the name; the description; `Level <level>/<max>` when the maximum is above 1; the effect line from `GameText.EffectLine`; the price as `Free` for 0, `<cost> coin` for 1 and `<cost> coins` otherwise, or `Owned` for a one-level offer at its maximum, or `Maxed`; for `LOCKED`, `Requires <prerequisite display name>`; for `UNAVAILABLE`, `GameText.Refusal(refusal)`; and a `Buy` button enabled only for `AVAILABLE`.
5. `Buy` calls `Purchase`. Success refreshes every row and the balance, and flashes the row background `#3A7D44` for 0.3 s. Failure shows `GameText.PurchaseFailure(result, prerequisiteName)` under the row until the next refresh.
6. `UI/Cancel` (Esc) or `UI/Interact` (E) closes the panel from the frame after it opened: the panel hides and `CloseUi(panel)` is called.
7. `GameText.EffectLine` formats `PERCENT` as `<label> +<before>% to +<after>%`, `FLAT` as `<label> +<before> to +<after>`, `COUNT` as `<label> <before> to <after>`, each number with up to one decimal, and `NONE` as an empty string.
8. `GameText.Refusal` gives `ALREADY_OWNED` `Already owned.` and `NOT_AN_UPGRADE` `Your bag is already this big.`. `GameText.PurchaseFailure` gives `MAX_LEVEL` `Already at max level.`, `NOT_APPLICABLE` the refusal text, `PREREQUISITE_MISSING` `Requires <name>.`, and `INSUFFICIENT_FUNDS` `Need <shortfall with one decimal> more coins.`

### 3.4 Development Market

1. `DevMarket.Enabled` in `Golden.Runtime.Pantry` turns the development market on or off for a session, on the pattern of the hair switch (`docs/specs/04-hair-world.md` rule 3.9). It is off unless something turns it on. In a development build, the command-line argument `-dev-market` turns it on. In the Editor, the menu item `Golden/Dev Market` is a checked toggle, stored in `EditorPrefs` under `Golden.DevMarket` (default off), and its value is copied into `DevMarket.Enabled` on every entry to Play Mode except one the Test Runner starts (its scene name starts with `InitTestScene`), which sets it off; PlayMode tests set it themselves and turn it off in `TearDown`. A release player ignores it: `Enabled` is true only while `Debug.isDebugBuild` is, which holds in the Editor and in development builds.
2. `GameRoot` reads the flag once in `Awake`, after building the session and before binding consumers, and sets `MarketSystem.DevMarketEnabled`. `Golden.Core` never reads the flag; the market starts with it off.
3. Off: an offer marked `DevOnly` is absent. `DescribeAll()` and `Categories()` skip it, and `Level`, `Purchase`, `Describe` and `DevGrantFree` throw `KeyNotFoundException` for it as for an unknown id. Every other offer keeps its configured costs.
4. On: dev-only offers are listed at their own configured costs, and every level of every other offer costs `GameDefinition.DevMarketPriceCoins` (1 coin in both balance profiles) in `Describe` and `Purchase`. Levels, prerequisites, refusals and the check order of rule 3.1.3 are unchanged. Turning it off again keeps every level and every owned tool.
5. The validator lets a dev-only offer's costs be whole numbers of 0 or more (`cost <i> must be a whole number of 0 or more`); every other offer keeps rule 4.1's whole numbers above 0. `Market.DevMarketPriceCoins` must be a whole number of 0 or more. An offer that is not dev-only may not require a dev-only one (`prerequisite <i> names dev-only offer <id>`).
6. The one dev-only offer is `BuyMjolnir`: `mjolnir`, `Mjolnir`, `Utensils`, order 0, one level at 0 coins, granting `Mjolnir` (`docs/specs/05-collection-and-equipment.md` rule 3.7). With the development market on, the pantry's `Utensils` tab lists it first as `Free`, and buying it with 0 coins owns and equips it.
7. The flag changes no scene, prefab or asset; toggling it never needs a rebuild.

## 4. Types

### 4.1 UPG-1, Golden.Core

```csharp
// Scripts/Core/Market/Prerequisite.cs, namespace Golden.Core.Market
public sealed record Prerequisite(CatalogItemId OfferId, int MinLevel);

// Scripts/Core/Market/OfferRefusal.cs
public enum OfferRefusal { NONE, ALREADY_OWNED, NOT_AN_UPGRADE }

// Scripts/Core/Market/EffectUnit.cs, OfferEffect.cs
public enum EffectUnit { NONE, PERCENT, FLAT, COUNT }
public sealed record OfferEffect(EffectUnit Unit, string Label, double Before, double After)
{
    public static OfferEffect None { get; }    // (NONE, "", 0, 0)
}

// Scripts/Core/Market/OfferCommon.cs
public sealed record OfferCommon(CatalogItemId Id, string DisplayName, string Description, string Category,
                                 int DisplayOrder, IReadOnlyList<decimal> CostsCoins, IReadOnlyList<Prerequisite> Prerequisites);

// Scripts/Core/Market/MarketContext.cs
public sealed class MarketContext
{
    public GameDefinition Definition { get; }
    public Loadout Loadout { get; }
    public ContainerSystem Container { get; }
    public StatSheet Stats { get; }
    public int LevelOf(CatalogItemId id);
}

// Scripts/Core/Market/IMarketOffer.cs
public interface IMarketOffer
{
    OfferCommon Common { get; }                      // MaxLevel = Common.CostsCoins.Count
    void Validate(GameDefinition definition, string path, List<ConfigProblem> problems);
    void Attach(MarketContext context);
    OfferRefusal CanApply(MarketContext context);
    void Apply(MarketContext context, int newLevel);
    OfferEffect Describe(MarketContext context);
}

// Scripts/Core/Market/PurchaseOutcome.cs, PurchaseResult.cs
public enum PurchaseOutcome { PURCHASED, MAX_LEVEL, NOT_APPLICABLE, PREREQUISITE_MISSING, INSUFFICIENT_FUNDS }
public readonly struct PurchaseResult   // constructor (outcome, costCoins, refusal, missingPrerequisite, shortfallCoins), get-only properties
{ PurchaseOutcome Outcome; decimal CostCoins; OfferRefusal Refusal; CatalogItemId? MissingPrerequisite; decimal ShortfallCoins; }

// Scripts/Core/Market/OfferStatus.cs, OfferDescription.cs
public enum OfferStatus { AVAILABLE, TOO_EXPENSIVE, LOCKED, UNAVAILABLE, MAXED }
public sealed record OfferDescription(
    CatalogItemId Id, string DisplayName, string Description, string Category,
    int Level, int MaxLevel, decimal? NextCostCoins, OfferStatus Status,
    CatalogItemId? LockedBy, OfferRefusal Refusal, OfferEffect Effect);

// Scripts/Core/Market/ItemPurchased.cs, PurchaseRejected.cs
public sealed record ItemPurchased(CatalogItemId OfferId, int NewLevel, decimal CostCoins, decimal BalanceCoins);
public sealed record PurchaseRejected(CatalogItemId OfferId, PurchaseOutcome Outcome);

// Scripts/Core/Market/MarketSystem.cs
public sealed class MarketSystem
{
    public MarketSystem(GameDefinition definition, GameState state, EconomySystem economy,
                        Loadout loadout, ContainerSystem container, StatSheet stats, IGameEvents events);
    public MarketContext Context { get; }
    public int Level(CatalogItemId id);
    public PurchaseResult Purchase(CatalogItemId id);
    public OfferDescription Describe(CatalogItemId id);
    public IReadOnlyList<OfferDescription> DescribeAll();
    public IReadOnlyList<string> Categories();
    public void DevGrantFree(CatalogItemId id);          // rule 3.1.4 without spending, when not at max; publishes ItemPurchased with cost 0
}
```

| Type | Change |
|---|---|
| `GameDefinition` | Appends `Catalog<CatalogItemId, IMarketOffer> Market` |
| `GameState` | Adds `public IReadOnlyDictionary<CatalogItemId, int> OfferLevels`; `CreateNew` sets every offer to 0 |
| `GameSession` | Adds `public MarketSystem Market`, constructed after `Economy` and `Collection`; its constructor attaches every offer |
| `TestDefinitions` | `Market(params IMarketOffer[])`; `Game()` holds the five playground offers of section 5 |
| `ConfigValidator` | Path `Market[<id>]`: display name and category not empty; at least one cost, each a whole number above 0; prerequisites name other existing offers with a minimum level from 1 to that offer's maximum; no prerequisite cycle (`Market: prerequisite cycle through <id>`); then each offer's own `Validate` |

### 4.2 UPG-1, Golden.Config

```csharp
// Scripts/Config/Market/PrerequisiteEntry.cs
[Serializable] public sealed class PrerequisiteEntry   // private serialized fields with getters
{ MarketOfferConfig? offer; int minLevel = 1; }

// Scripts/Config/Market/MarketOfferConfig.cs
public abstract class MarketOfferConfig : ScriptableObject
{
    [SerializeField] private string offerId = "";
    [SerializeField] private string displayName = "";
    [SerializeField, TextArea] private string description = "";
    [SerializeField] private string category = "";
    [SerializeField] private int displayOrder;
    [SerializeField] private int[] costs = Array.Empty<int>();
    [SerializeField] private PrerequisiteEntry[] prerequisites = Array.Empty<PrerequisiteEntry>();
    public IMarketOffer? ToOffer(string path, List<ConfigProblem> problems);      // builds OfferCommon, then calls Create
    protected abstract IMarketOffer? Create(OfferCommon common, string path, List<ConfigProblem> problems);
}
```

`BalanceProfile` adds `[SerializeField] private MarketOfferConfig[] market`. A missing entry, a missing prerequisite offer or a missing referenced asset is reported at `<balance>.market[<index>]`.

### 4.3 UPG-2, Golden.Core

```csharp
// Scripts/Core/Market/Offers/ModifierKind.cs, StatModifier.cs, namespace Golden.Core.Market.Offers
public enum ModifierKind { PERCENT, FLAT }
public sealed record StatModifier(StatId Stat, ModifierKind Kind, double ValuePerLevel);

// Scripts/Core/Market/Offers/StatUpgradeOffer.cs
public sealed class StatUpgradeOffer : IMarketOffer
{
    public StatUpgradeOffer(OfferCommon common, string effectLabel, IReadOnlyList<StatModifier> modifiers, EquipmentId? scope);
    public EquipmentId? Scope { get; }
}

// Scripts/Core/Market/Offers/EquipmentOffer.cs, ContainerOffer.cs
public sealed class EquipmentOffer : IMarketOffer { public EquipmentOffer(OfferCommon common, EquipmentId equipment); }
public sealed class ContainerOffer : IMarketOffer { public ContainerOffer(OfferCommon common, ContainerId container); }
```

Each plug-in's `Validate`: `StatUpgradeOffer` needs at least one modifier, finite values, a label, and a scope present in `Equipment`; `EquipmentOffer` and `ContainerOffer` need exactly one cost and a grant present in their catalog.

`TestDefinitions` adds `ComfySlippers()`, `LongReach()`, `WideSweep()`, `BuyLintRoller()`, `BuyLaundrySack()` (section 5) and `BiggerTweezers()` (`bigger-tweezers`, `Bigger Tweezers`, `Upgrades`, order 6, cost 1, label `Hair per pinch`, `COLLECTION_RATE` `FLAT` 2 scoped to `tweezers`), which is not in the playground.

### 4.4 UPG-2, Golden.Config

```csharp
// Scripts/Config/Market/StatModifierEntry.cs
[Serializable] public sealed class StatModifierEntry   // private serialized fields with getters
{ StatId stat; ModifierKind kind; float valuePerLevel; }

// Scripts/Config/Market/StatUpgradeOfferConfig.cs, EquipmentOfferConfig.cs, ContainerOfferConfig.cs
[CreateAssetMenu(menuName = "Golden/Market/Stat Upgrade")]
public sealed class StatUpgradeOfferConfig : MarketOfferConfig
{
    [SerializeField] private string effectLabel = "";
    [SerializeField] private StatModifierEntry[] modifiers = Array.Empty<StatModifierEntry>();
    [SerializeField] private EquipmentConfig? scope;
}
[CreateAssetMenu(menuName = "Golden/Market/Equipment")]
public sealed class EquipmentOfferConfig : MarketOfferConfig { [SerializeField] private EquipmentConfig? equipment; }
[CreateAssetMenu(menuName = "Golden/Market/Container")]
public sealed class ContainerOfferConfig : MarketOfferConfig { [SerializeField] private ContainerConfig? container; }
```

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
    public bool IsOpen { get; }
    public string SelectedCategory { get; }
    public void Open();
    public void Close();
    public void SelectCategory(string category);
    public void ClickBuy(CatalogItemId id);      // the Buy button's handler, public for tests
    public string RowText(CatalogItemId id);     // every visible label of the row joined by " | ", for tests
}
```

`Assets/UI/PantryPanel.uxml` and `PantryPanel.uss`: a centered panel 760 by 520 px, background `#202020` at 95% opacity, 4 px corners, white 20 px bold text; a header row with `Pantry` and the balance; a tab row; a `ScrollView` of rows separated by 1 px `#444444` lines; a footer `Esc or E to close` at 16 px, `#9E9E9E`. `GameText` adds `OpenPantry`, `PantryClose`, `EffectLine(OfferEffect)`, `Refusal(OfferRefusal)`, `Price(decimal)`, `PurchaseFailure(PurchaseResult, string prerequisiteName)`.

### 4.6 UPG-4, development market

```csharp
// Golden.Core
public sealed record OfferCommon(..., IReadOnlyList<Prerequisite> Prerequisites, bool DevOnly = false);
public sealed record GameDefinition(..., Catalog<CatalogItemId, IMarketOffer> Market, decimal DevMarketPriceCoins);
public sealed class MarketSystem { public bool DevMarketEnabled { get; set; } }   // rules 3.4.3 and 3.4.4

// Golden.Config
public abstract class MarketOfferConfig { [SerializeField] private bool devOnly; public bool DevOnly { get; } internal void ConfigureDevOnly(bool value); }
public sealed class BalanceProfile { [SerializeField] private int devMarketPriceCoins = 1; public int DevMarketPriceCoins { get; } internal void ConfigureDevMarketPrice(int coins); }

// Scripts/Runtime/Pantry/DevMarket.cs, namespace Golden.Runtime.Pantry
[Unity.Scripting.LifecycleManagement.NoAutoStaticsCleanup]
public static class DevMarket
{
    public const string DevMarketArgument = "-dev-market";
    public static bool Allowed { get; }               // Debug.isDebugBuild
    public static bool Enabled { get; set; }          // requested and Allowed
    public static void ApplyArguments(string[] arguments);
}

// Scripts/Editor/DevMarketMenu.cs, Scripts/Editor/MjolnirAssets.cs, namespace Golden.Editor
public static class DevMarketMenu { public const string MenuPath = "Golden/Dev Market"; public const string PrefKey = "Golden.DevMarket"; }
public static class MjolnirAssets { [MenuItem("Golden/Build Mjolnir Assets")] public static void Build(); }
```

`DefinitionBuilder` passes `BalanceProfile.DevMarketPriceCoins` and each offer's `devOnly`. `TestDefinitions.Game()` sets `DevMarketPriceCoins` to 1; `TestDefinitions.BuyMjolnir()` holds the offer of rule 3.4.6 and `TestDefinitions.DevGame()` adds it to the market. `GameText` adds `Free`.

## 5. Configuration

Offer assets in `Assets/Config/Catalog/Market/`, all listed in `PlaygroundBalance.market`. Every playground cost is 1 coin.

| Asset | Type | `offerId` | Name | Description | Category | Order | Costs | Outcome |
|---|---|---|---|---|---|---|---|---|
| `BuyLintRoller` | `EquipmentOfferConfig` | `lint-roller` | `Lint Roller` | `Rolls up hair from every pile under it.` | `Utensils` | 1 | 1 | `LintRoller` |
| `BuyLaundrySack` | `ContainerOfferConfig` | `laundry-sack` | `Laundry Sack` | `A bigger bag: holds 500 hair.` | `Bags` | 2 | 1 | `LaundrySack` |
| `ComfySlippers` | `StatUpgradeOfferConfig` | `comfy-slippers` | `Comfy Slippers` | `Walk faster.` | `Upgrades` | 3 | 1, 1, 1 | `Move speed`: `MOVE_SPEED`, `PERCENT`, 0.10 |
| `LongReach` | `StatUpgradeOfferConfig` | `long-reach` | `Long Reach` | `Collect from farther away.` | `Upgrades` | 4 | 1, 1, 1 | `Reach`: `COLLECTION_RANGE`, `PERCENT`, 0.20 |
| `WideSweep` | `StatUpgradeOfferConfig` | `wide-sweep` | `Wide Sweep` | `Area tools such as the lint roller cover more ground.` | `Upgrades` | 5 | 1, 1, 1 | `Area`: `COLLECTION_RADIUS`, `PERCENT`, 0.25 |

None of the five has a prerequisite or a scope.

`UPG-4` adds `BuyMjolnir` (`EquipmentOfferConfig`, `mjolnir`, `Mjolnir`, `Dev only. One strike clears a whole pile.`, `Utensils`, order 0, costs 0, `devOnly` on, granting `Mjolnir`) to the end of `PlaygroundBalance.market`, and `PlaygroundBalance.devMarketPriceCoins` is 1. `HouseBalance` is a copy of `PlaygroundBalance` and holds the same. Menu `Golden/Build Mjolnir Assets` writes `Mjolnir.asset`, `BuyMjolnir.asset` and both balance entries.

## 6. Unity Components

| Component | Assembly | File | Does |
|---|---|---|---|
| `PantryStation` | `Golden.Runtime` | `Scripts/Runtime/Stations/PantryStation.cs` | Rule 3.3.1 |
| `PantryPanel` | `Golden.Runtime` | `Scripts/Runtime/Pantry/PantryPanel.cs` | Rules 3.3.2 to 3.3.6; reads `Market` and `Economy`; calls `Purchase`; publishes `PanelToggled` (`SND-1`) |

`Assets/Prefabs/Stations/Pantry.prefab`: root `Pantry` on layer `Station` with `BoxCollider` center (0, 1.0, 0) size (1.2, 2.0, 0.6), `PantryStation` and `InteractableHighlight`; children `Body` and `DoorLine` at (0, 0, 0) with no collider, drawing the `Pantry` model's `Body` (the sage shaker cabinet) and `Handles` (its brass pulls and name plate) of `docs/specs/26-house-art.md` section 4.9. `InteractableHighlight.renderers` lists `Body` and `DoorLine`. The `PantryPanel` lives on a root `PantryPanel` object with a `UIDocument` using `GoldenPanelSettings` and `PantryPanel.uxml`, sort order 10, and the player's `PlayerInputReader`.

## 7. Playground

`UPG-3` extends the builder's `Stations` step to place a `Pantry.prefab` instance at (1.5, 0, -9.3) facing +z, create the root `PantryPanel` object, wire `PantryStation.panel`, and bind `PantryStation` and `PantryPanel` after `GarbageBinFeedback` in `consumers`.

## 8. Tests

| Tier | Class | Cases |
|---|---|---|
| Unit (EditMode) | `MarketTests` | With a test plug-in offer defined in the test: purchase spends, raises the level, calls `Apply` with the new level, publishes `BalanceChanged` then `ItemPurchased`; each failure in rule order (a maxed, refused, locked, unaffordable offer reports `MAX_LEVEL`); `PREREQUISITE_MISSING` names the prerequisite; `INSUFFICIENT_FUNDS` carries the shortfall; failures change nothing and publish `PurchaseRejected`; unknown id throws; `Attach` runs once per offer in display order |
| Unit (EditMode) | `MarketDescribeTests` | Each of the five statuses; next cost per level and null at max; `DescribeAll` order with a display-order tie broken by id; `Categories` order; a locked offer names its prerequisite |
| Unit (EditMode) | `MarketValidatorTests` | Each `ConfigValidator` rule of section 4.1, including a two-offer prerequisite cycle, and a plug-in's own problem reported at its path |
| Unit (EditMode) | `DevMarketTests` | `DevGrantFree` applies without spending and stops at max |
| Unit (EditMode) | `StatUpgradeOfferTests` | Level 0 adds nothing; `comfy-slippers` at 3 gives move speed 5.85; `long-reach` at 1 gives tweezers 3.6 m; `wide-sweep` at 2 gives the lint roller 0.75 m; `FLAT` adds to the flat sum; `BiggerTweezers` at 1 makes a tweezers pinch take 4 and leaves the lint roller at 6; effect before and after for `PERCENT` and `FLAT` |
| Unit (EditMode) | `EquipmentOfferTests` | Buying `lint-roller` owns and equips it; a second purchase is `MAX_LEVEL`; owning the tool another way makes it `UNAVAILABLE` with `ALREADY_OWNED` |
| Unit (EditMode) | `ContainerOfferTests` | `laundry-sack` keeps 60 contents and gives capacity 500; the effect is `Capacity` 100 to 500; carrying a bigger container refuses with `NOT_AN_UPGRADE` |
| Unit (EditMode) | `MarketConfigTests` (Config) | Each config type converts to its plug-in; a missing grant, scope or prerequisite reference is reported; `CommittedConfigTests` builds the five playground offers with cost 1 |
| Unit (EditMode) | `DevMarketPriceTests` (`UPG-4`) | Off: dev-only offers are absent from `DescribeAll` and `Categories`, and `Describe`, `Purchase`, `Level` and `DevGrantFree` throw for `mjolnir`; prices unchanged. On: `mjolnir` is first at 0 and `AVAILABLE` with 0 coins, every other offer costs the development price at each level and a dev-only offer keeps its own cost; buying `mjolnir` with 0 coins owns and equips it and publishes `ItemPurchased(mjolnir, 1, 0, 0)`; a development price of 3 is `INSUFFICIENT_FUNDS` with 2 coins; turning it off keeps levels and hides `mjolnir` again; the playground offers cost the development price |
| Unit (EditMode) | `DevMarketValidatorTests` (`UPG-4` cases) | `DevGame` is valid with a price of 1 or 0; dev-only costs below 0 or fractional are reported; an offer that is not dev-only requiring a dev-only one is reported, a dev-only one requiring one is not; a development price of -1 or 1.5 is reported |
| Unit (EditMode) | `DevMarketConfigTests` (Config, `UPG-4` cases) | `devOnly` and a 0 cost convert and validate; the development price is 1 unless configured; a free offer that is not dev-only fails validation. `MarketCommittedConfigTests` builds the five 1-coin offers and a free dev-only `mjolnir`, six in all, with a development price of 1 |
| Functional (PlayMode) | `DevMarketPantryTests` (`UPG-4`) | With the flag on: `Utensils` lists Mjolnir `Free` and the lint roller at `1 coin`, tabs unchanged, every other offer at 1 coin; buying Mjolnir with 0 coins equips it and its row shows `Owned`. With the flag off: no Mjolnir row and Mjolnir is not owned. `-dev-market` among the arguments turns the flag on in the Editor |
| Functional (PlayMode) | `PantryTests` | From spawn, looking at the pantry shows `E  Open pantry`; E opens the panel on `Utensils`, frees the cursor and keeps playtime running; tabs are `Utensils`, `Bags`, `Upgrades`; with 1 coin, `ClickBuy("lint-roller")` equips it and its row shows `Owned`; buying `comfy-slippers` with 0 coins shows `Need 1.0 more coins.`; three `long-reach` buys show `Maxed`; Esc closes and restores movement; E closes |

## 9. Legs

### UPG-1: Market

1. Requires: ECO-1, CTR-1, COL-1.
2. Build: sections 4.1 and 4.2 following rule 3.1; `PlaygroundBalance.market` empty.
3. Tests: `MarketTests`, `MarketDescribeTests`, `MarketValidatorTests`, `DevMarketTests`, the common cases of `MarketConfigTests`.
4. Done when: `node scripts/unity.mjs verify` passes.
5. Playground check: None.

### UPG-2: Offers

1. Requires: UPG-1, COL-6, CTR-3.
2. Build: sections 4.3 and 4.4 following rule 3.2; the five offer assets of section 5 in `PlaygroundBalance.market`.
3. Tests: `StatUpgradeOfferTests`, `EquipmentOfferTests`, `ContainerOfferTests`, the remaining `MarketConfigTests`.
4. Done when: `node scripts/unity.mjs verify` passes.
5. Playground check: None.

### UPG-3: Pantry

1. Requires: UPG-2, ECO-2.
2. Build: section 4.5 following rule 3.3; `Pantry.mat`, `PantryTrim.mat`, `Pantry.prefab`, the panel documents; the builder change of section 7; rebuild and commit the scene.
3. Tests: `PantryTests`.
4. Done when: `node scripts/unity.mjs verify` passes.
5. Playground check: Earn 1 coin at the bin, press E at the brown cabinet, buy the Lint Roller, close with Esc, and roll `pg-pile-04`.

### UPG-4: Development market

1. Requires: UPG-3, COL-7.
2. Build: rule 3.4 and section 4.6: `OfferCommon.DevOnly`, `GameDefinition.DevMarketPriceCoins`, `MarketSystem.DevMarketEnabled`, the validator rules, `MarketOfferConfig.devOnly`, `BalanceProfile.devMarketPriceCoins`, `DevMarket`, `GameRoot` setting the market's mode, `DevMarketMenu`, `GameText.Free`, `MjolnirAssets`; run `Golden/Build Mjolnir Assets`. Built and committed together with `COL-7`.
3. Tests: `DevMarketPriceTests`, `DevMarketValidatorTests`, `DevMarketConfigTests`, `MarketCommittedConfigTests`, `DevMarketPantryTests`.
4. Done when: `node scripts/unity.mjs verify` passes.
5. Playground check: Check Golden > Dev Market and press Play. Open the pantry: Mjolnir is first under Utensils as `Free` and every other offer reads `1 coin`. Buy it, press Esc, aim at a pile and click once: the pile is gone and the bag count does not change. Uncheck Golden > Dev Market and press Play again: Mjolnir is gone and prices are back.

## Appendix: Implementation Progress

1. 2026-12-30, UPG-1: The market primitive in `Golden.Core.Market`: `IMarketOffer`, `OfferCommon`, `MarketContext`, `MarketSystem` (purchase order, describe, categories, levels, `DevGrantFree`), `GameState.OfferLevels`, the validator's market rules with prerequisite cycles; `MarketTests`, `MarketDescribeTests`, `MarketValidatorTests`, `DevMarketTests` pass. Committed with UPG-2, since the shared definitions compile only with both.
2. 2026-12-30, UPG-2: The `StatUpgradeOffer`, `EquipmentOffer` and `ContainerOffer` plug-ins and their configs; the five 1-coin playground offers in `Assets/Config/Catalog/Market/` listed in `PlaygroundBalance.market`; `TestDefinitions.LintRoller` replaces the broom and `BiggerTweezers` proves a tool-scoped upgrade. EditMode 344 of 344, PlayMode 89 of 89.
3. 2026-12-30, UPG-3: `PantryStation` and `Pantry.prefab` at (1.5, 0, -9.3); `PantryPanel` with tabs from the market categories, rows, Buy, flash and failure lines, closing on Esc or E from the next frame; `PantryPanel.uxml` and `.uss`; the `GameText` pantry strings; `PlaygroundBuilder.Rebuild` refuses to run in Play Mode. `PantryTests` and `PantryTextTests` pass; PlayMode 100 of 100.
4. 2026-12-31, COL-7 and UPG-4 together: Mjolnir and the development market as staged; built with `Golden/Build Mjolnir Assets` and a playground rebuild. Batch verify: EditMode 406 of 406, coverage lowest 100%, PlayMode 328 of 328, build passes.
