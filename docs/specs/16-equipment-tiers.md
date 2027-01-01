# Equipment Tiers

Status: Draft, 2026-12-31.

Builds the full utensil line, the bag line and the three level upgrades of the owner's `docs/upgrade-spec.md`, on the click and hold primitives of `docs/specs/05-collection-and-equipment.md` and the market of `docs/specs/08-pantry-and-upgrades.md`. Utensils form one line the player climbs and never steps back down: each one bought retires the one before. Each utensil collects three times the one before it. The first three are clicked; from the hand vacuum on they are held; the particle obliterator and the pocket black holes send hair straight to the deposit bin as coins; the pocket black holes are thrown. Models are primitive placeholders with real motion and physics (sweeps, a hanging hose, suction streams, sparks, vortices, thrown bodies); Blender replaces their looks later.

## 1. Dependencies

| Leg | Provides | Used as |
|---|---|---|
| `COL-1` | `EquipmentDefinition(Id, DisplayName, Description, Tier, Targeting, Activation, BaseAmountPerUse, BaseRatePerSecond, BaseRangeMeters, BaseRadiusMeters, CooldownSeconds, ClearsZone)`, `Targeting { TARGETED, AREA }`, `Activation { CLICK, HOLD }`, `Loadout` (`Grant`, `Equip`, `Owns`, `OwnedInTierOrder`, `EquippedChanged`), `LoadoutState`, `EquipmentConfig`, `ConfigValidator` | Extended |
| `COL-2` | `CollectionSystem(GameState, HairWorld, ContainerSystem, Loadout, StatSheet, IGameEvents, Func<bool>)`, `Collect(in CollectionRequest)`, `EffectiveRatePerSecond`, `EffectiveRangeMeters`, `EffectiveRadiusMeters`, `LastTouchedZones`, `IsCollecting`, events `ToolActivated`, `ToolUsed`, `CollectingChanged` | Extended |
| `COL-3` | `CollectionDriver` (`Update`, `Send`, `EndHold`), `EquipmentSwitcher` | Extended for throwing |
| `COL-4` | `HeldToolView` (`ModelTip`, `ShownKind`, `Model` root, `_renderers`), `ToolVisualCatalog`, `ToolModelKind`, `PrimitiveFactory.Create(PrimitiveType, string, Transform, Material?, bool)`, `PrimitiveFactory.Empty(string, Transform, Vector3)` | Rig hook |
| `HAIR-1` | `HairWorld.ZonesIntersecting(Vector3, double, List<ZoneId>)`, `Remaining(ZoneId)`, `Remove(ZoneId, double)`, `HairZoneDefinition.Center` | Black holes |
| `CTR-1` | `ContainerConfig`, `ContainerSystem.Replace(ContainerId)` | Bags |
| `ECO-1` | `EconomySystem` (`Deposit`, `BalanceCoins`), `WalletState.CarryHair`, `EconomyDefinition.HairPerCoin`, `HairDeposited`, `BalanceChanged`, `LifetimeStats` | Banking |
| `UPG-2` | `EquipmentOffer`, `ContainerOffer`, `StatUpgradeOffer`, `MarketOfferConfig`, `EquipmentOfferConfig`, `ContainerOfferConfig`, `StatUpgradeOfferConfig` | Offers |
| `UPG-4` | `DevOnly`, `GameDefinition.DevMarketPriceCoins` | Development prices |
| `HOUSE-19` | `HouseBalance.asset`, the house's pantry and bin | House market |

## 2. Scope

1. `TOOL-1`: the simulation: one-way utensil progression, banked collection, thrown tools and `BlackHoleSystem`, their validation and config fields.
2. `TOOL-2`: the catalog: seven new utensil assets, the bag line, the three level upgrades, the house market and the playground offers.
3. `TOOL-3`: the rig hook in `HeldToolView`, the suction stream, and the broom with dustpan, the hand vacuum and the shop vacuum with its hose.
4. `TOOL-4`: the three suction cannons: `Experiment G1` with sparks, `Furiminator` with a vortex, `Particle Obliterator` with a larger vortex that dissolves the hair.
5. `TOOL-5`: the pocket black holes: the throw with physics, the held launcher and the black holes in the world.
6. Out of scope: Blender models and materials (`docs/specs/25-art-pipeline.md`), sounds for the new tools (`docs/specs/12-audio-feedback.md` keeps its generic cues), the balance simulator (`22-balance-simulator.md`), hair outside the Great Room.

## 3. Rules

