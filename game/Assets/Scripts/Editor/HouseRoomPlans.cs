using Golden.Core.Hair;

namespace Golden.Editor
{
    /// <summary>The starting hair of the rooms past the kitchen (docs/specs/30-room-hair.md rules 3.4 to 3.11): each room's plan and its drapes, in the room table's order.</summary>
    internal static class HouseRoomPlans
    {
        /// <summary>Every plan's pile density at depth 1, as the Great Room's (docs/specs/23-house-graybox.md rule 3.21.1).</summary>
        private const double Density = 72.0;

        /// <summary>A light drape: half a Great Room drape.</summary>
        private const double Light = 90.0;

        /// <summary>A Great Room drape's hair per square meter of top.</summary>
        private const double Usual = 180.0;

        /// <summary>A heavy drape: twice a Great Room drape.</summary>
        private const double Heavy = 360.0;

        /// <summary>A very heavy drape: three times a Great Room drape.</summary>
        private const double VeryHeavy = 540.0;

        /// <summary>Rule 3.4: the garage.</summary>
        [Unity.Scripting.LifecycleManagement.NoAutoStaticsCleanup]
        internal static readonly HairLayoutPlan Garage = new HairLayoutPlan(
            "house-ga-heap-", -43.0, -30.68, -9.144, 2.5, 2.0, 2029, Density, 0.55,
            new HairShore(0.0, 1.0, -3.0, 0.5, 0.5, 5.0),
            new HairDeepening(0.0, 1.0, -3.0, 0.0, 1.4),
            System.Array.Empty<HairTaper>(),
            new[] { new HairLane(-30.5, -6.0, -32.6, -6.0, 0.7) },
            new[]
            {
                new HairGate("house-ga-pile-car-south", -36.8, -6.7, 1.8, 1.3),
                new HairGate("house-ga-pile-car-north", -36.8, -4.6, 1.8, 1.3),
                new HairGate("house-ga-pile-garden-door", -39.0, 1.3, 1.6, 1.6),
            });

        /// <summary>Rule 3.5: the garden, with no generated heaps.</summary>
        [Unity.Scripting.LifecycleManagement.NoAutoStaticsCleanup]
        internal static readonly HairLayoutPlan Garden = new HairLayoutPlan(
            "house-gd-heap-", -51.0, -35.2, 2.7, 29.7, 2.0, 2036, Density, 0.0,
            null,
            null,
            System.Array.Empty<HairTaper>(),
            System.Array.Empty<HairLane>(),
            new[]
            {
                new HairGate("house-gd-pile-north-west", -49.2, 25.6, 0.9, 0.8),
                new HairGate("house-gd-pile-south-west", -49.1, 4.6, 1.0, 0.8),
                new HairGate("house-gd-pile-north-east", -37.0, 27.8, 1.0, 0.8),
                new HairGate("house-gd-pile-south-east", -37.0, 7.2, 0.9, 0.8),
            });

        /// <summary>Rule 3.6: the pool room; three lanes keep the water clear.</summary>
        [Unity.Scripting.LifecycleManagement.NoAutoStaticsCleanup]
        internal static readonly HairLayoutPlan Pool = new HairLayoutPlan(
            "house-pl-heap-", -35.0, -19.0, 13.8, 29.7, 2.0, 2030, Density, 0.6,
            null,
            null,
            System.Array.Empty<HairTaper>(),
            new[]
            {
                new HairLane(-30.5, 20.0, -23.5, 20.0, 0.75),
                new HairLane(-30.5, 21.75, -23.5, 21.75, 0.75),
                new HairLane(-30.5, 23.5, -23.5, 23.5, 0.75),
                new HairLane(-22.2, 13.8, -22.2, 15.8, 0.6),
            },
            new[]
            {
                new HairGate("house-pl-pile-lounger", -30.05, 16.0, 1.2, 1.8),
                new HairGate("house-pl-pile-slide", -23.6, 25.2, 1.3, 1.5),
                new HairGate("house-pl-pile-slide-ladder", -22.3, 26.4, 1.0, 1.8),
                new HairGate("house-pl-pile-diving-board", -33.0, 21.75, 1.3, 1.5),
                new HairGate("house-pl-pile-bar", -21.8, 28.0, 1.4, 1.5),
            });

        /// <summary>Rule 3.7: the game room.</summary>
        [Unity.Scripting.LifecycleManagement.NoAutoStaticsCleanup]
        internal static readonly HairLayoutPlan GameRoom = new HairLayoutPlan(
            "house-gm-heap-", -20.8, 6.4, 6.6, 13.4, 2.0, 2031, Density, 0.85,
            null,
            new HairDeepening(1.0, 0.0, -18.0, -12.0, 1.6),
            System.Array.Empty<HairTaper>(),
            new[] { new HairLane(-20.9, 11.6, -19.3, 11.6, 0.6) },
            new[] { new HairGate("house-gm-pile-gym-door", 0.4, 12.2, 1.6, 1.8) });

