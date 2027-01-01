# HUD and Developer Tools

Status: Draft, 2026-12-30.

Builds the placeholder HUD (coins, cleanliness, playtime, container, equipment, crosshair, prompt, messages) and the developer panel with its commands and overlays, available in the Editor and development builds only. The HUD reads simulation state and events and never changes them. A developer command hides every presentation component, leaving a fully playable game of gray boxes and numbers.

## 1. Dependencies

| Leg | Provides | Used as |
|---|---|---|
| `FND-2` | `Golden.DevTools` compiled only with `UNITY_EDITOR` or `DEVELOPMENT_BUILD` | Developer tools assembly |
| `ARC-1` | `GameSession` (`State`, `Events`, `Services`, `Definition`), `IGameRootConsumer`, `GameServices` | Binding and reading |
| `ARC-2` | `GameRoot` (`Session`, `consumers`) | Scene wiring |
| `PLR-1` | `PlayerInputReader` (`HasUiOwner`, `OpenUi`, `CloseUi`, `Input.Gameplay.ToggleDevTools`, `Input.UI.ToggleDevTools`), `PlayerLook.ViewCamera` | Visibility, panel input |
| `HAIR-1` | `HairWorld.OverallCleanliness`, `OverallCleanlinessChanged`, `HairWorld.DevRefillAll()`, `HairWorld.Remaining`, `ZoneCleanliness`, `LevelDefinition.Zones` | Cleanliness, commands, labels |
| `COL-1` | `Loadout.Equipped`, `EquipmentEquipped`, `Loadout.Grant`, `GameDefinition.Equipment` | Equipment display and commands |
| `CTR-1` | `ContainerSystem` (`Current`, `ContentsHair`, `CapacityHair`, `FillFraction`, `DevFill`, `Empty`, `Replace`), `ContainerChanged`, `GameDefinition.Containers` | Container display and commands |
| `ECO-1` | `EconomySystem.BalanceCoins`, `DevAddCoins`, `DevSetCoins`, `BalanceChanged`, `CoinFormat.Format`, `EconomyDefinition.CurrencyName` | Coins display and commands |
| `UPG-1` | `MarketSystem.DevGrantFree(CatalogItemId)`, `MarketSystem.Level`, `GameDefinition.Market` | Pantry commands |
| `SAVE-1` | `SaveMapper.ToSave`, `SaveJson.Serialize` | State inspector |
| `SAVE-2` | `GameServices.SaveStorage` | Service list |
| `HAIR-2` | `GameRoot.ZoneRegistry`, `HairZoneRegistry.TryGetZone(Collider, out ZoneId)` | Zone labels, `Clear aimed zone` |

## 2. Scope

1. `HUD-1`: `Hud.uxml`, `Hud.uss`, `GoldenPanelSettings`, `HudController`, `MessageQueue`, `PlaytimeFormat`, `HudConfig`, and `GameText` (`Scripts/Runtime/Text/GameText.cs`, `public static class GameText` in `Golden.Runtime.Text`), which holds every player-facing string.
2. `HUD-2`: `IDevCommand`, `DevContext`, `DevCommandCatalog`, `DevPanel`, the commands of rule 3.3.4, and `ClearAimedZoneCommand` (`docs/specs/04-hair-world.md` section 4.3).
3. `HUD-3`: zone labels, state inspector, service list, FPS overlay, hide all presentation, and the commands of rule 3.4.6.
4. Out of scope: menus and settings (Phase 2). `HUD-2` also builds the four save commands of `docs/specs/09-persistence.md` section 4.4 in a `Save` group.

## 3. Rules

### 3.1 HUD Elements

