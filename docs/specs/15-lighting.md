# Lighting

Status: Approved, 2026-12-30.

Builds the playground's fixed lighting: a sun pinned in the sky that shines through windows, casting shadows across the floors, furniture and hair, and indoor lights of four kinds: recessed ceiling downlights, a ceiling fan with a light kit, a chandelier and lamps. Every light is set when the scene loads and never changes; nothing turns a light on or off. The room shell now casts shadows, so daylight enters only through the windows.

## 1. Dependencies

| Leg | Provides | Used as |
|---|---|---|
| `FND-4` | `PlaygroundBuilder.Rebuild()`, the `Room` object, its `Directional Light`, `Wall.mat`, the `Shell` helper that turns shadow casting off | Replaced by rule 3.1 |
| `DOOR-2` | The north room and the split north wall | Window walls |
| `FURN-1` | The couch at (-6, 0, 23.95) and the dresser at (9.75, 0, 19) | Lamp placement |

## 2. Scope

1. `LIGHT-1`: the sun, the sky, the windows, shadow-casting walls and the render settings.
2. `LIGHT-2`: the indoor lights and their fixtures.
3. Out of scope: switches, time of day, baked lightmaps, final art (`52-presentation-polish.md`, Phase 6).

## 3. Rules

### 3.1 Sun and Sky

1. The `Directional Light` is renamed `Sun`, rotation (32, 135, 0): the sun stands in the north-west, 32 degrees above the horizon, so its light falls south-east through the west and north windows. Color `#FFF1D6`, intensity 2.2, soft shadows, shadow strength 1.
2. The skybox is `Sky.mat`, URP `Skybox/Procedural`, sun disc high quality, sun size 0.04, atmosphere thickness 0.9, exposure 1.2, with `RenderSettings.sun` set to `Sun`.
3. Ambient light is a gradient: sky `#5A6E85`, equator `#4A4740`, ground `#2B2620`, so rooms without direct light are dim but readable. Reflections come from the skybox.
4. Every wall, lintel and ceiling of both rooms casts shadows (`ShadowCastingMode.On`); the `Shell` helper no longer turns them off.

### 3.2 Windows

1. A window is a rectangular opening through a wall with a frame and a pane. Walls with windows are built as boxes that cover the wall except its openings.
2. The pane is a 0.01 m box in `Glass.mat` (URP Lit, transparent, `#DDEEFF` at alpha 0.12, smoothness 0.95) that casts no shadow and has no collider on the player's path: the opening keeps a `BoxCollider` on layer `Environment` so nothing walks through it, while light passes.
3. The frame is four 0.06 m bars around the opening and one center mullion, in `Frame.mat` (`#ECECEC`), casting shadows.

| Window | Wall | Center (x, y, z) | Width by height |
|---|---|---|---|
| `WindowWestSouth` | `WallWest` | (-15.25, 1.75, -4) | 2.0 by 1.6 |
| `WindowWestNorth` | `WallWest` | (-15.25, 1.75, 4) | 2.0 by 1.6 |
| `WindowNorthWest` | `NorthWallNorth` | (-5, 1.75, 24.75) | 2.4 by 1.6 |
| `WindowNorthEast` | `NorthWallNorth` | (5, 1.75, 24.75) | 2.4 by 1.6 |
| `WindowNorthRoomWest` | `NorthWallWest` | (-10.25, 1.75, 17.5) | 2.0 by 1.6 |

### 3.3 Indoor Lights

All are realtime `Light`s set at build time, warm white `#FFD9A8` unless stated, never changed at runtime. Each fixture's lit part uses `Emissive.mat` (URP Lit, emission `#FFE2B8` at intensity 2), so the fixture glows.

| Kind | Object | Position | Light | Shadows |
|---|---|---|---|---|
| Recessed downlights | `Downlight01` to `Downlight06` | Main room ceiling at y 3.98, x in {-8, 0, 8}, z in {-5, 5} | Spot, angle 100, inner 60, range 6, intensity 4 | None |
| Ceiling fan | `CeilingFan` | (0, 3.55, 0): a 0.12 m motor housing, four 0.6 by 0.02 by 0.12 blades, a 0.2 m light bowl | Point, range 9, intensity 3 | Soft |
| Chandelier | `Chandelier` | (0, 3.2, 17.5): a 0.6 m ring, six 0.05 m bulbs on short arms, a 0.8 m rod to the ceiling | Point, range 10, intensity 3.5 | Soft |
| Floor lamp | `FloorLamp` | (-3.7, 0, 23.9): a 1.5 m pole, a 0.35 m shade | Point at y 1.4, range 4, intensity 1.6 | None |
| Table lamp | `TableLamp` | On the dresser at (9.75, 1.0, 19): a 0.3 m base, a 0.25 m shade | Point at y 1.35, range 3.5, intensity 1.2 | None |

