# <Spec Title>

Status: Draft, <YYYY-MM-DD>.

<One paragraph: what this spec builds.>

## 1. Dependencies

| Leg | Provides | Used as |
|---|---|---|
| `<PREFIX>-<n>` | `<Type or member>` | `<Exact signature used here>` |

## 2. Scope

1. <What this spec builds.>
2. Out of scope: <what other specs build>.

## 3. Rules

<The system's behavior as numbered rules. Flows as numbered steps. Player-facing text in code spans.>

## 4. Types

<Every type this spec adds, with its file path in `game/Assets/` and its exact members.>

```csharp
// Scripts/Core/<Area>/<Type>.cs
```

## 5. Configuration

| Asset | Field | Type | Playground value |
|---|---|---|---|
| `<Asset>` | `<field>` | `<type>` | <value and unit> |

## 6. Unity Components

| Component | Assembly | File | Does |
|---|---|---|---|
| `<Component>` | `Golden.Runtime` | `Scripts/Runtime/<Area>/<Component>.cs` | <Exactly what it reads and writes> |

## 7. Playground

<What this spec adds to `Playground.unity` and the developer tools.>

## 8. Tests

| Tier | Class | Cases |
|---|---|---|
| Unit (EditMode) | `<Subject>Tests` | <Each case as a rule> |

## 9. Legs

### <PREFIX>-1: <Title>

1. Requires: <legs>.
2. Build: <files and contents, by section>.
3. Tests: <classes and cases>.
4. Done when: <gates and results>.
5. Playground check: <steps, or None.>

## Appendix: Implementation Progress

None yet.