| Element | Name in `Hud.uxml` | Position | Shows | Updates on |
|---|---|---|---|---|
| Coins | `coins` | Top left | `CoinFormat.Format(balance, currencyName)` | `BalanceChanged` and on bind |
| Cleanliness | `cleanliness-label`, `cleanliness-fill` | Top center | `Clean <floor(overall x 100)>%` and a 260 px bar filled to that percent | `OverallCleanlinessChanged` and on bind |
| Playtime | `playtime` | Top right | `PlaytimeFormat.Format(ActivePlaytimeSeconds)` | When the whole second changes |
| Container | `container-label`, `container-fill` | Bottom left | `<container name>  <floor(contents)> / <capacity>` and a 260 px bar filled to the fill fraction | `ContainerChanged` and on bind |
| Equipment | `equipment` | Bottom right | `<tool name>  <Targeted or Area>, <Click or Hold>` | `EquipmentEquipped` and on bind |
| Crosshair | `crosshair`, `crosshair-cooldown` | Center | Filled: a 6 px white dot. Hollow: a 12 px white ring, 2 px wide. Cooldown: a 20 px ring scaled by the cooldown fraction, hidden at 0 | `SetCrosshair` |
| Prompt | `prompt` | 40 px below center | The prompt text, white when usable and `#9E9E9E` when not, hidden for null | `SetPrompt` |
| Messages | `messages` | Center left | Up to `maxMessages` lines, newest at the bottom | `ShowMessage` and each frame |

1. Text is the bundled Inter SemiBold (`Assets/UI/Fonts/Inter-SemiBold.ttf`, SIL Open Font License in `Inter-LICENSE.txt`), set with `-unity-font` on `:root` in `GoldenTheme.tss` so no UI Toolkit document falls back to a system font, 22 px bold, white with a 0.15 px black outline, on a `#000000` 60% backing with 6 by 10 px padding and 4 px corners. Bars are 260 px wide.
2. The container bar fill is `#DDDDDD` below `containerAmberAt`, `#FFB300` from `containerAmberAt`, and `#E53935` from `containerRedAt`.
3. The whole HUD is hidden while the input reader has a UI owner, and shown otherwise.
4. `PlaytimeFormat.Format(seconds)` gives `h:mm:ss` from the whole seconds rounded down: 0 gives `0:00:00`, 3725.9 gives `1:02:05`.
5. `MessageQueue` holds at most `maxMessages` messages. `Add(text, now)` refreshes the expiry of a message with equal text instead of adding a second one; otherwise it appends, dropping the oldest when full. Each message expires `messageSeconds` after its last add. The HUD shows each message at full opacity, fading linearly over its last 0.5 s.
6. The HUD never changes state and allocates no memory per frame except when a displayed string changes.

### 3.2 Panel Settings

`Assets/UI/GoldenPanelSettings.asset`: Scale With Screen Size, reference resolution 1280 by 720, match 0.5, so the HUD keeps its share of the view in a small Editor Game view and on a Retina display, the default runtime theme. Every UI Toolkit document in the game uses it. The HUD sorts at 0, the pantry at 10, the developer panel at 20.

### 3.3 Developer Panel

1. `ToggleDevTools` (F1) in either map toggles the panel. Opening calls `OpenUi(panel)`; closing calls `CloseUi(panel)`.
2. The panel fills the left 480 px of the screen: the heading `Developer`, then one section per command group in catalog order, each a heading and one button per command.
3. A button calls `Execute(context)`, logs `Info("Dev", "<group>/<name>")`, and catches an exception, logging `Error("Dev", "<group>/<name> failed: <message>")`.
4. `HUD-2` commands, in catalog order:

   | Group | Name | Does |
   |---|---|---|
   | `Hair` | `Refill all zones` | `Hair.DevRefillAll()` |
   | `Doors` | `Open all doors` | `Doors.DevOpenAll()` (`docs/specs/13-doors.md`) |
   | `Hair` | `Clear aimed zone` | `ClearAimedZoneCommand` of `docs/specs/04-hair-world.md` section 4.3 |
   | `Equipment` | `Grant all tools` | `Loadout.Grant` for every catalog tool in tier order, then `Equip` the starting tool |
   | `Container` | `Fill` | `Container.DevFill()` |
   | `Container` | `Empty without payout` | `Container.Empty()` |
   | `Container` | `Next container` | `Container.Replace` with the catalog's next container after the carried one, wrapping |
   | `Economy` | `Add 100 coins` | `Economy.DevAddCoins(100)` |
   | `Economy` | `Add 1,000 coins` | `Economy.DevAddCoins(1000)` |
   | `Economy` | `Set coins to 0` | `Economy.DevSetCoins(0)` |
   | `Time` | `Time scale 0.25` | `Time.timeScale = 0.25` |
   | `Time` | `Time scale 1` | `Time.timeScale = 1` |
   | `Time` | `Time scale 4` | `Time.timeScale = 4` |