1. The fan's blades do not turn; nothing in the lighting moves.
2. No component switches, dims or animates a light.

### 3.4 Render Settings

1. `PC_Renderer` uses Forward+, so every indoor light reaches every surface.
2. `PC_RPAsset`: main light shadows on, resolution 4096, shadow distance 40 m, four cascades, soft shadows high; additional lights per pixel with shadows on, shadow atlas 4096; HDR on.
3. A global `Volume` in the scene, `PlaygroundVolume.asset`: ACES tonemapping, bloom threshold 1.1 intensity 0.4, and color adjustments post-exposure 0.2.

## 4. Types

No runtime types. `PlaygroundBuilder` gains the private steps `BuildSun`, `BuildWindows` and `BuildLights`.

## 5. Configuration

Section 3 holds every value. Materials live in `Assets/Art/Placeholder/`: `Sky.mat`, `Glass.mat`, `Frame.mat`, `Emissive.mat`.

## 6. Unity Components

None beyond Unity's `Light` and `Volume`.

## 7. Playground

`LIGHT-1` and `LIGHT-2` change `PlaygroundBuilder.Rebuild()` as section 3 states: a root `Lighting` holds `Sun`, `Volume` and the indoor lights; the windows sit in their walls under `Room`.

## 8. Tests

| Tier | Class | Cases |
|---|---|---|
| Functional (PlayMode) | `LightingTests` | `Sun` has the rotation, color, intensity and soft shadows of rule 3.1.1 and is `RenderSettings.sun`; every wall and ceiling casts shadows; a ray from inside along the sun's reverse direction through each window center reaches the sky, and one through a wall beside it hits the wall; each window opening blocks a walking player; the five indoor kinds exist with their light types, ranges and shadow settings; every light's enabled state, intensity and color are unchanged after 3 s of play; `Lighting/Volume` is a global `Volume` using `PlaygroundVolume` and the player camera renders post-processing |

## 9. Legs

### LIGHT-1: Sun and windows

1. Requires: DOOR-2.
2. Build: rules 3.1, 3.2 and 3.4.
3. Tests: the sun, shadow, window and render cases of `LightingTests`.
4. Done when: `node scripts/unity.mjs verify` passes.
5. Playground check: Sunlight falls through the west windows of the main room and the north windows of the north room in bright patches with window-frame shadows.

### LIGHT-2: Indoor lights

1. Requires: LIGHT-1, FURN-1.
2. Build: rule 3.3.
3. Tests: the indoor and fixed-light cases of `LightingTests`.
4. Done when: `node scripts/unity.mjs verify` passes.
5. Playground check: Downlights pool on the main floor, the fan's light casts soft shadows of the piles, the chandelier lights the north room, and the lamps glow beside the couch and on the dresser.

## Appendix: Implementation Progress

1. 2026-12-30, LIGHT-1, LIGHT-2: LIGHT-1: the root `Lighting` with `Sun` (32, 135, 0), `Sky.mat`, the trilight ambient and skybox reflections; walls and ceilings cast shadows; `WallWest`, `NorthWallNorth` and `NorthWallWest` rebuilt as pieces around five windows, each with an `Environment` opening collider, a `Glass.mat` pane that casts no shadow, and `Frame.mat` bars and mullion; `PC_RPAsset` shadow maps 4096 and shadow distance 40 m. LIGHT-2: six downlights, the ceiling fan light, the chandelier, the floor lamp and the table lamp, with `Emissive.mat` glow parts. Rule 3.4.3, the post-processing `Volume`, is not built: it needs URP references on `Golden.Editor.asmdef`, which wait on the owner. `LightingTests` and the revised `PlaygroundSceneTests` pass; EditMode 381 of 381, PlayMode 191 of 191 in the Editor.
2. 2026-12-30, LIGHT-1: Rule 3.4.3. `Golden.Editor.asmdef` references `Unity.RenderPipelines.Core.Runtime` and `Unity.RenderPipelines.Universal.Runtime`, with the owner's approval. `PlaygroundBuilder` builds `Lighting/Volume`, a global `Volume` using `Assets/Settings/PlaygroundVolume.asset` (ACES tonemapping, bloom threshold 1.1 intensity 0.4, post-exposure 0.2), and turns on post-processing for the camera in `Player.prefab`. `LightingTests` checks both. Batch verify: EditMode 381 of 381, coverage lowest 100%, PlayMode 192 of 192, build passes.
