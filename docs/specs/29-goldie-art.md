# Goldie Art

Status: Approved, 2027-01-01.

Skins the final battle of `docs/specs/27-final-boss.md`: Goldie's barn, her dog bed, Goldie herself with her animation and personality, and the hair and weather she throws at the player. The owner set the bar on 2027-01-01: the barn feels complete, the bed realistic, the animations epic, and the fur and Goldie's actions good, with Goldie given more personality. Art replaces looks only: the arena's colliders, portals, stations, the encounter's rules, timings and poses, and every test of `docs/specs/27-final-boss.md` stay as they are. Goldie's action, position, facing and scale still come from `BossEncounter.Goldie` each frame.

## 1. Dependencies

| Leg | Provides | Used as |
|---|---|---|
| `BOSS-3` to `BOSS-6` | `BossArenaBuilder`, `GoldieView`, `BossPileView`, `HairballView`, `StormCloudView`, `SplatOverlay`, `DogBedStation` | The views and the arena the skins replace |
| `HFX-2` | `HairField`, `HairPileVisual`, `HairShell`, strands | Boss hair as heaps with strands; shell fur on Goldie, her bed and her hairballs |
| `HART-6` | The room kits, `golden_blender.py`, `golden_shapes.py` | The Blender conventions |
| `TART-7` | `FxDot`, `FxRing`, `FxSparkle`, `FxStreak` | Goldie's effects and the storm's lightning |

## 2. Scope

1. The barn: modular Blender walls, gables, roof, trusses, posts, hay, lanterns, bowls and toys, a straw floor and shafts of window light.
2. The dog bed: a Blender bolster bed with a fleece lining.
3. Goldie: a Blender golden retriever in rig parts, her shell fur, her face and her bandana; her procedural animation and effects.
4. The battle's hair: boss piles as hair-field heaps, fur hairballs, a soft storm cloud with lightning and a fur splat.
5. Out of scope: the encounter's rules and values, sounds, and Goldie elsewhere in the house.

## 3. Rules

### 3.1 The Barn

1. `art-source/barn/build.py` builds 17 models into `Assets/Art/Models/<Model>/` and the textures `BarnWood`, `Straw` and `Hay` into `Assets/Art/Textures/Barn/`: the wall bays `BarnWall`, `BarnWallDoorway` and `BarnWallFlap` (50 m / 9 wide, board and batten with girts, a post, a knee brace and nails), `BarnGable`, `BarnRoof`, `BarnTruss`, `BarnPost`, `HayBale`, `HayStack`, `RoundBale`, `StrawTufts`, `BarnLantern`, `FeedBowl`, `WaterBowl`, `GiantTennisBall`, `RopeToy` and `ChewBone`. Textures are box-projected at 2 m (wood, straw) and 1 m (hay) a repeat.
2. `BossArenaSkins.Apply`, run at the end of `BossArenaBuilder.Build`, hides the renderers of the gray-box walls, gables, roof, rafters and flap, which keep their colliders, and tiles nine bays along each wall, each facing inward. The middle bay of the entrance wall is the doorway, with a red sliding barn door parked on its track; the middle bay of the wall opposite is the dog flap; the rest are plain bays. Gables stand on the walls at ±z, a truss every 5 m, a post in each corner, the roof over all.
3. The dog flap is hinged at its top (part `Flap`) and `DogFlapSwing` swings it away from Goldie as she nears it, up to 75° within 3 m times her scale, on a damped spring. Her name is painted above it between two paw prints.
4. The floor is `BarnStrawFloor` (the straw texture tiled at its real size) with 44 patches of loose straw clear of the bed. Four hay stacks fill the corners; round bales, square bales, her bowls, two giant tennis balls, a rope toy and a chew bone stand along the walls, at least 21 m from the center and clear of the entrance and the flap; hay and bowls and balls collide.
5. A shaft of light falls from each gable window to where its spot light lands: additive (`Golden/LightShaft`), brightest at the window, soft at its edges, with motes of dust drifting in it.
6. Light, amending `docs/specs/27-final-boss.md` rule 3.2.3: the gable spots, the fill 12 m up with a 48 m range at intensity 140, warm, and a lantern on every other post (12 in all, clear of the entrance and the flap), each with a warm point light of 8 m and intensity 4. The barn's surfaces reflect no sky: the arena has no probe of its own, and the level's sky turned the straw blue.

### 3.2 The Dog Bed

1. `art-source/dogbed/build.py` builds `DogBed` (8 by 6 m, 1.2 m high) and the textures `Suede`, `Sherpa`, `Quilt` and `Tartan` into `Assets/Art/Textures/DogBed/`: a suede bolster plumped into 22 tufted puffs, its inside and top lined with sherpa, piped seams, a base, a quilted cushion pressed down where she sleeps, a plaid blanket crumpled over one side, and her name embroidered in gold on the front.
2. The bolster's fleece (the last of its slots) grows eight layers of cream shell fur 3.5 cm deep (`BedFleeceShell1` to `8`).
3. The gray-box oval keeps its collider and the bed's station; the model's bolster, cushion and base carry the station's highlight.

### 3.3 Goldie