### 3.1 The Utensil Line

1. The utensils, in tier order: `Tweezers` (1), `Lint Roller` (2), `Broom` (3), `Hand Vacuum` (4), `Shop Vacuum` (5), `Experiment G1` (6), `Furiminator` (7), `Particle Obliterator` (8), `Pocket Black Holes` (9). `Mjolnir` (`docs/specs/05-collection-and-equipment.md` rule 3.7) is tier 10 and outside the line.
2. Each utensil collects three times the one before it: 2, 6 and 18 hair per click for the first three; 36, 108, 324, 972 and 2916 hair per 0.25 s for the five held suction utensils (144, 432, 1296, 3888 and 11664 hair per second); and each pocket black hole 3 times the particle obliterator, 34992 hair per second.
3. `Loadout.Upgrade(id)` grants the tool as `Grant` does, then removes from owned every other tool that is not zone-clearing, so after an upgrade the player owns the new utensil and any zone-clearing development tool, and nothing else. It throws `KeyNotFoundException` for an unknown id and `InvalidOperationException` for a zone-clearing tool. `Grant` is unchanged.
4. `EquipmentOffer` gains `Retires`. A retiring offer's `Apply` calls `Upgrade`; one that does not calls `Grant`. Every utensil offer retires; `BuyMjolnir` does not.
5. Each utensil offer requires the offer of the utensil before it at level 1; the lint roller's offer has no prerequisite. A bought utensil offer stays at level 1 and its row reads `Owned`, so a retired utensil can never be bought back.
6. `CanApply` of a retiring offer refuses with `ALREADY_OWNED` when the loadout owns the tool, and with `HAS_BETTER_TOOL`, appended to `OfferRefusal`, when an owned tool that is not zone-clearing has a higher tier than the offered tool. `GameText.Refusal(HAS_BETTER_TOOL)` is `You already have a better utensil.`

### 3.2 Banked Collection

1. `EquipmentDefinition.BanksHair` marks a tool whose collected hair goes straight to the wallet: the particle obliterator and the pocket black holes.
2. A banking tool evaluates rule 3.3 of spec 05 with its container steps replaced: the container is neither checked nor filled, so `CONTAINER_FULL` never happens; actual hair is `min(requested, available)`; the removed hair is passed to `EconomySystem.Bank(hair)`.
3. `EconomySystem.Bank(double hair)` pays as `Deposit` does, with the carry, for the given hair instead of the container's: it raises `Lifetime.HairDeposited` and `CoinsEarned` (not `Deposits`), and publishes `HairBanked(hair, earned, balance)` and `BalanceChanged`. It throws `ArgumentOutOfRangeException` for a negative or non-finite amount and does nothing for 0. It does not publish `HairDeposited`.
4. `Lifetime.HairCollected` rises by every banked amount, as for bagged hair.
5. The `CollectionSystem` constructor takes the `EconomySystem` as an optional last argument; a banking tool used with none throws `InvalidOperationException`. `GameSession` passes its economy.

### 3.3 Thrown Tools

1. `Activation.THROW` is a third activation. A thrown tool is `AREA`; its `BaseRangeMeters` is the farthest throw, its `BaseRadiusMeters` each body's pull radius, its `BaseRatePerSecond` each body's rate, its `CooldownSeconds` the time between throws, `MaxActive` the most bodies alive at once and `LifetimeSeconds` each body's life after it lands. A thrown tool banks.
2. `CollectionSystem.Collect` throws `ArgumentException` for any request while a thrown tool is equipped; the driver sends throws to `BlackHoleSystem`.
3. `BlackHoleSystem.TryThrow(Vector3 origin, out int id)` returns, in order: `PAUSED` when paused; `COOLING_DOWN` while its cooldown runs; `LIMIT_REACHED` when `MaxActive` bodies are flying or active; `NOT_A_THROWER` when the equipped tool is not thrown. Otherwise it adds a body in `FLYING` at `origin`, starts the cooldown, publishes `ToolActivated` and `BlackHoleThrown(id)`, and returns `THROWN` with the body's id.
4. `MoveFlying(id, position)` moves a flying body. `Land(id, position)` moves it there and makes it `ACTIVE` with its full life, publishing `BlackHoleLanded(id, position)`. Both ignore an id that is not flying. A body still flying 3 s after its throw lands where it is.
5. `Tick(dt)`, when not paused: lowers the cooldown; ages flying bodies (rule 4); for each active body, pulls `EffectiveRate x dt` from the zones intersecting its pull radius, split by remaining hair as rule 3.3.8 of spec 05, banks the total, adds it to `Lifetime.HairCollected`, and records the zones it touched; lowers its life, and at 0 removes it and publishes `BlackHoleCollapsed(id)`.
6. Effective values read the stat sheet as spec 05 rule 3.2: rate through `COLLECTION_RATE`, throw range through `COLLECTION_RANGE`, pull radius through `COLLECTION_RADIUS`. They are the equipped thrower's values at the time of the call; bodies keep working after the tool changes.
7. `Bodies` lists every body with its id, state, position, age, life remaining and the zones it touched last tick. Bodies are not saved; a new session starts with none.

