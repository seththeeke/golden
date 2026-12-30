# Game Architecture

Status: Standard, 2026-12-30.

The game is a deterministic simulation with a Unity shell around it. Gameplay rules, quantities and progression live in plain C# that knows nothing about scenes, meshes, materials, audio or Steam. Unity reads player input into the simulation and draws what the simulation reports. Art, audio, levels and platform features are layers on a stable core, and any of them can be replaced without touching a gameplay rule.

## 1. Layers

| Layer | Assembly | Folder in `game/Assets/` | Holds | May reference |
|---|---|---|---|---|
| Simulation | `Golden.Core` | `Scripts/Core/` | Ids, definitions, runtime state, systems, events, save data and migrations, service interfaces | Nothing from Unity (`noEngineReferences: true`); `Newtonsoft.Json` only |
| Configuration | `Golden.Config` | `Scripts/Config/` | ScriptableObject authoring types, their conversion into Core definitions, and validation | `Golden.Core`, `UnityEngine` |
| Gameplay shell | `Golden.Runtime` | `Scripts/Runtime/` | The composition root, player controller, input, interaction, targeting, zone authoring, platform service implementations, HUD and menus | `Golden.Core`, `Golden.Config`, Unity packages |
| Presentation | `Golden.Presentation` | `Scripts/Presentation/` | Visual and audio reactions: hair pile visuals, collection effects, equipment models, sound cues | `Golden.Core`, Unity packages |
| Developer tools | `Golden.DevTools` | `Scripts/DevTools/` | The debug panel, cheats, gizmos, the state inspector and the scenario runner | `Golden.Core`, `Golden.Runtime`, Unity packages; compiled only when `UNITY_EDITOR` or `DEVELOPMENT_BUILD` is defined |
| Editor tooling | `Golden.Editor` | `Scripts/Editor/` | Build scripts, scene builders, menu commands, config validation in the Editor | Every assembly above; Editor platform only |
| Platform | `Golden.Steam` | `Scripts/Steam/` | Steam implementations of Core service interfaces (Phase 7) | `Golden.Core`, Steamworks |

1. Assembly definition references enforce this table. The compiler rejects any reference the table does not list, so the boundary is a build failure, not a review comment.
2. Nothing references `Golden.Presentation`. Removing every Presentation component from a scene leaves a fully playable, ugly game.
3. `Golden.Core` never reads `UnityEngine.Time`, `UnityEngine.Random`, `DateTime.Now` or the file system directly. Elapsed time arrives as an argument, wall-clock time through `IClock`, randomness through `IRandom`, and storage through `ISaveStorage`.
4. Vectors in `Golden.Core` are `System.Numerics.Vector3`. `Golden.Runtime` converts at the boundary.

## 2. Simulation Model

1. Definitions are immutable C# records describing what can exist: `EquipmentDefinition`, `ContainerDefinition`, `UpgradeDefinition`, `HairZoneDefinition`, `RoomDefinition`, `EconomyDefinition`, `PlayerDefinition`, `LevelDefinition`, gathered in one `GameDefinition`. They are built from configuration assets at startup and from code in tests.
2. Runtime state is a mutable `GameState` holding only what changes during play and what a save needs: hair remaining per zone, container contents, currency, owned equipment, upgrade levels, playtime. Values derived from state (cleanliness, effective stats) are computed, never stored.
3. Systems are the only code that changes `GameState`. Each system validates its input, applies the rule, and publishes events. A rejected action returns a typed result (`PurchaseResult.INSUFFICIENT_FUNDS`) and changes nothing.
4. `GameSession` owns the `GameDefinition`, the `GameState`, the systems and the event bus, and is the one entry point the shell calls. `GameSession.Tick(deltaSeconds)` advances time-based rules.
5. Events (`HairCollected`, `ContainerThresholdReached`, `HairDeposited`, `ItemPurchased`) are plain records on `IGameEvents`. Presentation and HUD subscribe to them; the simulation never waits on a subscriber.
6. Identifiers are strongly typed (`ZoneId`, `RoomId`, `EquipmentId`, `ContainerId`, `UpgradeId`), each a `readonly record struct` around a lowercase kebab-case string, so a zone id can never be passed where an equipment id belongs.
7. Given the same definitions, starting state and sequence of calls, the simulation produces the same state. Tests rely on this, and speed-run validation (Phase 2) relies on it.

## 3. The Unity Shell

1. One composition root per scene, `GameRoot`, builds the `GameDefinition` from the scene's configuration, loads or creates `GameState`, constructs `GameSession` and every platform service, and calls `Tick` from `Update`. Nothing else constructs a system or a service.
2. Shell components translate, they do not decide. The player controller turns input into movement using the effective move speed from the simulation; the collection driver turns a held trigger and a raycast into a `CollectionRequest`; the interaction component turns a key press on a bin into `Deposit()`.
3. Levels are data. A scene holds geometry, a `LevelConfig` asset and `HairZoneAuthoring` components that place zones; `GameRoot` reads them into a `LevelDefinition`. The simulation does not know which scene it runs in.
4. MonoBehaviours hold no gameplay state that a save needs. A scene reload followed by a load from `GameState` restores the game exactly.

## 4. Configuration

1. Every balance value is a field on a ScriptableObject in `game/Assets/Config/`. Gameplay code holds no balance literals.
2. A `BalanceProfile` asset groups one complete set of balance values. The playground and the production house each name their own profile, so tuning one never changes the other.
3. `ConfigValidator` checks every profile and level: unique ids, positive capacities and rates, prerequisites that exist and form no cycle, unlock rules that form no cycle. An EditMode test runs it over every committed asset, so an invalid asset fails the gates.

## 5. The Playground

1. `game/Assets/Scenes/Playground/Playground.unity` is a single rectangular graybox room built from primitives. It is the permanent test bed for every mechanic.
2. A mechanic is done only when it is playable in the playground and covered by a PlayMode test that runs there. Its spec names the playground affordance it adds (a zone layout, a station, a debug command).
3. The playground uses `PlaygroundBalance`, tuned so a full loop (collect, deposit, buy, collect faster) takes 3 to 5 minutes.
4. The developer tools are always available in the playground in the Editor and in development builds.
5. The production house (Phase 3) is a second consumer of the same simulation, configuration types and shell components. It adds geometry, a level definition and a balance profile, never new gameplay code paths.

## 6. Skins

A skin is anything a player sees or hears that the simulation does not need: meshes, materials, lighting, VFX, animation, audio, UI styling.

1. Skins live in `Golden.Presentation` components and in prefabs and assets under `game/Assets/Art/` and `game/Assets/Audio/`.
2. A visual reads simulation state or events through a narrow view interface (`IHairZoneView` reads one zone's remaining fraction). Replacing a primitive placeholder with a final mesh changes a prefab, not a system.
3. Prototype visuals are Unity primitives with flat-color materials until the art track replaces them one model at a time (`docs/specs/22-art-pipeline.md`). An imported model lives in `game/Assets/Art/Models/<Model>/` with its source in `art-source/<model>/`.
4. A `Golden.Presentation` component hides every renderer, particle system, audio source and light it created or owns in `OnDisable`, and restores them in `OnEnable`, so the developer presentation toggle proves the game plays without skins.
