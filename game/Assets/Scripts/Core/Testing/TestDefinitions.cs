using System;
using System.Collections.Generic;
using System.Numerics;
using Golden.Core.Boss;
using Golden.Core.Definitions;
using Golden.Core.Doors;
using Golden.Core.Containers;
using Golden.Core.Economy;
using Golden.Core.Equipment;
using Golden.Core.Hair;
using Golden.Core.Ids;
using Golden.Core.Market;
using Golden.Core.Market.Offers;
using Golden.Core.Persistence;
using Golden.Core.Services;
using Golden.Core.Services.Fakes;
using Golden.Core.Session;
using Golden.Core.State;
using Golden.Core.Stats;

namespace Golden.Core.Testing
{
    /// <summary>Valid definitions and sessions for tests. Change single values with <c>with</c> expressions.</summary>
    public static class TestDefinitions
    {
        /// <summary>The fixed start time of test clocks: 2026-01-01T00:00:00Z.</summary>
        public static readonly DateTimeOffset Epoch = new DateTimeOffset(2026, 1, 1, 0, 0, 0, TimeSpan.Zero);

        /// <summary>The playground player values.</summary>
        public static PlayerDefinition Player() => new PlayerDefinition(
            WalkSpeedMetersPerSecond: 4.5,
            SprintMultiplier: 1.6,
            JumpHeightMeters: 1.0,
            GravityMetersPerSecond2: 20,
            GroundAccelerationMetersPerSecond2: 40,
            AirControl: 0.3,
            InteractDistanceMeters: 2.5,
            LookSensitivityDegreesPerCount: 0.2128,
            StrideMeters: 1.6,
            CoyoteTimeSeconds: 0.1,
            KeyLookDegreesPerSecond: 120);

        /// <summary>The room "room-a", "Room A".</summary>
        public static RoomDefinition Room() => new RoomDefinition(new RoomId("room-a"), "Room A");

        /// <summary>A zone in "room-a" at y 0.</summary>
        public static HairZoneDefinition Zone(string id, double hair = 100, double x = 0, double z = 0, double radius = 1, HairZoneShape shape = HairZoneShape.PILE) =>
            new HairZoneDefinition(new ZoneId(id), new RoomId("room-a"), new Vector3((float)x, 0, (float)z), radius, hair, shape);

        /// <summary>A room catalog.</summary>
        public static Catalog<RoomId, RoomDefinition> Rooms(params RoomDefinition[] rooms) => new Catalog<RoomId, RoomDefinition>(rooms, room => room.Id);

        /// <summary>A zone catalog.</summary>
        public static Catalog<ZoneId, HairZoneDefinition> Zones(params HairZoneDefinition[] zones) => new Catalog<ZoneId, HairZoneDefinition>(zones, zone => zone.Id);

        /// <summary>The level "test-level" with <see cref="Room"/>, "zone-a" (100 hair at x 0, z 5) and "zone-b" (200 hair at x 4, z 5).</summary>
        public static LevelDefinition Level() => new LevelDefinition(
            new LevelId("test-level"), "Test Level", "test-level",
            Rooms(Room()),
            Zones(Zone("zone-a", 100, 0, 5), Zone("zone-b", 200, 4, 5)),
            new EquipmentId("tweezers"),
            new ContainerId("small-bag"),
            Doors());

        /// <summary>A door catalog.</summary>
        public static Catalog<DoorId, DoorDefinition> Doors(params DoorDefinition[] doors) => new Catalog<DoorId, DoorDefinition>(doors, door => door.Id);

        /// <summary>The room "north-room", which the doors of <see cref="DoorLevel"/> lead to.</summary>
        public static RoomDefinition NorthRoom() => new RoomDefinition(new RoomId("north-room"), "North Room");

        /// <summary>"pg-door-west", "West Door", "room-a" to "north-room", never blocked.</summary>
        public static DoorDefinition WestDoor() => new DoorDefinition(new DoorId("pg-door-west"), "West Door", new RoomId("room-a"), new RoomId("north-room"), null);

        /// <summary>"pg-door-east", "East Door", "room-a" to "north-room", blocked by "pg-pile-06".</summary>
        public static DoorDefinition EastDoor() => new DoorDefinition(new DoorId("pg-door-east"), "East Door", new RoomId("room-a"), new RoomId("north-room"), new ZoneId("pg-pile-06"));

