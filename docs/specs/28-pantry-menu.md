# Pantry Menu

Status: Approved, 2027-01-01.

Replaces the pantry's tabbed list with an upgrade grid and a detail panel. Each column is one upgrade path: the utensil line, the bag line, and each level upgrade, with better upgrades further down the column. Each cell is one purchase, shown as an image, and marked as owned, next or locked. Clicking a cell, or reaching it with the arrow keys, shows its large image, name, description, effect and price in a detail panel on the right, where `Buy` or Enter buys it. Utensils and bags show a rendering of their model; level upgrades show an icon (a foot for movement speed). The market, its offers and the purchase rule of `docs/specs/08-pantry-and-upgrades.md` are unchanged; only the screen changes. The menu never equips a utensil.

## 1. Dependencies

| Leg | Provides | Used as |
|---|---|---|
| `UPG-1` | `MarketSystem` | `IReadOnlyList<OfferDescription> DescribeAll()`, `IReadOnlyList<string> Categories()`, `OfferDescription Describe(CatalogItemId)`, `PurchaseResult Purchase(CatalogItemId)`, `bool DevMarketEnabled` |
| `UPG-1` | `OfferDescription` | `(CatalogItemId Id, string DisplayName, string Description, string Category, int Level, int MaxLevel, decimal? NextCostCoins, OfferStatus Status, CatalogItemId? LockedBy, OfferRefusal Refusal, OfferEffect Effect)` |
| `UPG-1` | `OfferCommon` | `Prerequisites` (`IReadOnlyList<Prerequisite>`), `DevOnly`; read through `GameDefinition.Market[id].Common` |
| `UPG-1` | `OfferStatus` | `AVAILABLE`, `TOO_EXPENSIVE`, `MAXED`, `LOCKED`, `UNAVAILABLE` |
| `UPG-3` | `PantryStation`, `PantryPanel` | `PantryPanel.Open()`, `Close()`, `IsOpen`, `BalanceText`, `PanelName`; `PantryStation.panel` |
| `UPG-3` | `GameText` | `PantryTitle`, `PantryClose`, `Buy`, `Owned`, `LevelLine(int, int)`, `EffectLine(OfferEffect)`, `Price(decimal)`, `Requires(string)`, `Refusal(OfferRefusal)`, `PurchaseFailure(PurchaseResult, string)` |
| `PLR-1` | `PlayerInputReader` | `OpenUi(object)`, `CloseUi(object)`, `Input.UI.Cancel`, `Input.UI.Interact`, `Input.UI.Navigate`, `Input.UI.Submit` |
| `TOOL-2` | `ToolModelSet` | `bool TryGet(ToolModelKind, out GameObject)`; `Assets/Art/Models/Tools/ToolModels.asset` |
| `TOOL-6` | The five bags | `small-bag`, `laundry-sack`, `portable-bin`, `wheelie-bin`, `pocket-dimension` |

## 2. Scope

1. `SHOP-1`: `MarketSystem.Columns()`, the grid's columns and cells, in `Golden.Core`.
2. `SHOP-2`: `PantryPanel` rebuilt as the grid and the detail panel, with its documents and styles, keyboard navigation, and the tests and scenario that use it.
3. `SHOP-3`: `PantryArtCatalog`, `PantryArtBaker`, the baked images of every utensil, bag and level upgrade, and placeholder bag models.
4. `SHOP-4` (art track): Blender models for the five bags, and the images baked again from them.
5. Out of scope: the pause and main menus, which keep their look; equipping a utensil from the pantry; prices, which stay as `docs/specs/16-equipment-tiers.md` rule 3.4.3 sets them.

## 3. Rules

### 3.1 Columns

1. `MarketSystem.Columns()` lays out every present offer (`DescribeAll()`) in columns, category by category in `Categories()` order.
2. Within a category, offers are taken in `DescribeAll()` order. An offer whose prerequisites name an offer of the same category joins that offer's column, below it. A dev-only offer joins its category's first column, at the top. Every other offer starts a new column.
3. A column's title is its category when the category has one column, and otherwise the display name of the column's first offer that is not dev-only.
4. Each offer gives one cell per level, levels 1 to `MaxLevel`, top to bottom.
5. A cell's state:
   1. `OWNED` when its level is at or below the offer's level.
   2. `NEXT` when its level is the offer's level plus 1 and the offer's status is `AVAILABLE` or `TOO_EXPENSIVE`.
   3. `LOCKED` otherwise.