### 3.4 Bags and Level Upgrades

1. The bags, in order: `Phanny Pack` 100 hair (the starting bag, asset `SmallBag`, id `small-bag`), `Backpack` 500 hair (asset `LaundrySack`, id `laundry-sack`), `Portable Bin` 2500 hair (asset `PortableBin`, id `portable-bin`), `Wheelie Bin` 12500 hair (asset `WheelieBin`, id `wheelie-bin`), `Pocket Dimension` 62500 hair (asset `PocketDimension`, id `pocket-dimension`). Each bag holds five times the one before; the last two serve Experiment G1 and the Furiminator, which fill the Portable Bin in seconds. Bags change nothing but capacity and are not shown.
2. Three level upgrades of five levels each, every level +10% of its stat: `Movement Speed` (`MOVE_SPEED`), `Collection Volume` (`COLLECTION_RATE`: hair per click and per second, and each black hole's rate) and `Collection Range` (`COLLECTION_RANGE`: reach, and the black holes' throw).
3. House production prices, in coins, placeholders until the balance simulator tunes them, recorded also in `docs/production-prices.md`. While the house is tested, `EquipmentTierAssets.TestPrices` is true and every level of every house offer costs 1 coin; the levels and prerequisites are unchanged.

| Offer | Category | Order | Requires | Costs |
|---|---|---|---|---|
| `Lint Roller` | Utensils | 1 | | 15 |
| `Broom` | Utensils | 2 | Lint Roller | 60 |
| `Hand Vacuum` | Utensils | 3 | Broom | 250 |
| `Shop Vacuum` | Utensils | 4 | Hand Vacuum | 900 |
| `Experiment G1` | Utensils | 5 | Shop Vacuum | 3000 |
| `Furiminator` | Utensils | 6 | Experiment G1 | 9000 |
| `Particle Obliterator` | Utensils | 7 | Furiminator | 30000 |
| `Pocket Black Holes` | Utensils | 8 | Particle Obliterator | 150000 |
| `Backpack` | Bags | 10 | | 40 |
| `Portable Bin` | Bags | 11 | Backpack | 300 |
| `Wheelie Bin` | Bags | 12 | Portable Bin | 1200 |
| `Pocket Dimension` | Bags | 13 | Wheelie Bin | 5000 |
| `Movement Speed` | Upgrades | 20 | | 20, 50, 120, 300, 700 |
| `Collection Volume` | Upgrades | 21 | | 20, 50, 120, 300, 700 |
| `Collection Range` | Upgrades | 22 | | 20, 50, 120, 300, 700 |

4. The playground market keeps its five offers of spec 08 section 5 and adds the six utensils after the lint roller, the portable bin, the wheelie bin and the pocket dimension, each 1 coin per level, with the same prerequisites.

### 3.5 Presentation