        /// <summary><see cref="Level"/> with <see cref="NorthRoom"/>, the zone "pg-pile-06" (150 hair in "room-a" at x 6, z 9) and both doors.</summary>
        public static LevelDefinition DoorLevel() => Level() with
        {
            Rooms = Rooms(Room(), NorthRoom()),
            Zones = Zones(Zone("zone-a", 100, 0, 5), Zone("zone-b", 200, 4, 5), Zone("pg-pile-06", 150, 6, 9)),
            Doors = Doors(WestDoor(), EastDoor()),
        };

        /// <summary><see cref="Game"/> on <see cref="DoorLevel"/>.</summary>
        public static GameDefinition DoorGame() => Game() with { Level = DoorLevel() };

        /// <summary>The room "goldies-room", the arena of <see cref="BossLevel"/>.</summary>
        public static RoomDefinition GoldiesRoom() => new RoomDefinition(new RoomId("goldies-room"), "Goldie's Room");

        /// <summary>"pg-door-goldie", "Goldie's Door", "room-a" to "goldies-room", gated at 0.80 (docs/specs/27-final-boss.md rule 3.1.4).</summary>
        public static DoorDefinition GoldieDoor() => new DoorDefinition(new DoorId("pg-door-goldie"), "Goldie's Door", new RoomId("room-a"), new RoomId("goldies-room"), null, 0.80);

        /// <summary>The center of the test arena's floor: (0, -200, 60).</summary>
        public static Vector3 ArenaCenter => new Vector3(0, -200, 60);

        /// <summary>Three closed loops of 16 floor points around the bed: a circle of radius 12 m, an ellipse of 10 by 7 m half-axes, and a figure-eight of two 4 m circles 9 m east and west of the bed.</summary>
        public static IReadOnlyList<IReadOnlyList<Vector3>> BossRoutes()
        {
            const int points = 16;
            var circle = new List<Vector3>();
            var ellipse = new List<Vector3>();
            var eight = new List<Vector3>();
            var center = ArenaCenter;
            for (var i = 0; i < points; i++)
            {
                var angle = 2 * Math.PI * i / points;
                circle.Add(center + new Vector3((float)(12 * Math.Sin(angle)), 0, (float)(12 * Math.Cos(angle))));
                ellipse.Add(center + new Vector3((float)(10 * Math.Sin(angle)), 0, (float)(7 * Math.Cos(angle))));
            }

            for (var i = 0; i < points / 2; i++)
            {
                var angle = 2 * Math.PI * i / (points / 2);
                eight.Add(center + new Vector3((float)(9 - (4 * Math.Cos(angle))), 0, (float)(4 * Math.Sin(angle))));
            }

            for (var i = 0; i < points / 2; i++)
            {
                var angle = 2 * Math.PI * i / (points / 2);
                eight.Add(center + new Vector3((float)(-9 + (4 * Math.Cos(angle))), 0, (float)(4 * Math.Sin(angle))));
            }

            return new IReadOnlyList<Vector3>[] { circle, ellipse, eight };
        }