6. In the house the columns are `Utensils` (the eight utensils, with Mjolnir at the top while the development market is on), `Bags` (Backpack, Portable Bin, Wheelie Bin, Pocket Dimension), `Movement Speed`, `Collection Volume` and `Collection Range` (five cells each). In the playground they are `Utensils`, `Bags`, `Comfy Slippers`, `Long Reach` and `Wide Sweep`.

### 3.2 The Menu

1. `Open()` shows the menu and selects the first `NEXT` cell of the first column, or the column's first cell when it has no `NEXT` cell. The session keeps running, as before.
2. The menu shows the title `Pantry` and the balance at the top, the grid on the left and the detail panel on the right, and `Esc or E to close` at the bottom.
3. The grid shows each column's title above its cells. A cell shows the offer's image, and for an offer of more than one level, the cell's level at its lower right. A line joins each cell to the one below it.
4. An `OWNED` cell shows in full color with a gold check at its upper right. A `NEXT` cell has a gold outline and shows its price under its image, in gold when the balance covers it and in grey when it does not. A `LOCKED` cell shows dimmed to 35% with a lock at its upper right.
5. Clicking a cell selects it. `UI/Navigate` moves the selection up or down within a column, stopping at its ends, and left or right to the next column at the same row, or at that column's last cell when it is shorter. The selected cell is drawn 6% larger with a white outline.
6. The detail panel shows, for the selected cell:
   1. The image, 280 by 280 px.
   2. The cell's name: the offer's display name, followed by the level for an offer of more than one level (`Movement Speed 3`).
   3. `GameText.LevelLine(level, max)` for an offer of more than one level.
   4. The description.
   5. For a `NEXT` cell, `GameText.EffectLine(effect)` and `GameText.Price(cost)`. For an `OWNED` cell, `Owned`. For a `LOCKED` cell: `GameText.Requires(name)` with the name of the cell above it, or of the offer's missing prerequisite for a column's first cell; or `GameText.Refusal(refusal)` when the offer's status is `UNAVAILABLE`.
   6. The `Buy` button, enabled only for a `NEXT` cell.
7. `Buy`, or `UI/Submit` (Enter), calls `Purchase` for the selected cell's offer. On success every cell and the balance refresh, the bought cell flashes gold (`#E8B04A`) for 0.3 s, and the selection moves to the cell below when there is one. On failure, `GameText.PurchaseFailure(result, prerequisiteName)` shows under the button until the selection changes or the menu refreshes.
8. `UI/Cancel` (Esc) or `UI/Interact` (E) closes the menu from the frame after it opened, as before.
9. The menu never equips a utensil; buying one equips it, as the offer of `docs/specs/16-equipment-tiers.md` does.

### 3.3 Images

1. Every offer has an image in `PantryArtCatalog`, keyed by offer id. A cell and the detail panel show the same image. An offer with no image shows its display name's first letter, 64 px, on the cell's background.
2. A utensil's image is a rendering of its model from `ToolModelSet`. A bag's image is a rendering of its model. A level upgrade's image is an icon for its stat: `MOVE_SPEED` a foot, `COLLECTION_RATE` a funnel over a pile of hair, `COLLECTION_RANGE` an arrow reaching to a crosshair, `COLLECTION_RADIUS` three rings.
3. Renderings are 512 by 512 px with a transparent background: the model seen from 30 degrees above and 35 degrees to its left, framed to 80% of the image, lit by a white key light and a warm fill.
4. Icons are 512 by 512 px: gold (`#E8B04A`) shapes with soft edges on a transparent background.
5. Until `SHOP-4`, the bag models are primitive shapes built by the baker: the Phanny Pack a flat pouch on a belt, the Backpack a rounded pack with two straps, the Portable Bin a short cylinder with handles, the Wheelie Bin a tall box with a hinged lid and two wheels, and the Pocket Dimension a dark purple sphere in a glowing ring.

### 3.4 Look

