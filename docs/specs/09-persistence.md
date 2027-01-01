# Persistence

Status: Draft, 2026-12-30.

Builds saving and loading: a versioned JSON save of the whole `GameState`, exact round trips, validation with drops and clamps for changed content, a migration chain, atomic writes with a backup and quarantine of damaged files, and saves after every meaningful action, every 60 s, and on pause, focus loss and quit. Hair in the container when the player quits stays in the container.

## 1. Dependencies

| Leg | Provides | Used as |
|---|---|---|
| `FND-1` | `com.unity.nuget.newtonsoft-json`; `Golden.Core` references `Newtonsoft.Json.dll` | Serialization |
| `ARC-1` | `GameDefinition`, `GameState` (internal constructor, `CampaignId`, `LevelId`, `CreatedAtUtc`, `ActivePlaytimeSeconds`, `Lifetime`), `GameServices`, `GameSession` (`Tick` order), `IGameEvents`, `IClock`, `IRandom`, `IGameLog`, `ServiceStatus`, `ConfigValidator`, `TestDefinitions` | Extended per `docs/specs/01-architecture-and-data-model.md` section 3.8 |
| `ARC-2` | `GameRoot` step 3, `BalanceProfile`, `DefinitionBuilder` | Load on start, persistence config |
| `HAIR-1` | `GameState.Zones`, `ZoneState.RemainingHair`, `LevelDefinition.Zones` | Zone save |
| `COL-1` | `LoadoutState`, `EquipmentEquipped`, `LevelDefinition.StartingEquipmentId` | Loadout save |
| `CTR-1` | `ContainerState`, `LevelDefinition.StartingContainerId` | Container save |
| `ECO-1` | `WalletState`, `HairDeposited` | Wallet save, trigger |
| `UPG-1` | `GameState.OfferLevels`, `IMarketOffer.Common.CostsCoins.Count` (an offer's maximum level) | Market save |
| `UPG-1` | `ItemPurchased` | Trigger |
| `PLR-3` | `PauseController.Paused` event, `GameText` in `Golden.Runtime.Text` | Save on pause, messages |
| `HUD-1` | `HudController.ShowMessage(string)` | Messages |

## 2. Scope

1. `SAVE-1`: `SaveData`, `SaveJson`, `SaveMapper`, `SaveValidator`, `SaveMigrations`, the v1 fixture.
2. `SAVE-2`: `ISaveStorage`, `InMemorySaveStorage`, `FileSaveStorage`, `SaveStorageContract`.
3. `SAVE-3`: `SaveLoader`, `SaveSystem`, `PersistenceConfig`, save events.
4. `SAVE-4`: loading in `GameRoot`, `SaveLifecycle`, save messages, and the save isolation of rule 3.8. The four save developer commands of section 4.4 join `HUD-2`, which builds the developer panel they live in.
5. Out of scope: Steam cloud saves (Phase 7), separate speed-run saves (Phase 2).

## 3. Rules

### 3.1 Save Document

1. The document is JSON written by `SaveJson.Serialize`: indented with two spaces, invariant culture, property names exactly as below, enums as strings. Doubles use round-trip formatting. Coins are `decimal` and are read back as `decimal`.
2. Schema version 1:

   ```json
   {
     "schemaVersion": 1,
     "campaignId": "0b7c6d0e-3f0a-4b8e-9d55-0b3f8c2f6a11",
     "levelId": "playground",
     "createdAtUtc": "2026-12-30T18:00:00+00:00",
     "lastSavedAtUtc": "2026-12-30T18:12:30+00:00",
     "activePlaytimeSeconds": 750.0,
     "wallet": { "balanceCoins": 42.35, "carryHair": 0.04 },
     "loadout": { "owned": ["lint-roller", "tweezers"], "equipped": "lint-roller" },
     "container": { "containerId": "small-bag", "contentsHair": 18.25 },
     "offerLevels": { "long-reach": 2 },
     "zones": { "pg-pile-01": 0.0, "pg-pile-02": 87.5 },
     "openDoors": ["pg-door-west"],
     "lifetime": { "hairCollected": 512.0, "hairDeposited": 494.0, "coinsEarned": 49.4, "coinsSpent": 15.0, "deposits": 6 }
   }
   ```

3. `owned` and `openDoors` are sorted ordinally; `offerLevels` and `zones` hold one entry per market offer and level zone, sorted ordinally by key.
4. `SaveMapper.ToState(SaveMapper.ToSave(state, t), definition)` produces a state equal to `state` in every field.

### 3.2 Parsing and Migration

1. `SaveJson.Parse(text)` returns a `JObject`, and throws `SaveFormatException` for text that is not a JSON object.
2. `SaveMigrations.Migrate(document)` throws `SaveFormatException` when `schemaVersion` is missing, not an integer, below 1, or above `CurrentSchemaVersion`. It applies `Migration_v<N>_to_v<N+1>` in order from the document's version to the current one and returns the result. `CurrentSchemaVersion` is 1 and no migration exists yet.
3. Each future schema change adds one migration, a committed fixture `Assets/Tests/EditMode/Fixtures/Saves/v<N>.json`, and a fixture test, in the same leg.
4. `SaveJson.ToSaveData(document)` throws `SaveFormatException` when a required property is missing or has the wrong JSON type.

### 3.3 Validation

`SaveValidator.Validate(data, definition)` returns `IsValid`, the problems, the fix log, and the fixed data. In order:

1. Invalid: `levelId` differs from `definition.Level.Id`; `balanceCoins` below 0; `campaignId` not a GUID; any hair amount, carry or playtime negative, NaN or infinite; `equipped` not in `owned`.
2. Dropped, each with a fix log line `Dropped unknown <kind> <id>`: `owned` ids missing from the equipment catalog, `offerLevels` keys missing from the market, `zones` keys missing from the level, `openDoors` ids missing from the level's doors. An unknown `containerId` becomes the starting container, logged as `Replaced unknown container <id>`.
3. The starting tool is added to `owned` only when no owned tool survives, because an upgrade retires the tool it replaces (`docs/specs/16-equipment-tiers.md` rule 3.2). When `equipped` is not owned, the starting tool is equipped if owned, else the first owned tool.
4. Zones missing from `zones` start at their initial hair, logged as `Added zone <id>`.
5. Clamped, with a log line: zone remaining hair above initial to initial; container contents above capacity to capacity; offer levels above max to max and below 0 to 0.
6. Invalid documents are never repaired; the loader falls back (rule 3.5).

### 3.4 Storage

1. `ISaveStorage` stores text by slot. Slots match the id format.
2. `Read(slot)` returns the main file's text or null when absent. `ReadBackup(slot)` returns the backup's text or null.
3. `WriteAtomic(slot, text)` leaves either the old main file or the new one, never a partial file. The replaced main file becomes the backup. A failure throws `SaveStorageException` and leaves the main file unchanged.
4. `Quarantine(slot, kind, atUtc)` renames the main file (or the backup, by `kind`) to `<slot>.corrupt-<yyyyMMddTHHmmssZ>.json` (or `<slot>.bak.corrupt-<...>.json`). Quarantined files are never deleted. A missing file does nothing.
5. `Delete(slot)` removes the main file and the backup, and leaves quarantined files.
6. `FileSaveStorage(root)` stores `<root>/<slot>.json` and `<root>/<slot>.json.bak`. `WriteAtomic` writes `<slot>.json.tmp`, flushes it to disk with `FileStream.Flush(true)`, then calls `File.Replace(tmp, main, bak)` when the main file exists and `File.Move(tmp, main)` otherwise. The runtime root is `Path.Combine(Application.persistentDataPath, "saves")`, created when missing.
7. `InMemorySaveStorage` keeps files in a dictionary keyed by file name, exposes them as `Files`, and throws `SaveStorageException` from `WriteAtomic` while `FailWrites` is true.
8. `SaveStorageContract` lists the cases of rules 2 to 5 as named actions on a fresh storage; both implementations run every case.

### 3.5 Loading

`SaveLoader.Load(definition, storage, clock, random, log)` uses the slot `definition.Level.SaveSlot`:

1. Main absent: a new game, `NEW_GAME`.
2. Main present and valid (parse, migrate, convert, validate): `LOADED`, with every fix log line logged as `Warn("Save", line)`.
3. Main present and invalid: the main file is quarantined. Backup valid: `RESTORED_BACKUP`. Backup absent or invalid (an invalid backup is quarantined): a new game, `NEW_AFTER_CORRUPTION`.
4. Each invalid document is logged as `Error("Save", "<file kind> rejected: <reason>")`.

### 3.6 Saving

1. `SaveSystem` subscribes to `HairDeposited`, `ItemPurchased` and `EquipmentEquipped`, each calling `RequestSave` with `DEPOSIT`, `PURCHASE` or `EQUIP`.
2. `Tick(dt)` adds `dt` to an autosave timer; when it reaches `AutosaveIntervalSeconds` it calls `RequestSave(AUTOSAVE)` and resets to 0. The session calls it after `Collection.Tick`, so pauses stop the timer.
3. `RequestSave(trigger)` marks a save pending and keeps the first trigger. `Flush()` writes once when a save is pending and clears it. The shell calls `Flush()` once per frame in `LateUpdate`, so several triggers in one frame write once.
4. `SaveNow(trigger)` writes immediately and clears any pending save.
5. A write serializes `ToSave(state, clock.UtcNow)` and calls `WriteAtomic`. Success publishes `GameSaved(slot, trigger)`. A `SaveStorageException` publishes `SaveFailed(slot, message)`, logs `Error("Save", message)`, and play continues; the next trigger retries.
6. `StartOver()` deletes the slot's save and backup through `ISaveStorage.Delete`, clears any pending save, and stops every later write of the session, so no quit, pause or unload save brings the old progress back. Success publishes `SaveDeleted(slot)` and logs `Info("Save", ...)`; a `SaveStorageException` publishes `SaveFailed` and logs an error, and writes stay stopped. The pause menu's Start Over (docs/specs/02-player-controller.md rule 3.5.8) calls it, then reloads the scene, which loads a new game.

### 3.7 Shell

1. `GameRoot` step 3 becomes: create `FileSaveStorage`, call `SaveLoader.Load`, and use its state. After step 4 it publishes `GameLoaded(slot, outcome)` and, for `RESTORED_BACKUP` and `NEW_AFTER_CORRUPTION`, shows `GameText.SaveRestored` (`Your last save could not be read. Restored the previous save.`) or `GameText.SaveReset` (`Your save could not be read. Started a new game. The damaged file was kept.`) through `ShowMessage`.
2. `SaveLifecycle` calls `Flush()` in `LateUpdate`; `RequestSave(PAUSE)` on `PauseController.Paused`; `SaveNow(QUIT)` on `PauseController.Exiting`; `SaveNow(FOCUS_LOST)` on `OnApplicationFocus(false)`; `SaveNow(QUIT)` on `OnApplicationQuit`.
3. On `SaveFailed`, `SaveLifecycle` shows `GameText.SaveFailed` (`Could not save progress.`), at most once per 60 s.
4. `GameServices` gains the storage; services in `GameRoot` step 1 use `FileSaveStorage`.

### 3.8 Save Isolation

1. With the hair switch off (`docs/specs/04-hair-world.md` rule 3.9) the level has no zones, and a save would reset every pile on the next load with hair on. `GameRoot` then uses a new `InMemorySaveStorage`: the session starts new and nothing is written to disk.
2. `GameRoot.SaveStorageOverride`, an internal static `Func<ISaveStorage>?`, replaces `FileSaveStorage` when set. A `[SetUpFixture]` in the PlayMode test assembly sets it to a new `InMemorySaveStorage` per session for every PlayMode test and clears it after, so tests never read or overwrite the owner's saves in `Application.persistentDataPath`. `SavePlayTests` set it to one shared storage across a scene reload.

## 4. Types

### 4.1 SAVE-1, Golden.Core

```csharp
// Scripts/Core/Persistence/SaveData.cs, namespace Golden.Core.Persistence (one class per file)
public sealed class SaveData
{
    [JsonProperty("schemaVersion")] public int SchemaVersion { get; set; }
    [JsonProperty("campaignId")] public string CampaignId { get; set; } = "";
    [JsonProperty("levelId")] public string LevelId { get; set; } = "";
    [JsonProperty("createdAtUtc")] public DateTimeOffset CreatedAtUtc { get; set; }
    [JsonProperty("lastSavedAtUtc")] public DateTimeOffset LastSavedAtUtc { get; set; }
    [JsonProperty("activePlaytimeSeconds")] public double ActivePlaytimeSeconds { get; set; }
    [JsonProperty("wallet")] public WalletSave Wallet { get; set; } = new();
    [JsonProperty("loadout")] public LoadoutSave Loadout { get; set; } = new();
    [JsonProperty("container")] public ContainerSave Container { get; set; } = new();
    [JsonProperty("offerLevels")] public SortedDictionary<string, int> OfferLevels { get; set; } = new(StringComparer.Ordinal);
    [JsonProperty("zones")] public SortedDictionary<string, double> Zones { get; set; } = new(StringComparer.Ordinal);
    [JsonProperty("openDoors")] public List<string> OpenDoors { get; set; } = new();   // GameState.OpenDoors (docs/specs/13-doors.md)
    [JsonProperty("lifetime")] public LifetimeSave Lifetime { get; set; } = new();
}
public sealed class WalletSave { [JsonProperty("balanceCoins")] public decimal BalanceCoins { get; set; } [JsonProperty("carryHair")] public double CarryHair { get; set; } }
public sealed class LoadoutSave { [JsonProperty("owned")] public List<string> Owned { get; set; } = new(); [JsonProperty("equipped")] public string Equipped { get; set; } = ""; }
public sealed class ContainerSave { [JsonProperty("containerId")] public string ContainerId { get; set; } = ""; [JsonProperty("contentsHair")] public double ContentsHair { get; set; } }
public sealed class LifetimeSave
{
    [JsonProperty("hairCollected")] public double HairCollected { get; set; }
    [JsonProperty("hairDeposited")] public double HairDeposited { get; set; }
    [JsonProperty("coinsEarned")] public decimal CoinsEarned { get; set; }
    [JsonProperty("coinsSpent")] public decimal CoinsSpent { get; set; }
    [JsonProperty("deposits")] public int Deposits { get; set; }
}

// Scripts/Core/Persistence/SaveFormatException.cs
public sealed class SaveFormatException : Exception { public SaveFormatException(string message); }

// Scripts/Core/Persistence/SaveJson.cs
public static class SaveJson
{
    public static string Serialize(SaveData data);
    public static JObject Parse(string text);
    public static SaveData ToSaveData(JObject document);
}

// Scripts/Core/Persistence/SaveMigrations.cs
public static class SaveMigrations
{
    public const int CurrentSchemaVersion = 1;
    public static JObject Migrate(JObject document);
}

// Scripts/Core/Persistence/SaveMapper.cs
public static class SaveMapper
{
    public static SaveData ToSave(GameState state, DateTimeOffset lastSavedAtUtc);
    public static GameState ToState(SaveData validData, GameDefinition definition);
}

// Scripts/Core/Persistence/SaveValidation.cs, SaveValidator.cs
public sealed record SaveValidation(bool IsValid, IReadOnlyList<string> Problems, IReadOnlyList<string> FixLog, SaveData Fixed);
public static class SaveValidator
{
    public static SaveValidation Validate(SaveData data, GameDefinition definition);
}
```

### 4.2 SAVE-2

```csharp
// Scripts/Core/Services/ISaveStorage.cs, namespace Golden.Core.Services
public enum SaveFileKind { MAIN, BACKUP }
public interface ISaveStorage
{
    ServiceStatus Status { get; }
    string? Read(string slot);
    string? ReadBackup(string slot);
    void WriteAtomic(string slot, string text);
    void Quarantine(string slot, SaveFileKind kind, DateTimeOffset atUtc);
    void Delete(string slot);
}
public sealed class SaveStorageException : Exception { public SaveStorageException(string message, Exception? inner = null); }

// Scripts/Core/Services/Fakes/InMemorySaveStorage.cs
public sealed class InMemorySaveStorage : ISaveStorage
{
    public IReadOnlyDictionary<string, string> Files { get; }
    public bool FailWrites { get; set; }
}

// Scripts/Core/Testing/SaveStorageContract.cs, namespace Golden.Core.Testing
public static class SaveStorageContract
{
    public static IReadOnlyList<string> CaseNames { get; }
    public static void Run(string caseName, Func<ISaveStorage> createEmpty);   // throws ContractViolationException
}

// Scripts/Runtime/Services/FileSaveStorage.cs, namespace Golden.Runtime.Services
public sealed class FileSaveStorage : ISaveStorage
{
    public FileSaveStorage(string rootDirectory);
}
```

`GameServices` appends `ISaveStorage SaveStorage`. `TestDefinitions.Services` supplies a new `InMemorySaveStorage`.

### 4.3 SAVE-3, Golden.Core and Golden.Config

```csharp
// Scripts/Core/Persistence/PersistenceDefinition.cs
public sealed record PersistenceDefinition(double AutosaveIntervalSeconds);

// Scripts/Core/Persistence/LoadOutcome.cs, LoadResult.cs, SaveLoader.cs
public enum LoadOutcome { LOADED, NEW_GAME, RESTORED_BACKUP, NEW_AFTER_CORRUPTION }
public sealed record LoadResult(LoadOutcome Outcome, GameState State);
public static class SaveLoader
{
    public static LoadResult Load(GameDefinition definition, ISaveStorage storage, IClock clock, IRandom random, IGameLog log);
}

// Scripts/Core/Persistence/SaveTrigger.cs, SaveSystem.cs
public enum SaveTrigger { DEPOSIT, PURCHASE, EQUIP, AUTOSAVE, PAUSE, FOCUS_LOST, QUIT, MANUAL }
public sealed class SaveSystem
{
    public SaveSystem(GameDefinition definition, GameState state, GameServices services, IGameEvents events);
    public bool IsPending { get; }
    public void RequestSave(SaveTrigger trigger);
    public void Flush();
    public void SaveNow(SaveTrigger trigger);
    public void Tick(double deltaSeconds);
}

// Scripts/Core/Persistence/GameSaved.cs, GameLoaded.cs, SaveFailed.cs
public sealed record GameSaved(string Slot, SaveTrigger Trigger);
public sealed record GameLoaded(string Slot, LoadOutcome Outcome);
public sealed record SaveFailed(string Slot, string Detail);

// Scripts/Config/PersistenceConfig.cs
[CreateAssetMenu(menuName = "Golden/Persistence Config")]
public sealed class PersistenceConfig : ScriptableObject
{
    [SerializeField] private float autosaveIntervalSeconds;
    public PersistenceDefinition ToDefinition();
}
```

| Type | Change |
|---|---|
| `GameDefinition` | Appends `PersistenceDefinition Persistence` |
| `GameSession` | Adds `public SaveSystem Saves`, constructed last; `Tick` calls `Saves.Tick` after `Collection.Tick` |
| `BalanceProfile` | Adds `[SerializeField] private PersistenceConfig? persistence` |
| `TestDefinitions` | `Persistence()` is `(60)`; `Game()` holds it |
| `ConfigValidator` | `AutosaveIntervalSeconds` finite and above 0 |

### 4.4 SAVE-4, Golden.Runtime and Golden.DevTools

```csharp
// Scripts/Runtime/Persistence/SaveLifecycle.cs, namespace Golden.Runtime.Persistence
public sealed class SaveLifecycle : MonoBehaviour, IGameRootConsumer
{
    [SerializeField] private PauseController? pause;
    [SerializeField] private HudController? hud;
}

// Scripts/DevTools/Commands/SaveCommands.cs, namespace Golden.DevTools.Commands (one class per file)
// HUD-2 builds these with the developer panel. Group "Save": "Save now" (SaveNow(MANUAL)); "Reload" (SaveNow(MANUAL), then reload the active scene);
// "Delete save and restart" (Saves.StartOver() of rule 3.6.6, so no unload save rewrites it, then reload the active scene); "Open saves folder" (EditorUtility.RevealInFinder in the Editor, Application.OpenURL of the folder in a player).
public sealed class SaveNowCommand : IDevCommand { }
public sealed class ReloadCommand : IDevCommand { }
public sealed class DeleteSaveCommand : IDevCommand { }
public sealed class OpenSavesFolderCommand : IDevCommand { }
```

`GameText` adds `SaveRestored`, `SaveReset` and `SaveFailed`.

## 5. Configuration

| Asset | Path | Field | Playground value |
|---|---|---|---|
| `PlaygroundPersistence` | `Assets/Config/Playground/PlaygroundPersistence.asset` | `autosaveIntervalSeconds` | 60 |
| `PlaygroundBalance` | | `persistence` | `PlaygroundPersistence` |
| `PlaygroundLevel` | | `saveSlot` | `playground` (`ARC-2`) |

## 6. Unity Components

| Component | Assembly | File | Does |
|---|---|---|---|
| `FileSaveStorage` | `Golden.Runtime` | `Scripts/Runtime/Services/FileSaveStorage.cs` | Rule 3.4.6 |
| `SaveLifecycle` | `Golden.Runtime` | `Scripts/Runtime/Persistence/SaveLifecycle.cs` | Rules 3.7.2, 3.7.3 |

`SaveLifecycle` sits on the `GameRoot` object and is appended to `consumers`.

## 7. Playground

The playground saves to slot `playground` in `Application.persistentDataPath/saves/`. The four save commands join the developer panel.

## 8. Tests

| Tier | Class | Cases |
|---|---|---|
| Unit (EditMode) | `SaveRoundTripTests` | A played state (hair removed, tools bought, coins 42.35, carry 0.04, contents 18.25, offer levels, playtime) round-trips to an equal state; serialized text equals the committed `v1.json` for the matching state; coins keep two decimals; keys are sorted |
| Unit (EditMode) | `SaveMigrationTests` | `v1.json` migrates to itself; missing, non-integer, 0 and 2 versions throw; malformed JSON and a missing property throw `SaveFormatException` |
| Unit (EditMode) | `SaveValidatorTests` | Each invalid rule; each drop, add and clamp with its log line; an equipped tool dropped falls back to the starting tool, or to an owned tool when the starting tool is retired; a save without the retired starting tool keeps it retired |
| Unit (EditMode) | `SaveStorageContractTests` | Every `SaveStorageContract` case on `InMemorySaveStorage` |
| Unit (EditMode) | `SaveLoaderTests` | No file gives `NEW_GAME`; valid main gives `LOADED`; corrupt main and valid backup give `RESTORED_BACKUP` and quarantine the main; both corrupt give `NEW_AFTER_CORRUPTION` and quarantine both; a newer schema is treated as corrupt; log lines |
| Unit (EditMode) | `SaveSystemTests` | A deposit requests a save and `Flush` writes once; three triggers in one frame write once; autosave at 60 s of ticks and not while paused; `SaveNow` writes and clears pending; a failing storage publishes `SaveFailed` and the next trigger retries; `GameSaved` carries the trigger |
| Unit (EditMode) | `PersistenceConfigTests` (Config) | Conversion; a missing `persistence` is reported |
| Functional (PlayMode) | `FileSaveStorageContractTests` | Every `SaveStorageContract` case on `FileSaveStorage` in a temporary directory |
| Functional (PlayMode) | `SavePlayTests` | Buy the lint roller, reload the scene: balance, loadout, contents and zone amounts match; a garbage main file with a valid backup restores and shows the restored message; garbage in both starts new, shows the reset message, and keeps two quarantined files; pausing writes a save; a save of the full playground state takes under 5 ms, recorded in this spec's progress appendix |

## 9. Legs

### SAVE-1: Save document

1. Requires: UPG-2.
2. Build: section 4.1 following rules 3.1 to 3.3; `Assets/Tests/EditMode/Fixtures/Saves/v1.json`.
3. Tests: `SaveRoundTripTests`, `SaveMigrationTests`, `SaveValidatorTests`.
4. Done when: `node scripts/unity.mjs verify` passes.
5. Playground check: None.

### SAVE-2: Save storage

1. Requires: SAVE-1.
2. Build: section 4.2 following rule 3.4; the `GameServices` and `TestDefinitions` changes; `GameRoot` step 1 passes a `FileSaveStorage`.
3. Tests: `SaveStorageContractTests`, `FileSaveStorageContractTests`.
4. Done when: `node scripts/unity.mjs verify` passes.
5. Playground check: None.

### SAVE-3: Load and save rules

1. Requires: SAVE-2.
2. Build: section 4.3 following rules 3.5 and 3.6; `PlaygroundPersistence`; `PlaygroundBalance.persistence`.
3. Tests: `SaveLoaderTests`, `SaveSystemTests`, `PersistenceConfigTests`.
4. Done when: `node scripts/unity.mjs verify` passes.
5. Playground check: None.

### SAVE-4: Saving in the game

1. Requires: SAVE-3, UPG-3.
2. Build: section 4.4 following rule 3.7; `GameRoot` load; `SaveLifecycle` on `GameRoot`; the four commands in `DevCommandCatalog.All`.
3. Tests: `SavePlayTests`.
4. Done when: `node scripts/unity.mjs verify` passes.
5. Playground check: Collect some hair without depositing, buy something, stop Play Mode, press Play again: coins, tools, the bag's contents and every pile are as you left them.

## Appendix: Implementation Progress

1. 2026-12-31, SAVE-1 to SAVE-4: One commit. The Core and Config legs (`SaveData` to `SaveSystem`, `InMemorySaveStorage`, `SaveStorageContract` with 14 cases, `PersistenceConfig`) were written by a parallel agent and unit tested in a dotnet harness; `FileSaveStorage`, `SaveLifecycle`, the `GameRoot` load step, the save isolation of rule 3.8 and the PlayMode tests were written beside it. Beyond rule 3.3 the validator logs `Added starting tool`, `Equipped starting tool` and `Added offer`; a second quarantine of the same file in the same second gets a unique name so no damaged file is overwritten. `PlaygroundBuilder.EnsurePersistence` writes `PlaygroundPersistence.asset`, and `WireConsumers` binds consumers on the `GameRoot` object last, so `SaveLifecycle` binds after the HUD and the pause menu. One save of the full playground state takes 0.033 ms against in-memory storage. The four save developer commands moved to `HUD-2`. PlayMode persistence tests 20 of 20 pass in the Editor; batch verify: EditMode 687 of 687, coverage lowest 100%, PlayMode 444 of 444, build passes.
2. 2026-12-31, SAVE-4 follow-up: Start Over in the pause menu (rule 3.6.6 here, rule 3.5.8 in docs/specs/02-player-controller.md), at the owner's request ahead of `HUD-2`. `SaveSystem.StartOver` deletes the save and backup and stops later writes; the pause menu confirms with Cancel focused, then reloads the scene into a new game. Batch verify: EditMode 689 of 689, coverage lowest 100%, PlayMode 445 of 445, build passes.