        /// <summary>A short, test-friendly battle in an arena at <see cref="ArenaCenter"/>: an 8 by 1.2 by 6 m bed at its center, 2.5 m reach, the dog flap 25 m north; intro 1, 0.5 and 0.5 s, grow and rage 1 s, concede 3 s; Phase 1 of 60 s with 8 clumps of 6 hair over 4 s at 9 m/s, routes changing every 2 s; Phase 2 of 60 s with 4 holes every 3 s, at most 3, growing from 10 by 2 per second and overflowing at 40; Phase 3 of 60 s with 2 waves of 4 hairballs 5 s apart.</summary>
        public static BossDefinition Boss() => new BossDefinition(
            new DoorId("pg-door-goldie"), new RoomId("goldies-room"), 0.80,
            ArenaCenter, ArenaCenter + new Vector3(0, 0.6f, 0), new Vector3(4, 0.6f, 3), 2.5,
            ArenaCenter + new Vector3(0, 0, 25), new Vector3(0, 0, 23.5f), 0,
            new Vector3(0, 0, 3), new Vector3(0, 1.7f, 0), new Vector3(10, 0, 0),
            new BossIntroDefinition(StrollSeconds: 1, LookSeconds: 0.5, BarkSeconds: 0.5, GrowSeconds: 1, RageSeconds: 1),
            new BossRunDefinition(
                TimeLimitSeconds: 60, SpeedMetersPerSecond: 9, RouteChangeSeconds: 2, DropSeconds: 4,
                ClumpCount: 8, ClumpHair: 6, ClumpRadiusMeters: 0.4, Routes: BossRoutes()),
            new BossDigDefinition(
                TimeLimitSeconds: 60, Scale: 3, IntervalSeconds: 3, MaxActiveHoles: 3, HoleCount: 4, HoleRadiusMeters: 0.8,
                DigRadiusMeters: 20, StartHair: 10, GrowthHairPerSecond: 2, OverflowHair: 40, MoundHair: 40, MoundRadiusMeters: 1.4),
            new BossStormDefinition(
                TimeLimitSeconds: 60, Scale: 6, WaveCount: 2, WaveIntervalSeconds: 5, HairballsPerWave: 4, LaunchSpreadSeconds: 1,
                FlightSeconds: 0.8, AimedFraction: 0.5, LeadSeconds: 1.0, AimJitterMeters: 2.5, StormRadiusMeters: 22,
                MoundHair: 14, MoundRadiusMeters: 0.9, HitRadiusMeters: 1.0, SplatSeconds: 2),
            CloudRadiusMeters: 6, ConcedeSeconds: 3);

        /// <summary><see cref="Level"/> with <see cref="GoldiesRoom"/>, "zone-a" (100 hair), "zone-b" (200 hair) and "zone-c" (100 hair at x 8, z 5), <see cref="GoldieDoor"/> and <see cref="Boss"/>.</summary>
        public static LevelDefinition BossLevel() => Level() with
        {
            Rooms = Rooms(Room(), GoldiesRoom()),
            Zones = Zones(Zone("zone-a", 100, 0, 5), Zone("zone-b", 200, 4, 5), Zone("zone-c", 100, 8, 5)),
            Doors = Doors(GoldieDoor()),
            Boss = Boss(),
        };

        /// <summary><see cref="TierGame"/> on <see cref="BossLevel"/>: every utensil and Mjolnir, and the final battle.</summary>
        public static GameDefinition BossGame() => TierGame() with { Level = BossLevel() };

        /// <summary>Blocking threshold 0.10, clean epsilon 0.01.</summary>
        public static HairWorldDefinition HairWorld() => new HairWorldDefinition(0.10, 0.01);

        /// <summary>Tier 1, targeted, click: 2 per use, 3.0 m, 0.25 s cooldown.</summary>
        public static EquipmentDefinition Tweezers() => new EquipmentDefinition(
            new EquipmentId("tweezers"), "Tweezers", "Plucks a few hairs per click.", 1, Targeting.TARGETED, Activation.CLICK, 2, 0, 3.0, 0, 0.25);

        /// <summary>Tier 2, area, click: 6 per use, 3.0 m, radius 0.5 m, 0.4 s cooldown.</summary>
        public static EquipmentDefinition LintRoller() => new EquipmentDefinition(
            new EquipmentId("lint-roller"), "Lint Roller", "Rolls up hair from every pile under it.", 2, Targeting.AREA, Activation.CLICK, 6, 0, 3.0, 0.5, 0.4);

        /// <summary>Tier 3, targeted, hold: 30 per second, 2.5 m.</summary>
        public static EquipmentDefinition HandheldVacuum() => new EquipmentDefinition(
            new EquipmentId("handheld-vacuum"), "Handheld Vacuum", "Pulls hair from one pile while held.", 3, Targeting.TARGETED, Activation.HOLD, 0, 30, 2.5, 0, 0);

        /// <summary>Tier 5, area, hold: 60 per second, 3.0 m, radius 1.5 m.</summary>
        public static EquipmentDefinition BackpackVacuum() => new EquipmentDefinition(
            new EquipmentId("backpack-vacuum"), "Backpack Vacuum", "Pulls hair from every pile in reach while held.", 5, Targeting.AREA, Activation.HOLD, 0, 60, 3.0, 1.5, 0);