1. The menu is 1180 by 660 px at the reference resolution of 1280 by 720, centered on a full-screen backdrop of black at 55%.
2. The panel is `#15171C` at 96% with 16 px corners and a 1 px `#2E323B` border. Text is Inter SemiBold in white; secondary text is `#9AA0AA`.
3. Cells are 54 by 54 px with 12 px corners on `#23262E`, 6 px apart, in columns 96 px wide, so the house's columns fit without scrolling; the grid scrolls when a column is taller. Connector lines are 3 px wide: gold between owned cells, `#3A3F4A` elsewhere.
4. The detail panel is 380 px wide on `#1C1F26` with 12 px corners; behind the image sits a soft gold glow. The `Buy` button is 48 px tall, gold with dark text, and dims when disabled.
5. Selection and hover change scale and outline over 0.12 s.

## 4. Types

### 4.1 SHOP-1, Golden.Core

```csharp
// Scripts/Core/Market/MarketCellState.cs
public enum MarketCellState { OWNED, NEXT, LOCKED }

// Scripts/Core/Market/MarketCell.cs
/// <param name="OfferId">The offer the cell buys a level of.</param>
/// <param name="Level">The level the cell stands for, 1 to the offer's maximum.</param>
public sealed record MarketCell(CatalogItemId OfferId, int Level, MarketCellState State);

// Scripts/Core/Market/MarketColumn.cs
public sealed record MarketColumn(string Category, string Title, IReadOnlyList<MarketCell> Cells);

// Scripts/Core/Market/MarketSystem.cs, added
/// <summary>Every present offer laid out in columns (docs/specs/28-pantry-menu.md section 3.1).</summary>
public IReadOnlyList<MarketColumn> Columns();
```

### 4.2 SHOP-2, Golden.Runtime

```csharp
// Scripts/Runtime/Pantry/PantryPanel.cs, namespace Golden.Runtime.Pantry
public sealed class PantryPanel : MonoBehaviour, IGameRootConsumer
{
    [SerializeField] private UIDocument? document;
    [SerializeField] private PlayerInputReader? input;
    [SerializeField] private PantryArtCatalog? art;
    public const string PanelName = "pantry";
    public event Action<bool>? Toggled;
    public bool IsOpen { get; }
    public string BalanceText { get; }
    public IReadOnlyList<string> ColumnTitles { get; }
    public MarketCell? Selected { get; }
    public string DetailText { get; }            // every visible detail label joined by " | ", for tests
    public Texture? DetailImage { get; }
    public bool BuyEnabled { get; }
    public void Bind(GameSession session);
    public void Open();
    public void Close();
    public MarketCellState CellState(CatalogItemId id, int level);
    public void Select(CatalogItemId id, int level);
    public void Navigate(int columns, int rows);  // rule 3.2.5; UI/Navigate calls it
    public void ClickBuy();                       // rule 3.2.7 for the selected cell
    public void ClickBuy(CatalogItemId id);       // selects the offer's next level, or its last cell, then ClickBuy()
}
```

### 4.3 SHOP-3, Golden.Runtime and Golden.Editor

```csharp
// Scripts/Runtime/Pantry/PantryArtCatalog.cs
public sealed class PantryArtCatalog : ScriptableObject
{
    public bool TryGet(CatalogItemId id, out Texture2D image);
    internal void Configure(IEnumerable<(string OfferId, Texture2D Image)> entries);
}

// Scripts/Editor/PantryArtBaker.cs
public static class PantryArtBaker
{
    public const string Folder = "Assets/Art/Generated/Pantry";
    public const string CatalogPath = Folder + "/PantryArt.asset";
    [MenuItem("Golden/Art/Bake Pantry Images")] public static void Bake();
}
```

## 5. Configuration

| Asset | Field | Type | Value |
|---|---|---|---|
| `Assets/Art/Generated/Pantry/PantryArt.asset` | entries | offer id and `Texture2D` | One entry per offer of both levels |
| `Assets/Art/Generated/Pantry/<offer-id>.png` | | 512 by 512 RGBA, sRGB, no mipmaps | Rule 3.3 |

## 6. Unity Components

| Component | Assembly | File | Does |
|---|---|---|---|
| `PantryPanel` | `Golden.Runtime` | `Scripts/Runtime/Pantry/PantryPanel.cs` | Section 3.2; reads `Market`, `Economy` and `PantryArtCatalog`; calls `Purchase`; publishes `PanelToggled` |