1. `HeldToolView` builds one `ToolRig` per rig kind under `Model`, shows the equipped kind's rig and hides the others, and forwards to the shown rig: `ToolActivated` to `Activated()`, `ToolUsed` to `Used(collected)`, `HairDeposited` and `HairBanked` to `Emptied()`, and each frame `Tick(dt, frame)` with whether the tool is collecting and the tops (center plus 0.3 m in y) of the zones touched last. `ModelTip` is the rig's `Tip`. A rig builds every part in `Build`, from primitives without colliders, on the view's layer, casting no shadows, adding each renderer to the view's list.
2. Materials are runtime copies of the view's `toolMaterial` with base color, metallic, smoothness and emission set by the rig, and of the hair material for hair particles. Rigs destroy the copies they make.
3. `SuctionStream` (Presentation) is a pooled particle stream used by every suction rig: while the tool collects, hair particles (mesh cubes 0.012 m in the hair material) emit at each touched zone top and are drawn to the tip by a `ParticleSystemForceField` at the tip with a gravity strength and a rotation (vortex) strength set by the rig; particles that reach within 0.08 m of the tip die. Emission per second, gravity and vortex rise with the tool's tier.
4. Broom: a hand broom in the right hand and a dustpan in the left. A click sweeps: the broom yaws 35 degrees across and pitches 20 degrees down toward the pan over 0.12 s and returns over 0.16 s; the strands of spec 05 rule 3.6.4 fly to the pan's lip (`Tip`). The pan's tray fills with a golden mound that grows with each use and empties on `Emptied()`.
5. Hand vacuum: a compact body with a clear dust cup, a handle and a nozzle. While collecting, the stream flows into the nozzle, the body jitters by up to 0.004 m and the dust cup's golden fill rises; `Emptied()` clears it.
6. Shop vacuum: only a handle and the hose. The hose is a chain of 16 segments simulated each frame by Verlet integration with gravity, a fixed length per segment and the first point pinned at the handle's rear; its last point is pulled toward a point 1.2 m behind and below the camera, so the hose sags and swings out of view as the player turns. While collecting, the stream flows into the nozzle and the hose shudders.
7. Suction cannons share `SuctionCannonRig` with a profile per kind:
   1. `Experiment G1`: a bulky hand cannon of mismatched parts, exposed coils and a glass chamber; strong suction (gravity 3 times the shop vacuum's) with a jerking recoil; while collecting, a burst of 6 to 12 orange sparks with gravity and bounce flies from the coils every 0.4 to 1.2 s.
   2. `Furiminator`: a sleek, finished cannon with fins, a glowing ring and blinking indicator lights; a vortex: the stream spirals around the barrel's axis before entering, and a translucent spinning funnel shows in front of the muzzle while collecting.
   3. `Particle Obliterator`: a heavy cannon with a large muzzle, cooling vents and a dark core; a wider, faster vortex funnel; hair particles shrink to nothing before reaching the muzzle and a pulse of light runs along the barrel each 0.25 s while collecting, so hair visibly vanishes into coins.
8. Pocket black holes: the held launcher is a gauntlet-like palm emitter showing a small dark sphere when a throw is ready. A click throws (rule 3.6).
9. The rigs expose for tests: `IsMoving` (a click motion or recoil is running), `Fill` (0 to 1, broom pan and hand vacuum cup), and per suction rig the stream's live particle count.

### 3.6 The Throw

1. `BlackHoleLauncher` (Runtime, on the player) handles a thrown tool: on `UsePrimary` pressed, with no UI owner and not paused, it calls `TryThrow` at the camera position plus 0.5 m forward and, on `THROWN`, spawns a body: a sphere 0.25 m across with a `Rigidbody` (mass 0.5 kg, gravity on, continuous collision) and a `SphereCollider` on the built-in `Ignore Raycast` layer (2), so focus and collection rays pass through it, with `Physics.IgnoreCollision` against every collider of the player. Its launch velocity is the camera's forward tilted up 15 degrees at the speed that lands it at the effective throw range on flat ground at camera height.
2. Each physics step the launcher reports the body's position with `MoveFlying`. The body lands with `Land` at its position on its first collision, or where it is once it has traveled the effective throw range horizontally; it then becomes kinematic and hovers 0.6 m above the point it hit, rising over 0.3 s.
3. On `BlackHoleCollapsed` the launcher destroys the body. A body is destroyed with its scene.
4. `BlackHoleView` (Presentation) draws every body of `Bodies`: a black sphere with a bright rim (a slightly larger back-faced emissive shell), an accretion ring of particles orbiting it, and while active a stream of golden hair particles spiraling in from the tops of the zones it touched; it grows from 0.25 to 0.7 m over 0.3 s on landing and shrinks to nothing over 0.4 s on collapse.

## 4. Types

### 4.1 TOOL-1, Golden.Core

```csharp
// Scripts/Core/Equipment/Activation.cs: appends THROW
public enum Activation { CLICK, HOLD, THROW }

// Scripts/Core/Equipment/EquipmentDefinition.cs: appends
//   bool BanksHair = false, int MaxActive = 0, double LifetimeSeconds = 0
public sealed record EquipmentDefinition(
    EquipmentId Id, string DisplayName, string Description, int Tier,
    Targeting Targeting, Activation Activation,
    double BaseAmountPerUse, double BaseRatePerSecond,
    double BaseRangeMeters, double BaseRadiusMeters, double CooldownSeconds,
    bool ClearsZone = false, bool BanksHair = false, int MaxActive = 0, double LifetimeSeconds = 0);

// Scripts/Core/Equipment/Loadout.cs: adds
public void Upgrade(EquipmentId id);                                   // rule 3.1.3

// Scripts/Core/Economy/EconomySystem.cs: adds
public decimal Bank(double hair);                                       // rule 3.2.3, returns coins earned
// Scripts/Core/Economy/HairBanked.cs
public sealed record HairBanked(double Hair, decimal EarnedCoins, decimal BalanceCoins);

// Scripts/Core/Collection/CollectionSystem.cs: constructor appends EconomySystem? bank = null (rule 3.2.5)

// Scripts/Core/Collection/BlackHoleState.cs, ThrowOutcome.cs, BlackHole.cs
public enum BlackHoleState { FLYING, ACTIVE }
public enum ThrowOutcome { THROWN, PAUSED, COOLING_DOWN, LIMIT_REACHED, NOT_A_THROWER }
public sealed class BlackHole
{
    public int Id { get; }
    public BlackHoleState State { get; }
    public Vector3 Position { get; }
    public double AgeSeconds { get; }
    public double LifeRemainingSeconds { get; }
    public IReadOnlyList<ZoneId> TouchedZones { get; }
}

// Scripts/Core/Collection/BlackHoleThrown.cs, BlackHoleLanded.cs, BlackHoleCollapsed.cs
public sealed record BlackHoleThrown(int Id);
public sealed record BlackHoleLanded(int Id, Vector3 Position);
public sealed record BlackHoleCollapsed(int Id);

// Scripts/Core/Collection/BlackHoleSystem.cs
public sealed class BlackHoleSystem
{
    public const double MaxFlightSeconds = 3.0;
    public BlackHoleSystem(GameState state, HairWorld hair, Loadout loadout, StatSheet stats, EconomySystem economy, IGameEvents events, Func<bool> isPaused);
    public IReadOnlyList<BlackHole> Bodies { get; }
    public int ActiveCount { get; }                      // flying plus active
    public double CooldownRemainingSeconds { get; }
    public double EffectiveRatePerSecond { get; }
    public double EffectiveRangeMeters { get; }
    public double EffectiveRadiusMeters { get; }
    public ThrowOutcome TryThrow(Vector3 origin, out int id);
    public void MoveFlying(int id, Vector3 position);
    public void Land(int id, Vector3 position);
    public void Tick(double deltaSeconds);
}
```

| Type | Change |
|---|---|
| `GameSession` | Adds `public BlackHoleSystem BlackHoles`, built after `Collection`; passes `Economy` to `CollectionSystem`; `Tick` calls `BlackHoles.Tick` after `Collection.Tick` |
| `EquipmentOffer` | Constructor appends `bool retires = false`; adds `public bool Retires { get; }` (rules 3.1.4 and 3.1.6) |
| `OfferRefusal` | Appends `HAS_BETTER_TOOL` |
| `ConfigValidator` | Tier 1 to 10; `THROW` needs `AREA`, rate, range, radius and cooldown above 0, `MaxActive` from 1 to 20, `LifetimeSeconds` above 0 and `BanksHair` on (`needs ...`); `MaxActive` and `LifetimeSeconds` must be 0 for other tools; a zone-clearing tool may not bank; a retiring offer must name a tool that is not zone-clearing |
| `TestDefinitions` | `Broom()`, `HandVacuum()`, `ShopVacuum()`, `ExperimentG1()`, `Furiminator()`, `ParticleObliterator()`, `PocketBlackHoles()` with the values of section 5; `TierGame()` holds the nine utensils and `Mjolnir`, with `BuyMjolnir` and a retiring offer per utensil after tweezers, each requiring the one before |

### 4.2 TOOL-1, Golden.Config

`EquipmentConfig` appends `[SerializeField] private bool banksHair; [SerializeField] private int maxActive; [SerializeField] private float lifetime;`. `EquipmentOfferConfig` appends `[SerializeField] private bool retires;`.

### 4.3 TOOL-3, Golden.Presentation

```csharp
// Scripts/Presentation/Equipment/ToolModelKind.cs: appends
//   BROOM, HAND_VACUUM, SHOP_VACUUM, EXPERIMENT_G1, FURIMINATOR, PARTICLE_OBLITERATOR, POCKET_BLACK_HOLES

// Scripts/Presentation/Equipment/ToolRigFrame.cs
public readonly struct ToolRigFrame
{
    public ToolRigFrame(bool collecting, IReadOnlyList<Vector3> sources, Transform? viewCamera);
    public bool Collecting { get; }
    public IReadOnlyList<Vector3> Sources { get; }      // touched zone tops, world space
    public Transform? ViewCamera { get; }
}

// Scripts/Presentation/Equipment/ToolRig.cs
public abstract class ToolRig
{
    public abstract ToolModelKind Kind { get; }
    public Transform? Root { get; protected set; }
    public Transform? Tip { get; protected set; }
    public virtual bool IsMoving => false;
    public virtual float Fill => 0f;
    public virtual int StreamParticleCount => 0;
    public abstract void Build(Transform model, ToolRigMaterials materials, List<Renderer> renderers);
    public virtual void Activated() { }
    public virtual void Used(double collected) { }
    public virtual void Emptied() { }
    public virtual void Tick(float deltaSeconds, in ToolRigFrame frame) { }
    public virtual void ResetMotion() { }
    public virtual void Dispose() { }
}

// Scripts/Presentation/Equipment/ToolRigMaterials.cs
public sealed class ToolRigMaterials
{
    public ToolRigMaterials(Material? tool, Material? hair, int layer);
    public Material? Tool { get; }
    public Material? Hair { get; }
    public int Layer { get; }
    public Material Tinted(Color color, float metallic, float smoothness, Color? emission = null);   // a runtime copy the caller owns
}

// Scripts/Presentation/Equipment/ToolRigs.cs
public static class ToolRigs
{
    public static IReadOnlyList<ToolRig> CreateAll();    // one of each rig kind
}

// Scripts/Presentation/Equipment/SuctionStream.cs
public sealed class SuctionStream
{
    public SuctionStream(Transform parent, Material? hair, int layer, float emissionPerSecond, float gravity, float vortex, bool shrinkOnArrival);
    public int ParticleCount { get; }
    public void Tick(float deltaSeconds, bool collecting, IReadOnlyList<Vector3> sources, Transform tip);
    public void Clear();
    public void Dispose();
}

// Rigs: BroomRig, HandVacuumRig, ShopVacuumRig (TOOL-3); SuctionCannonRig(ToolModelKind kind) for the three cannons (TOOL-4); BlackHoleLauncherRig (TOOL-5)

// HeldToolView adds
public ToolRig? ShownRig { get; }
public IReadOnlyList<ToolRig> Rigs { get; }
```

### 4.4 TOOL-5

```csharp
// Scripts/Runtime/Collection/BlackHoleLauncher.cs, namespace Golden.Runtime.Collection
public sealed class BlackHoleLauncher : MonoBehaviour, IGameRootConsumer
{
    [SerializeField] private PlayerInputReader? input;
    [SerializeField] private PlayerLook? look;
    public int LiveBodies { get; }
    public ThrowOutcome LastOutcome { get; }
}

// Scripts/Presentation/Equipment/BlackHoleView.cs
public sealed class BlackHoleView : MonoBehaviour, IGameRootConsumer
{
    [SerializeField] private Material? toolMaterial;
    [SerializeField] private Material? hairMaterial;
    public int DrawnBodies { get; }
}
```

`CollectionDriver` sends nothing while a thrown tool is equipped, and keeps its crosshair filled.

## 5. Configuration

Equipment assets in `Assets/Config/Catalog/Equipment/`, listed in both balance profiles, mapped in `ToolVisuals.asset` to the kind of the same name:

| Asset | `equipmentId` | Tier | Targeting | Activation | Amount | Rate per second | Range | Radius | Cooldown | Banks | Max active | Lifetime |
|---|---|---|---|---|---|---|---|---|---|---|---|---|
| `Broom` | `broom` | 3 | `AREA` | `CLICK` | 18 | 0 | 2.5 m | 0.8 m | 0.35 s | no | 0 | 0 |
| `HandVacuum` | `hand-vacuum` | 4 | `TARGETED` | `HOLD` | 0 | 144 | 2.5 m | 0 | 0 | no | 0 | 0 |
| `ShopVacuum` | `shop-vacuum` | 5 | `AREA` | `HOLD` | 0 | 432 | 3.0 m | 1.2 m | 0 | no | 0 | 0 |
| `ExperimentG1` | `experiment-g1` | 6 | `AREA` | `HOLD` | 0 | 1296 | 4.0 m | 1.6 m | 0 | no | 0 | 0 |
| `Furiminator` | `furiminator` | 7 | `AREA` | `HOLD` | 0 | 3888 | 5.0 m | 2.0 m | 0 | no | 0 | 0 |
| `ParticleObliterator` | `particle-obliterator` | 8 | `AREA` | `HOLD` | 0 | 11664 | 6.0 m | 2.5 m | 0 | yes | 0 | 0 |
| `PocketBlackHoles` | `pocket-black-holes` | 9 | `AREA` | `THROW` | 0 | 34992 | 6.0 m | 2.0 m | 0.5 s | yes | 5 | 10 s |

`Mjolnir` moves to tier 10. Descriptions: Broom `Sweeps every pile under it into the dustpan.`; Hand Vacuum `Hold to pull hair from one pile.`; Shop Vacuum `Hold to pull hair from every pile in reach.`; Experiment G1 `Unstable suction. Mind the sparks.`; Furiminator `A finished cannon. Its vortex strips a room.`; Particle Obliterator `Hair vanishes and coins appear in the bin.`; Pocket Black Holes `Throw up to five. Each one eats a room.`

`SmallBag` is renamed `Phanny Pack`, `LaundrySack` `Backpack`; `PortableBin` (`portable-bin`, tier 3, 2500), `WheelieBin` (`wheelie-bin`, tier 4, 12500) and `PocketDimension` (`pocket-dimension`, tier 5, 62500) are new and listed in both balances. Descriptions: Portable Bin `A bigger bin: holds 2500 hair.`; Wheelie Bin `A bin on wheels: holds 12500 hair.`; Pocket Dimension `The biggest bag, a fold in space: holds 62500 hair.` The house market's offers live in `Assets/Config/House/Market/` with the costs of rule 3.4.3; `HouseBalance.market` lists them and `BuyMjolnir`, and no other. The playground's new offers live in `Assets/Config/Catalog/Market/` beside its five.

## 6. Unity Components

| Component | Assembly | Reads | Writes |
|---|---|---|---|
| `HeldToolView` | Presentation | Events, `Loadout`, `Collection.IsCollecting`, `LastTouchedZones` | Its rigs |
| `BlackHoleLauncher` | Runtime | `UsePrimary`, `ViewCamera`, `Loadout`, `BlackHoles` | `TryThrow`, `MoveFlying`, `Land`; its bodies |
| `BlackHoleView` | Presentation | `BlackHoles.Bodies`, events | Its visuals |

`BlackHoleLauncher` sits on the `Player` prefab root, `BlackHoleView` on the `HeldTool` child; both are consumers.

## 7. Playground

The playground pantry lists every utensil at 1 coin, so each tool is bought and tried in the playground in order. `Golden/Dev Market` keeps every price at 1 coin in the house.

## 8. Tests

| Tier | Class | Cases |
|---|---|---|
| Unit (EditMode) | `UpgradeTests` | `Upgrade` owns only the new tool and Mjolnir; equips it; throws for unknown and zone-clearing ids; `Grant` still keeps old tools |
| Unit (EditMode) | `UtensilOfferTests` | A retiring offer upgrades; a lower utensil is `HAS_BETTER_TOOL` once a higher one is owned; the chain locks each offer behind the one before; a bought offer reads `MAXED` |
| Unit (EditMode) | `BankedCollectionTests` | An obliterator hold of 0.25 s on a 5000 zone banks 2916 hair as 291.6 coins with carry; the container stays empty and full containers do not stop it; `HairBanked` and `BalanceChanged` are published, `HairDeposited` is not; `Bank` validation; no economy throws |
| Unit (EditMode) | `BlackHoleSystemTests` | Throw outcomes in order; at most 5 bodies; cooldown; landing; an active body pulls rate x dt from zones in its radius and banks it; collapse after its life; a body flying 3 s lands; stats scale rate, range and radius; `Collect` throws while a thrower is equipped |
| Unit (EditMode) | `EquipmentTierValidatorTests` | Each new validator rule |
| Unit (EditMode) | `EquipmentTierConfigTests` (Config) | The new fields convert; the committed catalog holds the nine utensils with section 5's values; the house market has rule 3.4.3's offers and levels at 1 coin each while `TestPrices` is on |
| Functional (PlayMode) | `BroomTests`, `HandVacuumTests`, `ShopVacuumTests` | Each shows its rig; a use or a hold collects its amount at a playground pile; the sweep and recoil end; the pan and cup fill and empty on deposit; the hose hangs below the handle and settles within 2 s; the stream has particles while collecting |
| Functional (PlayMode) | `SuctionCannonTests` | Each cannon shows its rig; holding collects at its rate; G1 sparks while held; the Furiminator and obliterator show their funnels; the obliterator banks to coins with the bag empty |
| Functional (PlayMode) | `BlackHoleTests` | A click throws a body that lands within the throw range; it pulls hair from a pile and coins rise; a sixth throw within the limit is refused; a body collapses after its life and its view and body are gone |

## 9. Legs

### TOOL-1: Tier simulation

1. Requires: COL-7, UPG-4.
2. Build: rules 3.1 to 3.3; section 4.1 and 4.2.
3. Tests: `UpgradeTests`, `UtensilOfferTests`, `BankedCollectionTests`, `BlackHoleSystemTests`, `EquipmentTierValidatorTests`.
4. Done when: `node scripts/unity.mjs verify` passes.
5. Playground check: none (simulation only).

### TOOL-2: The catalog

1. Requires: TOOL-1.
2. Build: rule 3.4 and section 5.
3. Tests: `EquipmentTierConfigTests`; the existing config and pantry tests follow the renamed bags and the new offers.
4. Done when: `node scripts/unity.mjs verify` passes.
5. Playground check: the pantry lists the utensils in order behind each other.

### TOOL-3: Rigs, broom and vacuums

1. Requires: TOOL-2.
2. Build: rules 3.5.1 to 3.5.6 and 3.5.9; section 4.3.
3. Tests: `BroomTests`, `HandVacuumTests`, `ShopVacuumTests`; the existing tool tests unchanged.
4. Done when: `node scripts/unity.mjs verify` passes.
5. Playground check: buy and use the broom, the hand vacuum and the shop vacuum.

### TOOL-4: Suction cannons

1. Requires: TOOL-3.
2. Build: rule 3.5.7.
3. Tests: `SuctionCannonTests`.
4. Done when: `node scripts/unity.mjs verify` passes.
5. Playground check: the sparks, the vortex and the hair vanishing into coins.

### TOOL-5: Pocket black holes

1. Requires: TOOL-4.
2. Build: rules 3.5.8 and 3.6; section 4.4.
3. Tests: `BlackHoleTests`.
4. Done when: `node scripts/unity.mjs verify` passes.
5. Playground check: throw five black holes at piles and watch them eat the hair.

### TOOL-6: Two more bags

1. Requires: TOOL-2.
2. Build: the `Wheelie Bin` and `Pocket Dimension` of rules 3.4.1, 3.4.3 and 3.4.4 and section 5, and their rows in `docs/production-prices.md`.
3. Tests: `CommittedTierConfigTests` checks the five bags in both levels and the two house offers; `MarketCommittedConfigTests` lists the two playground offers.
4. Done when: `node scripts/unity.mjs verify` passes.
5. Playground check: buy the wheelie bin and the pocket dimension in the pantry; the HUD's capacity reads 12500 and then 62500.

## Appendix: Implementation Progress

1. 2026-12-31, TOOL-1 to TOOL-5: One commit. The simulation (`Loadout.Upgrade`, `EconomySystem.Bank`, banked collection, `BlackHoleSystem`, the validator and config fields) was written first; the rigs, the black holes and the unit tests were written by four parallel agents against it and merged. `EquipmentTierAssets` writes the catalog and the house market; the house rebuild calls `ApplyHouseMarket` after copying the playground balance. A hold tool publishes no `ToolUsed`, so `HeldToolView` passes each frame's collected hair to the shown rig's `Used`, and its presentation toggle also takes in the particle and line renderers rigs add after building. A thrown body sits on the built-in `Ignore Raycast` layer and ignores the player's colliders, so no physics layer is added. PlayMode equipment tests 37 of 37 pass in the Editor.
2. 2026-12-31, TOOL-2: By the owner's decision, every house offer costs 1 coin per level for testing; `EquipmentTierAssets.TestPrices` switches the production prices of rule 3.4.3 back in, and `docs/production-prices.md` records them.
3. 2027-01-01, TOOL-6: By the owner's decision, two more bags end the line at five: `Wheelie Bin` (12500 hair, 1200 coins) and `Pocket Dimension` (62500 hair, 5000 coins), each five times the one before, placed so Experiment G1 and the Furiminator no longer fill the bag in seconds. Both prices are placeholders for the balance simulator; while `TestPrices` is on they cost 1 coin. The Portable Bin's description changes from the biggest bag to `A bigger bin: holds 2500 hair.` EditMode 1004 of 1004, coverage lowest `BossGeometry` 96.43%, PlayMode 491 of 491, build and smoke pass.