        /// <summary>Tier 10, targeted, click, zone-clearing: 6.0 m reach, no amount and no cooldown (docs/specs/05-collection-and-equipment.md rule 3.7).</summary>
        public static EquipmentDefinition Mjolnir() => new EquipmentDefinition(
            new EquipmentId("mjolnir"), "Mjolnir", "Dev only. One strike clears a whole pile.", 10, Targeting.TARGETED, Activation.CLICK, 0, 0, 6.0, 0, 0, ClearsZone: true);

        /// <summary>Tier 3, area, click: 18 per use, 2.5 m, radius 0.8 m, 0.35 s cooldown (docs/specs/16-equipment-tiers.md section 5).</summary>
        public static EquipmentDefinition Broom() => new EquipmentDefinition(
            new EquipmentId("broom"), "Broom", "Sweeps every pile under it into the dustpan.", 3, Targeting.AREA, Activation.CLICK, 18, 0, 2.5, 0.8, 0.35);

        /// <summary>Tier 4, targeted, hold: 144 per second, 2.5 m.</summary>
        public static EquipmentDefinition HandVacuum() => new EquipmentDefinition(
            new EquipmentId("hand-vacuum"), "Hand Vacuum", "Hold to pull hair from one pile.", 4, Targeting.TARGETED, Activation.HOLD, 0, 144, 2.5, 0, 0);

        /// <summary>Tier 5, area, hold: 432 per second, 3.0 m, radius 1.2 m.</summary>
        public static EquipmentDefinition ShopVacuum() => new EquipmentDefinition(
            new EquipmentId("shop-vacuum"), "Shop Vacuum", "Hold to pull hair from every pile in reach.", 5, Targeting.AREA, Activation.HOLD, 0, 432, 3.0, 1.2, 0);

        /// <summary>Tier 6, area, hold: 1296 per second, 4.0 m, radius 1.6 m.</summary>
        public static EquipmentDefinition ExperimentG1() => new EquipmentDefinition(
            new EquipmentId("experiment-g1"), "Experiment G1", "Unstable suction. Mind the sparks.", 6, Targeting.AREA, Activation.HOLD, 0, 1296, 4.0, 1.6, 0);

        /// <summary>Tier 7, area, hold: 3888 per second, 5.0 m, radius 2.0 m.</summary>
        public static EquipmentDefinition Furiminator() => new EquipmentDefinition(
            new EquipmentId("furiminator"), "Furiminator", "A finished cannon. Its vortex strips a room.", 7, Targeting.AREA, Activation.HOLD, 0, 3888, 5.0, 2.0, 0);

        /// <summary>Tier 8, area, hold, banking: 11664 per second, 6.0 m, radius 2.5 m.</summary>
        public static EquipmentDefinition ParticleObliterator() => new EquipmentDefinition(
            new EquipmentId("particle-obliterator"), "Particle Obliterator", "Hair vanishes and coins appear in the bin.", 8, Targeting.AREA, Activation.HOLD, 0, 11664, 6.0, 2.5, 0, BanksHair: true);

        /// <summary>Tier 9, area, thrown, banking: 34992 per second per body, 6.0 m throw, radius 2.0 m, 0.5 s between throws, 5 bodies, 10 s each.</summary>
        public static EquipmentDefinition PocketBlackHoles() => new EquipmentDefinition(
            new EquipmentId("pocket-black-holes"), "Pocket Black Holes", "Throw up to five. Each one eats a room.", 9, Targeting.AREA, Activation.THROW, 0, 34992, 6.0, 2.0, 0.5,
            BanksHair: true, MaxActive: 5, LifetimeSeconds: 10);

        /// <summary>The nine utensils of docs/specs/16-equipment-tiers.md rule 3.1.1, in tier order.</summary>
        public static EquipmentDefinition[] Utensils() => new[]
        {
            Tweezers(), LintRoller(), Broom(), HandVacuum(), ShopVacuum(), ExperimentG1(), Furiminator(), ParticleObliterator(), PocketBlackHoles(),
        };

        /// <summary>A retiring offer for <paramref name="tool"/> at 1 coin, Utensils, ordered by tier, requiring <paramref name="previous"/>'s offer when given.</summary>
        public static EquipmentOffer Utensil(EquipmentDefinition tool, EquipmentDefinition? previous) => new EquipmentOffer(
            new OfferCommon(
                new CatalogItemId(tool.Id.Value), tool.DisplayName, tool.Description, "Utensils", tool.Tier - 1, new[] { 1m },
                previous == null ? Array.Empty<Prerequisite>() : new[] { new Prerequisite(new CatalogItemId(previous.Id.Value), 1) }),
            tool.Id, retires: true);