`Assets/UI/PantryPanel.uxml` and `PantryPanel.uss` hold the layout of section 3.4. Both builders set `PantryPanel.art` to `PantryArt.asset`.

## 7. Playground

The playground pantry shows the grid of rule 3.1.6. `Golden/Art/Bake Pantry Images` writes every image.

## 8. Tests

| Tier | Class | Cases |
|---|---|---|
| Unit (EditMode) | `MarketColumnTests` | A same-category prerequisite chain is one column, top to bottom; an offer with no prerequisite starts a column; a multi-level offer gives a cell per level; a category of one column takes its name and one of several columns takes each first offer's name; a dev-only offer sits at the top of the first column and never names it; states `OWNED`, `NEXT` (available and too expensive) and `LOCKED` (missing prerequisite, later levels, unavailable); dev-only offers are absent with the development market off |
| Functional (PlayMode) | `PantryArtTests` | In the playground with the development market on, and in the house, selecting each cell shows a 512 by 512 image in the detail panel |
| Functional (PlayMode) | `PantryTests` | E opens the menu with the columns of rule 3.1.6 and the lint roller selected, and playtime keeps running; with 1 coin, `Buy` buys the lint roller, the cell turns `OWNED` and flashes, the selection moves to the broom; with no coins, Buy shows the shortfall; three Long Reach buys make its three cells `OWNED`; arrows move the selection as rule 3.2.5 states; Enter buys; a locked cell's detail shows `Requires` the cell above and Buy is disabled; the detail shows the selected offer's image; Esc and E close and restore movement |
| Functional (PlayMode) | `DevMarketPantryTests` | With the flag on, Mjolnir is at the top of `Utensils`, free, and buying it with no coins equips it; with the flag off it is absent |

## 9. Legs

### SHOP-1: Columns

1. Requires: UPG-1.
2. Build: section 4.1 following rule 3.1.
3. Tests: `MarketColumnTests`.
4. Done when: `node scripts/unity.mjs verify` passes.
5. Playground check: None.

### SHOP-2: The menu

1. Requires: SHOP-1, UPG-3.
2. Build: section 4.2 following sections 3.2 and 3.4; `PantryPanel.uxml` and `.uss`; `PlayerScenarioWorld.Buy` calls `ClickBuy(id)`.
3. Tests: `PantryTests` and `DevMarketPantryTests` as section 8 states.
4. Done when: `node scripts/unity.mjs verify` passes.
5. Playground check: open the pantry, walk the grid with the arrow keys, and buy the lint roller with Enter.

### SHOP-3: Images

1. Requires: SHOP-2, TOOL-6.
2. Build: section 4.3 following section 3.3; the baked images and the catalog; both builders wire `PantryPanel.art`.
3. Tests: `PantryArtTests`.
4. Done when: `node scripts/unity.mjs verify` passes.
5. Playground check: every cell shows its rendering or icon, and the detail panel shows it large.

### SHOP-4: Bag models

1. Requires: SHOP-3; Blender (`docs/specs/25-art-pipeline.md`).
2. Build: `art-source/bags/build.py` writing the five bag models of rule 3.3.5 to `Assets/Art/Models/Bags/`; the baker renders them in place of the primitive shapes; bake again.
3. Tests: the existing cases.
4. Done when: `node scripts/unity.mjs verify` passes.
5. Playground check: the Bags column shows the Blender bags.

## Appendix: Implementation Progress

1. 2027-01-01, SHOP-1 to SHOP-3: One commit. `MarketSystem.Columns()` builds the grid in `Golden.Core`; `PantryPanel` draws it with the detail panel, the `PantryGlyph` check and lock, and `UI/Navigate` and `UI/Submit`; `PantryArtBaker` renders every utensil from its Blender model and every bag from `PantryBagModels` in a preview scene with an orthographic camera, framing a second time on the pixels the first render shows because some tool models hold parts that never draw; `PantryIcons` draws the stat icons from signed distance shapes. The broom's mound, the hand vacuum's cup fill and the black hole gauntlet's orb are hidden in their renderings, as they show empty when bought. The image tests run in PlayMode (`PantryArtTests`), because the EditMode test assemblies do not reference `Golden.Runtime`.