5. Commands change state only through simulation systems and their `Dev` entry points.
6. `DevCommandCatalog.All` is a static read-only list built once; legs append their commands to its initializer.

### 3.4 Overlays

1. Zone labels (`Hair` / `Toggle zone labels`): a `TextMesh` (`LegacyRuntime.ttf`, character size 0.04) 1.5 m above each zone center reading `<id>`, `<floor(remaining)> / <initial>` and `<floor(cleanliness x 100)>% clean` on three lines, facing the camera, refreshed every 0.25 s. Off at start.
2. State inspector (`View` / `Toggle state inspector`): a right-side panel 560 px wide showing `SaveJson.Serialize(SaveMapper.ToSave(state, clock.UtcNow))` in a scroll view, refreshed once per second, with a `Copy` button that sets `GUIUtility.systemCopyBuffer`. Off at start.
3. Service list (`View` / `Toggle service list`): one line per service in `GameServices` as `<property name>: <implementation type name>, <Status.Detail>`. Off at start.
4. FPS overlay (`View` / `Toggle FPS`): top right under the playtime, `<fps> FPS  worst <ms> ms` over the last 2 s, refreshed every 0.5 s. Off at start.
5. Hide all presentation (`View` / `Toggle presentation`): disables every enabled `MonoBehaviour` in the loaded scenes whose type is in assembly `Golden.Presentation`, remembering them; toggling again re-enables exactly those. Every `Golden.Presentation` component hides every renderer, particle system, audio source and light it created or owns in `OnDisable` and restores them in `OnEnable`. `DoorView` is the exception: a door panel is the door's gray box, so with presentation hidden it stays visible and snaps to the simulated state instead of sliding. Developer tools may search the scene; gameplay code never does.
6. `HUD-3` commands: `Pantry` / `Grant everything` (`DevGrantFree` on each offer the pantry lists until it is at its maximum; development-only offers count only with the development market on), and the toggles above.

## 4. Types

### 4.1 HUD-1

```csharp
// Scripts/Core/Ui/MessageQueue.cs, namespace Golden.Core.Ui
public sealed class MessageQueue
{
    public MessageQueue(int maxMessages, double messageSeconds);
    public void Add(string text, double nowSeconds);
    public void Prune(double nowSeconds);
    public IReadOnlyList<QueuedMessage> Messages { get; }
}
public readonly record struct QueuedMessage(string Text, double ExpiresAtSeconds);

// Scripts/Core/Ui/PlaytimeFormat.cs
public static class PlaytimeFormat { public static string Format(double seconds); }

// Scripts/Config/HudConfig.cs
[CreateAssetMenu(menuName = "Golden/HUD Config")]
public sealed class HudConfig : ScriptableObject
{
    [SerializeField] private float messageSeconds;
    [SerializeField] private int maxMessages;
    [SerializeField] private float containerAmberAt;
    [SerializeField] private float containerRedAt;
    public float MessageSeconds { get; }
    public int MaxMessages { get; }
    public float ContainerAmberAt { get; }
    public float ContainerRedAt { get; }
}

// Scripts/Runtime/Hud/HudController.cs, namespace Golden.Runtime.Hud
public sealed class HudController : MonoBehaviour, IGameRootConsumer
{
    [SerializeField] private UIDocument? document;
    [SerializeField] private HudConfig? config;
    [SerializeField] private PlayerInputReader? input;
    public void SetPrompt(string? text, bool usable);
    public void SetCrosshair(bool filled, float cooldownFraction);
    public void ShowMessage(string text);
    public bool IsVisible { get; }
    public string CoinsText { get; }
    public string CleanlinessText { get; }
    public string PlaytimeText { get; }
    public string ContainerText { get; }
    public string EquipmentText { get; }
    public string? PromptText { get; }
    public bool CrosshairFilled { get; }
    public IReadOnlyList<QueuedMessage> Messages { get; }
}
```