        /// <summary><see cref="Game"/> with the nine utensils and <see cref="Mjolnir"/>, a retiring offer per utensil after tweezers chained in tier order, and <see cref="BuyMjolnir"/>.</summary>
        public static GameDefinition TierGame()
        {
            var tools = Utensils();
            var offers = new List<IMarketOffer> { BuyMjolnir() };
            for (var i = 1; i < tools.Length; i++)
            {
                offers.Add(Utensil(tools[i], i > 1 ? tools[i - 1] : null));
            }

            var all = new List<EquipmentDefinition>(tools) { Mjolnir() };
            return Game() with { Equipment = Equipment(all.ToArray()), Market = Market(offers.ToArray()) };
        }

        /// <summary>An equipment catalog.</summary>
        public static Catalog<EquipmentId, EquipmentDefinition> Equipment(params EquipmentDefinition[] tools) =>
            new Catalog<EquipmentId, EquipmentDefinition>(tools, tool => tool.Id);

        /// <summary>Tier 1, 100 hair.</summary>
        public static ContainerDefinition SmallBag() => new ContainerDefinition(new ContainerId("small-bag"), "Phanny Pack", 1, 100);

        /// <summary>Tier 2, 500 hair.</summary>
        public static ContainerDefinition LaundrySack() => new ContainerDefinition(new ContainerId("laundry-sack"), "Backpack", 2, 500);

        /// <summary>A container catalog.</summary>
        public static Catalog<ContainerId, ContainerDefinition> Containers(params ContainerDefinition[] containers) =>
            new Catalog<ContainerId, ContainerDefinition>(containers, container => container.Id);

        /// <summary>Warnings at 0.75, 0.90 and 1.00.</summary>
        public static ContainerRules ContainerRules() => new ContainerRules(new[] { 0.75, 0.90, 1.00 });

        /// <summary>10 hair per coin, starting at 0 coins.</summary>
        public static EconomyDefinition Economy() => new EconomyDefinition(10, 0m, "coins");

        /// <summary>A market catalog.</summary>
        public static Catalog<CatalogItemId, IMarketOffer> Market(params IMarketOffer[] offers) =>
            new Catalog<CatalogItemId, IMarketOffer>(offers, offer => offer.Common.Id);

        /// <summary>Common offer values with no prerequisite.</summary>
        public static OfferCommon Common(string id, string name, string description, string category, int order, params decimal[] costs) =>
            new OfferCommon(new CatalogItemId(id), name, description, category, order, costs, Array.Empty<Prerequisite>());

        /// <summary>"lint-roller": grants <see cref="LintRoller"/> for 1 coin, Utensils, order 1.</summary>
        public static EquipmentOffer BuyLintRoller() => new EquipmentOffer(
            Common("lint-roller", "Lint Roller", "Rolls up hair from every pile under it.", "Utensils", 1, 1m),
            new EquipmentId("lint-roller"));

        /// <summary>"laundry-sack": grants <see cref="LaundrySack"/> for 1 coin, Bags, order 2.</summary>
        public static ContainerOffer BuyLaundrySack() => new ContainerOffer(
            Common("laundry-sack", "Backpack", "A bigger bag: holds 500 hair.", "Bags", 2, 1m),
            new ContainerId("laundry-sack"));

        /// <summary>"comfy-slippers": +10% move speed per level, three levels of 1 coin, Upgrades, order 3.</summary>
        public static StatUpgradeOffer ComfySlippers() => new StatUpgradeOffer(
            Common("comfy-slippers", "Comfy Slippers", "Walk faster.", "Upgrades", 3, 1m, 1m, 1m),
            "Move speed", new[] { new StatModifier(StatId.MOVE_SPEED, ModifierKind.PERCENT, 0.10) }, null);

        /// <summary>"long-reach": +20% collection range per level, three levels of 1 coin, Upgrades, order 4.</summary>
        public static StatUpgradeOffer LongReach() => new StatUpgradeOffer(
            Common("long-reach", "Long Reach", "Collect from farther away.", "Upgrades", 4, 1m, 1m, 1m),
            "Reach", new[] { new StatModifier(StatId.COLLECTION_RANGE, ModifierKind.PERCENT, 0.20) }, null);