        /// <summary>Rule 3.8: the weight room.</summary>
        [Unity.Scripting.LifecycleManagement.NoAutoStaticsCleanup]
        internal static readonly HairLayoutPlan Gym = new HairLayoutPlan(
            "house-gy-heap-", -1.4, 12.0, 13.6, 21.2, 2.0, 2032, Density, 0.25,
            null,
            null,
            new[]
            {
                new HairTaper(0.9, 19.6, 0.8, 2.4, 3.0),
                new HairTaper(5.1, 19.85, 0.8, 2.4, 3.0),
                new HairTaper(8.3, 19.9, 0.8, 2.4, 3.0),
                new HairTaper(0.0, 16.8, 0.8, 2.4, 3.0),
                new HairTaper(4.6, 14.15, 0.8, 2.4, 3.0),
            },
            new[]
            {
                new HairLane(9.75, 13.6, 8.2, 15.6, 0.7),
                new HairLane(8.2, 15.6, 2.0, 15.6, 0.7),
                new HairLane(2.0, 15.6, 0.4, 13.6, 0.7),
            },
            new[] { new HairGate("house-gy-pile-squat-rack", 0.9, 19.6, 1.3, 1.6) });

        /// <summary>Rule 3.9: the girl's room.</summary>
        [Unity.Scripting.LifecycleManagement.NoAutoStaticsCleanup]
        internal static readonly HairLayoutPlan GirlRoom = new HairLayoutPlan(
            "house-kg-heap-", 15.4, 33.3, 13.6, 21.0, 2.0, 2033, Density, 0.75,
            null,
            new HairDeepening(1.0, 0.0, 18.0, 22.0, 1.4),
            System.Array.Empty<HairTaper>(),
            new[] { new HairLane(17.5, 13.6, 17.5, 15.2, 0.6) },
            System.Array.Empty<HairGate>());

        /// <summary>Rule 3.10: the boy's room.</summary>
        [Unity.Scripting.LifecycleManagement.NoAutoStaticsCleanup]
        internal static readonly HairLayoutPlan BoyRoom = new HairLayoutPlan(
            "house-kb-heap-", 24.2, 33.3, 4.4, 13.4, 2.0, 2034, Density, 0.75,
            null,
            new HairDeepening(0.0, 1.0, 5.5, 8.0, 1.4),
            System.Array.Empty<HairTaper>(),
            new[] { new HairLane(26.0, 4.4, 26.0, 6.0, 0.6) },
            System.Array.Empty<HairGate>());

        /// <summary>Rule 3.11: the kids' bath.</summary>
        [Unity.Scripting.LifecycleManagement.NoAutoStaticsCleanup]
        internal static readonly HairLayoutPlan KidsBath = new HairLayoutPlan(
            "house-kk-heap-", 33.5, 39.5, 9.6, 17.2, 2.0, 2035, Density, 0.2,
            null,
            null,
            System.Array.Empty<HairTaper>(),
            new[] { new HairLane(33.5, 11.5, 34.8, 11.5, 0.6), new HairLane(33.5, 15.3, 34.8, 15.3, 0.6) },
            System.Array.Empty<HairGate>());

        /// <summary>The rooms in the room table's order: level room, plan, the root its drapes' pieces stand under, drape id prefix, and drapes.</summary>
        [Unity.Scripting.LifecycleManagement.NoAutoStaticsCleanup]
        internal static readonly (string Room, HairLayoutPlan Plan, string FurnitureRoot, string DrapePrefix, (string Piece, double HairPerSquareMeter)[] Drapes)[] Rooms =
        {
            (HouseGarage.Room, Garage, HouseGarage.FurnitureRootName, "house-ga-drape-", System.Array.Empty<(string, double)>()),
            ("house-garden", Garden, "Garden", "house-gd-drape-", new[] { ("BenchWestNook", Usual), ("BenchNorthWalk", Usual), ("BenchSouthNook", Usual) }),
            (HousePool.Room, Pool, HousePool.FurnitureRootName, "house-pl-drape-", new[]
            {
                ("PoolLounger2", VeryHeavy),
                ("PoolLounger1", Light),
                ("PoolLounger3", Light),
                ("PoolLounger4", Light),
                ("PoolSlide", VeryHeavy),
                ("PoolDivingBoard", VeryHeavy),
                ("PoolBarCounter", VeryHeavy),
                ("PoolChair1", Light),
                ("PoolChair2", Light),
                ("PoolChair3", Light),
                ("PoolChair4", Light),
            }),
            (HouseGameRoom.Room, GameRoom, HouseGameRoom.FurnitureRootName, "house-gm-drape-", new[]
            {
                ("PoolTable", Heavy),
                ("PingPongTable", Heavy),
                ("SectionalMain", Heavy),
                ("SectionalReturn", Heavy),
                ("LoungeCoffeeTable", Heavy),
            }),
            (HouseGym.Room, Gym, HouseGym.FurnitureRootName, "house-gy-drape-", new[]
            {
                ("GymBench", VeryHeavy),
                ("GymTreadmill1", VeryHeavy),
                ("GymTreadmill2", VeryHeavy),
                ("GymRower", VeryHeavy),
                ("GymElliptical", VeryHeavy),
                ("GymExerciseBike", VeryHeavy),
                ("GymDumbbellRack", VeryHeavy),
            }),
            (HouseKids.GirlRoom, GirlRoom, "KidGirlFurniture", "house-kg-drape-", new[] { ("GirlBed", VeryHeavy), ("CraftTable", Heavy) }),
            (HouseKids.BoyRoom, BoyRoom, "KidBoyFurniture", "house-kb-drape-", new[] { ("BoyBed", VeryHeavy), ("BoyDesk", Heavy) }),
            (HouseKids.BathRoom, KidsBath, "KidsBathFurniture", "house-kk-drape-", System.Array.Empty<(string, double)>()),
        };
    }
}
