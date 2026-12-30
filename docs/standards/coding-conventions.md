# Coding Conventions

Status: Standard, 2026-12-30. Applies to every C# file in `game/`. Analyzers enforce what they can (`docs/standards/enforcement.md`); fix the code, not the rule.

## 1. Language

1. C# at the version the pinned Unity editor supports. Nullable reference types are enabled in `Golden.Core` and `Golden.Config` (`#nullable enable` through `csc.rsp`).
2. Namespaces match assemblies and folders: `Golden.Core.Hair`, `Golden.Runtime.Player`.
3. One public type per file, named after the file.
4. Types and methods are PascalCase; locals and parameters camelCase; private fields `_camelCase`; constants PascalCase.
5. Enum members are `ALL_CAPS` (`CollectionMode.TARGETED`), matching how they serialize in save files.

## 2. Simulation Code

1. Definitions are `sealed record` types with init-only properties. Runtime state types are `sealed class` with explicit mutation methods used only by systems.
2. Quantities carry their unit in the name: `RatePerSecond`, `RangeMeters`, `RadiusMeters`, `CapacityHair`, `CostCoins`.
3. Hair quantities are `double` hair units. Coins are `decimal` with 0.01 precision. Percentages are fractions from 0 to 1 in code and are formatted as percentages only in UI.
4. Systems return result types for expected failures (`PurchaseResult`, `DepositResult`) and throw only for programming errors (a null definition, an unknown id).
5. No static mutable state. No singletons. Dependencies arrive through constructors.

## 3. Unity Code

1. `MonoBehaviour` fields set in the Inspector are `[SerializeField] private`, never public fields.
2. Components fetch collaborators in `Awake` and subscribe to events in `OnEnable`, unsubscribing in `OnDisable`.
3. No `Find`, `FindObjectOfType` or `SendMessage` in gameplay code. `GameRoot` hands references to the components that need them.
4. No per-frame allocation in `Update` paths: no LINQ, no closures, no string formatting except when the displayed value changes.
5. Input goes through the Input Actions asset `game/Assets/Input/GoldenInput.inputactions` and its generated C# class. No `Input.GetKey`.

## 4. Comments

1. Comments explain why, not what. XML doc comments (`///`) on every public type and member in `Golden.Core`.
2. Comment prose is at most 500 characters.

## 5. Logging

1. Gameplay logs go through `IGameLog` in `Golden.Core`, implemented with `Debug.Log` in the shell. Each line carries a category (`[Collection]`, `[Economy]`, `[Save]`).
2. Systems log each rejected action with its reason and each state change that a save follows.

## 6. Dependencies

1. Unity packages are pinned to exact versions in `Packages/manifest.json`.
2. A package or plugin is added only when it replaces more than a small helper. The spec or leg that adds it names it.

## 7. Content

1. No emojis in code, docs, commit messages or in-game text.
2. Player-facing text lives in UI documents, configuration assets, or `GameText` (`game/Assets/Scripts/Runtime/Text/GameText.cs`), never inline in other code, so localization later replaces one place.