        /// <summary>"wide-sweep": +25% collection radius per level, three levels of 1 coin, Upgrades, order 5.</summary>
        public static StatUpgradeOffer WideSweep() => new StatUpgradeOffer(
            Common("wide-sweep", "Wide Sweep", "Area tools such as the lint roller cover more ground.", "Upgrades", 5, 1m, 1m, 1m),
            "Area", new[] { new StatModifier(StatId.COLLECTION_RADIUS, ModifierKind.PERCENT, 0.25) }, null);

        /// <summary>"mjolnir": grants <see cref="Mjolnir"/> for 0 coins, dev-only, Utensils, order 0 (docs/specs/08-pantry-and-upgrades.md rule 3.4).</summary>
        public static EquipmentOffer BuyMjolnir() => new EquipmentOffer(
            Common("mjolnir", "Mjolnir", "Dev only. One strike clears a whole pile.", "Utensils", 0, 0m) with { DevOnly = true },
            new EquipmentId("mjolnir"));

        /// <summary>"bigger-tweezers": +2 flat collection rate while tweezers are equipped, one level of 1 coin, Upgrades, order 6. Not in the playground.</summary>
        public static StatUpgradeOffer BiggerTweezers() => new StatUpgradeOffer(
            Common("bigger-tweezers", "Bigger Tweezers", "Each pinch takes more hair.", "Upgrades", 6, 1m),
            "Hair per pinch", new[] { new StatModifier(StatId.COLLECTION_RATE, ModifierKind.FLAT, 2) }, new EquipmentId("tweezers"));

        /// <summary><see cref="Level"/>, <see cref="Player"/>, <see cref="HairWorld"/>, the four tools, both containers, <see cref="Economy"/>, the five playground offers, a development market price of 1 coin and <see cref="Persistence"/>.</summary>
        public static GameDefinition Game() => new GameDefinition(
            Level(), Player(), HairWorld(),
            Equipment(Tweezers(), LintRoller(), HandheldVacuum(), BackpackVacuum()),
            Containers(SmallBag(), LaundrySack()), ContainerRules(),
            Economy(),
            Market(BuyLintRoller(), BuyLaundrySack(), ComfySlippers(), LongReach(), WideSweep()),
            1m,
            Persistence(),
            Finds());

        /// <summary>A roll every 50 hair, a 4% coin worth 1 and a 1% bundle worth 10, the first coin at 30 hair, a 0.9 s pop and a 1.5 m magnet (docs/specs/32-hair-finds.md section 5).</summary>
        public static Golden.Core.Finds.FindsDefinition Finds() => new Golden.Core.Finds.FindsDefinition(50, 0.04, 0.01, 1m, 10m, 30, 0.9, 1.5);

        /// <summary>An autosave every 60 s.</summary>
        public static PersistenceDefinition Persistence() => new PersistenceDefinition(60);

        /// <summary><see cref="Game"/> with <see cref="Mjolnir"/> among the tools and <see cref="BuyMjolnir"/> among the offers, as the playground balance holds them.</summary>
        public static GameDefinition DevGame() => Game() with
        {
            Equipment = Equipment(Tweezers(), LintRoller(), HandheldVacuum(), BackpackVacuum(), Mjolnir()),
            Market = Market(BuyMjolnir(), BuyLintRoller(), BuyLaundrySack(), ComfySlippers(), LongReach(), WideSweep()),
        };

        /// <summary>A fixed clock at <see cref="Epoch"/>, seed 1, <paramref name="log"/> or a new recording log, and <paramref name="storage"/> or a new <see cref="InMemorySaveStorage"/>.</summary>
        public static GameServices Services(RecordingGameLog? log = null, ISaveStorage? storage = null) =>
            new GameServices(new FixedClock(Epoch), new SeededRandom(1), log ?? new RecordingGameLog(), storage ?? new InMemorySaveStorage());

        /// <summary>A session with a new state for <paramref name="definition"/> (default <see cref="Game"/>).</summary>
        public static GameSession Session(GameDefinition? definition = null, GameServices? services = null)
        {
            var def = definition ?? Game();
            var svc = services ?? Services();
            return new GameSession(def, GameState.CreateNew(def, svc.Clock, svc.Random), svc);
        }
    }
}