`GameText` adds `Cleanliness(double overall)`, `ContainerLabel(string name, double contents, double capacity)`, `EquipmentLabel(EquipmentDefinition tool)`.

### 4.2 HUD-2, Golden.DevTools

```csharp
// Scripts/DevTools/Panel/IDevCommand.cs, namespace Golden.DevTools.Panel
public interface IDevCommand
{
    string Group { get; }
    string Name { get; }
    void Execute(DevContext context);
}

// Scripts/DevTools/Panel/DevContext.cs
public sealed record DevContext(GameSession Session, Camera ViewCamera, GameRoot Root, DevPanel Panel);

// Scripts/DevTools/Panel/DevCommandCatalog.cs
public static class DevCommandCatalog { public static IReadOnlyList<IDevCommand> All { get; } }

// Scripts/DevTools/Panel/DevPanel.cs
public sealed class DevPanel : MonoBehaviour, IGameRootConsumer
{
    [SerializeField] private UIDocument? document;
    [SerializeField] private PlayerInputReader? input;
    [SerializeField] private PlayerLook? look;
    [SerializeField] private GameRoot? root;
    public bool IsOpen { get; }
    public void Toggle();
    public void Execute(string group, string name);   // the button handler, public for tests
}

// Scripts/DevTools/Commands/*.cs, namespace Golden.DevTools.Commands: one class per command of rule 3.3.4
```

`Assets/UI/DevPanel.uxml` and `DevPanel.uss` hold the panel layout of rule 3.3.2.

### 4.3 HUD-3, Golden.DevTools

```csharp
// Scripts/DevTools/Overlays/ZoneLabels.cs, StateInspector.cs, ServiceList.cs, FpsOverlay.cs, PresentationToggle.cs
public sealed class ZoneLabels : MonoBehaviour, IGameRootConsumer { public bool IsOn { get; } public void Toggle(); }
public sealed class StateInspector : MonoBehaviour, IGameRootConsumer { public bool IsOn { get; } public string Json { get; } public void Toggle(); }
public sealed class ServiceList : MonoBehaviour, IGameRootConsumer { public bool IsOn { get; } public IReadOnlyList<string> Lines { get; } public void Toggle(); }
public sealed class FpsOverlay : MonoBehaviour { public bool IsOn { get; } public void Toggle(); }
public sealed class PresentationToggle : MonoBehaviour { public bool PresentationHidden { get; } public void Toggle(); }
```

The overlays sit on the `DevTools` root object; `DevContext.Panel` exposes them as properties `ZoneLabels`, `StateInspector`, `ServiceList`, `FpsOverlay`, `PresentationToggle` for the toggle commands.

## 5. Configuration

| Asset | Path | Field | Playground value |
|---|---|---|---|
| `PlaygroundHud` | `Assets/Config/Playground/PlaygroundHud.asset` | `messageSeconds` | 3 s |
| | | `maxMessages` | 3 |
| | | `containerAmberAt` | 0.75 |
| | | `containerRedAt` | 0.90 |

## 6. Unity Components