1. `art-source/goldenretriever/goldie.py` builds `Assets/Art/Characters/Goldie/Goldie.fbx` in the house dog's frame: a golden retriever cut into rig parts, each a direct child of the root named by its place in the rig and with its origin on its joint: `Body`, `Body__Head`, `Body__Head__Jaw` (tongue inside), `EarL`, `EarR`, `EyeL`, `EyeR` (sclera, iris, pupil and two highlights), `LidL`, `LidR`, `BrowL`, `BrowR` under the head; `LegFL`, `LegFR`, `LegBL`, `LegBR`, each with its `Paw`; `Body__Tail` and its `Tip`; and `Body__Collar` with her blue collar, gold tag and a red bandana printed with white paw prints. Feathering tuft cards fringe the chest, belly, legs, ears and tail.
2. `GoldieRig` nests the parts by their paths at runtime and poses 21 joints over their rest rotations; `GoldieView` shows her at the house dog's size (1.4) times her pose scale.
3. Her coat grows eight layers of shell fur (`GoldieFur1` to `8`, 1.6 cm at her normal size, growing with her). The coat's vertex color R is baked occlusion and B a mask that keeps the fur short around her eyes, nose and mouth; lids grow no fur.
4. `GoldieMotion` poses every action: a trot (stroll), a rotary gallop with ears flying and tongue out (run), bounding leaps (bound), a curious head tilt with ears perked and big wags (look), a play bow and three woofs (bark), sitting back to pant (pant), a trembling crouch, a wet-dog shake and a bark (grow), front down and rump up, paws flinging (dig), rearing on her hind legs with her paws churning (roar), a braced stance whose head snaps forward at each launch (hurl), a spin as she shrinks (shrink), rolling belly up with her paws paddling (belly up) and curled on her bed breathing slowly (asleep). Each action blends into the next over 0.3 s.
5. Personality: her eyes follow the player, her head part of the way; she blinks every 1.8 to 4.5 s; her brows rise when curious and knit when angry (grow, roar, hurl). `GoldieFx` throws dust at her paws as she runs and lands, sheds the hair field's fur as she runs and shakes, flings dirt and hair from her digging, rings a shockwave at each bark, at the end of her growth and at her roar, puffs fur as she hurls, and sparkles as she shrinks and rolls over.
6. Over her bed she stands on its cushion, 0.55 of the bed's height, fading out across the bed's edge; the final shot's sleeping Goldie lies in the dog bed model at 0.2 scale.

### 3.4 The Battle's Hair

1. `BossPileView` draws each boss pile as a `HairPileVisual` bound to the boss hair (`BindExternal`): a heap of the hair field with shell fur and, within 14 m, strands the tools pluck, in room `goldies-room`. A clump or mound shows its remaining fraction; a hole shows its hair over its overflow, growing without counting as a refill, inside its dark ring.
2. Hairballs are spheres of her fur (six layers of shell fur, `HairballFur1` to `6`), tumbling and wobbling as they fly, with a golden trail, bursting into nine chunks of fur where they land.
3. The storm cloud is soft: 150 puffs a second of `SoftPuff` in deep purples, 3.5 to 7.5 m across, rising and swirling, over a column at 0.1 opacity; four lightning bolts flicker inside it from its crown toward Goldie, each for 0.06 to 0.16 s every 0.35 to 1.4 s. No light changes.
4. The splat is a wad of fur: `HairTuftCard` fans pointing in from the edges of the view and four `HairWispCard` wisps matted over its middle, over a wash at 0.45 opacity.

## 4. Types

| Type | Assembly | Adds |
|---|---|---|
| `GoldieRig` | `Golden.Presentation` | `Build`, `Joint`, `Apply`, `Frame`, the joint indices, `Complete` |
| `GoldieMotion` | `Golden.Presentation` | `Evaluate`, `LidDegrees`, `Context`, the beat times |
| `GoldieFx` | `Golden.Presentation` | Dust, dirt, shockwaves, fur and sparkles |
| `GoldieView` | `Golden.Presentation` | `Rigged`, internal `ConfigureModel` |
| `DogFlapSwing` | `Golden.Presentation` | `Openness` |
| `HairPileVisual` | `Golden.Presentation` | internal `BindExternal` |
| `HairballView` | `Golden.Presentation` | internal `ConfigureFur` |
| `StormCloudView` | `Golden.Presentation` | `BoltsLit`, internal `ConfigureBolts` |
| `SplatOverlay` | `Golden.Presentation` | internal `ConfigureFur` |
| `BossArenaSkins`, `GoldieSkin`, `FurStack` | `Golden.Editor` | The skins, Goldie's dressing and shell fur on ordinary renderers |

`Golden/HairShell` gains `_ShellLayer` (a material's layer when a renderer stacks one shell material per layer after its own), `_UseVertexOcclusion` and `_UseVertexMask`.

## 5. Tests

| Tier | Class | Cases |
|---|---|---|
| Functional (PlayMode) | `BossBattleTests` | The battle cases of `docs/specs/27-final-boss.md` section 8 over the skinned arena |
| Functional (PlayMode) | `GoldieArtTests` | Goldie is rigged with every joint; the arena's gray-box walls draw nothing and its bays, gables and trusses do; the dog bed model draws with fleece; boss piles draw as heaps; the storm lights bolts |
| Functional (PlayMode) | `HouseLightTests` | 234 lights: the 222 of `BOSS-6` and the 12 lanterns |

## 6. Legs

### GART-1: Goldie's barn, bed and Goldie

1. Requires: `BOSS-6`, `HFX-2`.
2. Build: section 3.
3. Tests: section 5.
4. Done when: `node scripts/unity.mjs verify` passes and both scenes are rebuilt.
5. Playground check: F1, `Go to Goldie's room`, and walk the barn; `Fight from Phase 1` and watch her gallop and shed; `Fight from Phase 2` for her shake and her dig; `Fight from Phase 3` for the rage, the storm and the hairballs; `Win phase` to see her roll over on her bed.

## Appendix: Implementation Progress

1. 2027-01-01, GART-1: the barn, the bed and Goldie as above. Shapes rotated after creation turned about the world origin, so every part now takes its rotation in the shape helpers; the gable's backing first lay on the floor, converted to Blender twice. The straw showed blue until the barn's surfaces stopped reflecting the level's sky. Goldie's lids first grew fur, because the skin step read the parts' names before the rig renamed them.