| Component | Assembly | File | Does |
|---|---|---|---|
| `HudController` | `Golden.Runtime` | `Scripts/Runtime/Hud/HudController.cs` | Rules 3.1 |
| `DevPanel` | `Golden.DevTools` | `Scripts/DevTools/Panel/DevPanel.cs` | Rules 3.3 |
| `ZoneLabels`, `StateInspector`, `ServiceList`, `FpsOverlay`, `PresentationToggle` | `Golden.DevTools` | `Scripts/DevTools/Overlays/` | Rules 3.4.1 to 3.4.5 |

## 7. Playground

1. `HUD-1` adds a root `Hud` object with `UIDocument` (`Hud.uxml`, `GoldenPanelSettings`, sort order 0) and `HudController` (`PlaygroundHud`, the player's `PlayerInputReader`), appended to `consumers`.
2. `HUD-2` adds a root `DevTools` object with `UIDocument` (`DevPanel.uxml`, sort order 20) and `DevPanel`, appended to `consumers`, in the playground and the house. `Golden.DevTools` compiles only in the Editor and development builds, so a release build strips the object first (`53-windows-build.md`).
3. `HUD-3` adds the overlays to `DevTools`; the binding ones are appended to `consumers`.

## 8. Tests

| Tier | Class | Cases |
|---|---|---|
| Unit (EditMode) | `MessageQueueTests` | Adds up to the maximum and drops the oldest; a repeat refreshes instead of stacking; `Prune` removes expired; expiry at exactly `messageSeconds` |
| Unit (EditMode) | `PlaytimeFormatTests` | 0, 59.9, 60, 3599, 3600 and 3725.9 seconds |
| Unit (EditMode) | `HudConfigTests` (Config) | `CommittedConfigTests` covers `PlaygroundHud`: amber below red, both within 0 to 1, message values above 0 |
| Functional (PlayMode) | `HudTests` | On start: `0.0 coins`, `Clean 0%`, `Small Bag  0 / 100`, `Tweezers  Targeted, Click`; `DevAddCoins(9.57)` shows `9.5 coins`; `DevFill` shows `Small Bag  100 / 100` and a red bar; `DevClear` of `pg-pile-05` shows `Clean 50%`; playtime reads `0:00:02` after 2 s; `OpenUi` hides the HUD; three messages stack and a fourth drops the first |
| Functional (PlayMode) | `DevPanelTests` | F1 opens the panel and frees the cursor; F1 closes it; each `HUD-2` command changes what its row states; a throwing test command logs an error and the panel stays usable |
| Functional (PlayMode) | `OverlayTests` | Zone labels show 5 labels with `pg-pile-04`, `150 / 150`; the state inspector JSON parses and has `schemaVersion` 1; the service list has the four services and names `InMemorySaveStorage`, the PlayMode save of `docs/specs/09-persistence.md` rule 3.8; hiding presentation disables every `Golden.Presentation` component and their renderers, collection and depositing still work, and toggling again restores them; `Grant everything` raises every listed offer to its maximum; the FPS overlay reads `<fps> FPS  worst <ms> ms` |

## 9. Legs

### HUD-1: HUD

1. Requires: HAIR-3, COL-2, ECO-1.
2. Build: section 4.1 following rules 3.1 and 3.2; `GameText` with the strings of section 4.1; `Hud.uxml`, `Hud.uss`, `GoldenPanelSettings.asset`, `PlaygroundHud`; the `Hud` object.
3. Tests: `MessageQueueTests`, `PlaytimeFormatTests`, `HudTests` for the elements that exist without later legs (coins, cleanliness, playtime, container, equipment, visibility, messages).
4. Done when: `node scripts/unity.mjs verify` passes.
5. Playground check: Every HUD element shows its starting value, and the playtime counts up.

### HUD-2: Developer panel

1. Requires: HUD-1, PLR-3.
2. Build: section 4.2 following rule 3.3; the command classes, `ClearAimedZoneCommand` included; the `DevTools` object.
3. Tests: `DevPanelTests`.
4. Done when: `node scripts/unity.mjs verify` passes.
5. Playground check: F1 opens the panel; Economy > Add 1,000 coins changes the HUD to `1,000.0 coins`; Container > Fill fills the bar.

### HUD-3: Overlays

1. Requires: SAVE-4.
2. Build: section 4.3 following rule 3.4; the `HUD-3` commands; the `OnDisable` and `OnEnable` behavior of rule 3.4.5 in every existing `Golden.Presentation` component.
3. Tests: `OverlayTests`.
4. Done when: `node scripts/unity.mjs verify` passes.
5. Playground check: F1 > View > Toggle presentation and keep playing with gray boxes and numbers; toggle zone labels and watch the numbers fall as you collect.

## Appendix: Implementation Progress

1. 2026-12-30, HUD-1: Section 4.1 following rules 3.1 and 3.2, with `GameText`, `Hud.uxml`, `Hud.uss` and `PlaygroundHud` (3 s, 3, 0.75, 0.90). `PlaygroundBuilder` writes `PlaygroundHud` and the root `Hud` object (`UIDocument` with `Hud.uxml`, `GoldenPanelSettings`, sort order 0; `HudController` with the player's `PlayerInputReader`), and lists it in `consumers` after `HairZoneRegistry`. `CommittedConfigTests` covers `PlaygroundHud`. `HudController` exposes `PromptUsable` and `CrosshairCooldown` for tests, and swaps the classes `crosshair--filled` and `crosshair--hollow`. 282 EditMode tests and 28 HUD PlayMode tests pass in the Editor.
2. 2026-12-30, playtest fix: Owner playtest. The HUD was unreadable in a 501 by 417 Game view, because a 1920-wide reference matched on width scaled 20 px text to about 5 px. `GoldenPanelSettings` now scales from 1280 by 720 with match 0.5. Text is 22 px bold with a black outline, and bars are 260 px. Checked with Game view captures on a 2078 by 1454 Retina display.
3. 2026-12-31, HUD-2: Section 4.2 following rule 3.3. `DevPanel` builds one section per group in first-appearance order with a button per command, inside a `ScrollView` so every button fits a 720 px screen; `Commands` is internal so tests add a throwing command. The commands of rule 3.3.4 plus the `Save` group of `docs/specs/09-persistence.md` section 4.4 make 17 entries; `AddCoinsCommand` and `TimeScaleCommand` each serve their three or two rows. `Delete save and restart` calls `Saves.StartOver()` so the unload save cannot rewrite the file. `GameRoot.SavesFolder` names the save folder for `Open saves folder`, whose opener tests replace. `PlaygroundBuilder.BuildDevTools` puts the `DevTools` root in both scenes. `Golden.DevTools` gains `AssemblyInfo.cs` and `IsExternalInit.cs`. `DevPanelTests` 5 of 5 pass in the Editor; batch verify: EditMode 689 of 689, coverage lowest 100%, PlayMode 450 of 450, build passes.
4. 2026-12-31, HUD-3: Section 4.3 following rule 3.4. The overlays sit on the `DevTools` root beside `DevPanel` and share its `UIDocument`: `DevPanel.uxml` gains `fps`, `service-list` and `state-inspector`. `ZoneLabels` parents its `TextMesh` labels to `DevTools` and turns them toward the view camera in `LateUpdate`. `PresentationToggle` walks each loaded scene's roots instead of a global object search. `AudioCuePlayer` (stops and disables its voices, releasing loops), `BlackHoleView` (drops its visuals; `Update` rebuilds them), `PoolWater` (hides its surface) and `DoorView` (snaps to the simulated state) gain the `OnDisable` behavior of rule 3.4.5; the other nine `Golden.Presentation` components already had it. The state inspector test proves the JSON by loading it through `SaveLoader`, because `Golden.Runtime.Tests` does not reference the JSON library. DevTools PlayMode tests 11 of 11 pass in the Editor; batch verify: EditMode 689 of 689, coverage lowest 100%, PlayMode 456 of 456, build passes.
