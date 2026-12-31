using System.IO;
using System.Linq;
using Golden.Runtime.Architecture;
using Golden.Runtime.Furniture;
using UnityEditor;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace Golden.Editor
{
    /// <summary>
    /// Builds the house's five halls (docs/specs/23-house-graybox.md rules 3.23 and 3.27): the west and pool halls west of the Great
    /// Room, the east, kids' and north halls east of it. Each hall's shell stands under <c>House/&lt;Root&gt;</c>: a floor and a ceiling
    /// under every wall the hall owns, the wall segments of rule 3.23.3 with the empty door openings of rule 3.23.5 that lie in them
    /// (casings on both faces), and <c>DoorDogBedroom</c>, the closed placeholder of rule 3.23.6. The dressing of rule 3.27 (runners,
    /// pictures, console tables with candles, vases and trinkets) stands under the root <c>HallFurniture</c>, and the downlights under
    /// <c>Lighting/&lt;Root&gt;</c>.
    /// </summary>
    /// <remarks>
    /// Runs after the Great Room (whose side walls hold the two hall doors' openings) and after the other rooms' builders. The west
    /// hall's east end is the Great Room's west wall and the east hall's west end the Great Room's east wall; neither is built here.
    /// </remarks>
    internal static class HouseHalls
    {
        /// <summary>The root that holds every hall piece (rule 3.27).</summary>
        internal const string FurnitureRootName = "HallFurniture";

        private const string HouseName = "House";
        private const string PrefabFolder = "Assets/Prefabs/House";
        private const string ConsolePrefabName = "HallConsole";
        private const string RunnerMaterialName = "HallRunner";
        private const int RunnerColor = 0x6B2E2A;

        private const float Wall = 0.2f;
        private const float Height = 3.6576f;

        // Rule 3.23.5: the doors in the halls' walls and in the Great Room's side walls.
        private const float WestHallDoorZ = 2.57f;
        private const float EastHallDoorZ = 3.05f;
        private const float PoolDoorX = -22.2f;
        private const float GameRoomDoorZ = 11.6f;
        private const float GymDoorX = 9.75f;
        private const float GirlDoorX = 17.5f;
        private const float BoyDoorX = 26.0f;

        // Rule 3.23.6: the dog's bedroom door placeholder in the east hall's east wall, built like rule 3.11.2's.
        private const float DogDoorZ = 2.9f;
        private const float LeafThickness = 0.05f;
        private const float CasingDepth = 0.02f;
        private const float PullThickness = 0.03f;
        private const float PullLength = 0.45f;
        private const float PullHeight = 1.1f;
        private const float PullInset = 0.12f;

        // Where the halls meet (rule 3.23.2): the pool hall opens off the west hall's north side, the kids' hall joins the east hall
        // to the north hall.
        private const float PoolHallWest = -23.4f;
        private const float PoolHallEast = -21.0f;
        private const float KidsHallWest = 20.2f;
        private const float KidsHallEast = 22.9f;

        // Rule 3.27: the runners, 1.0 m wide, stopping 0.5 m short of each end of their hall.
        private const float RunnerWidth = 1.0f;
        private const float RunnerInset = 0.5f;
        private const float RugThickness = 0.015f;

        // Rule 3.27: a console table 1.4 m long, 0.4 m deep and 0.85 m high, which keeps at least 2.0 m of each hall clear.
        private const float ConsoleLength = 1.4f;
        private const float ConsoleDepth = 0.4f;
        private const float ConsoleHeight = 0.85f;
        private const float ConsoleTop = 0.04f;
        private const float ConsoleLeg = 0.05f;
        private const float ApronHeight = 0.1f;
        private const float ShelfHeight = 0.18f;
        private const float ShelfThickness = 0.025f;
        private const float DrawerWidth = 0.6f;
        private const float DrawerHeight = 0.07f;
        private const float DrawerThickness = 0.01f;
        private const float KnobDiameter = 0.03f;

        /// <summary>Where the candles and the vase stand along a console's top, either side of its trinket at the middle.</summary>
        private const float DressingOffset = 0.45f;

        // Rule 3.14.9: the halls' two picture sizes.
        private const float LargeWidth = 1.2f;
        private const float LargeHeight = 0.9f;
        private const float SmallWidth = 1.0f;
        private const float SmallHeight = 0.8f;

        // Rule 3.18.5: downlights on a 4 by 2 m grid, one line down each hall's middle, at least 0.6 m from every wall.
        private const float LightPitchX = 4f;
        private const float LightPitchZ = 2f;
        private const float LightClearance = 0.6f;
        private const float RecessDepth = 0.02f;

        /// <summary>The west hall, from the Great Room's west hall door to the pool hall (rule 3.23.2).</summary>
        [Unity.Scripting.LifecycleManagement.NoAutoStaticsCleanup]
        internal static readonly RoomPlan West = new RoomPlan(
            "house-hall-west", "West Hall", "HallWest", -23.4f, -10.868f, 1.4f, 3.8f,
            doors: new[] { new RoomDoorGap(WallSide.EAST, WestHallDoorZ, HouseSideWalls.CasingHalfWidth) },
            open: new[] { new RoomOpenSpan(WallSide.NORTH, PoolHallWest, PoolHallEast) });

        /// <summary>The pool hall, north from the west hall to the pool, with the game room's door in its east wall.</summary>
        [Unity.Scripting.LifecycleManagement.NoAutoStaticsCleanup]
        internal static readonly RoomPlan PoolHall = new RoomPlan(
            "house-hall-pool", "Pool Hall", "HallPool", PoolHallWest, PoolHallEast, 3.8f, 13.6f,
            doors: new[]
            {
                new RoomDoorGap(WallSide.NORTH, PoolDoorX, HouseSideWalls.CasingHalfWidth),
                new RoomDoorGap(WallSide.EAST, GameRoomDoorZ, HouseSideWalls.CasingHalfWidth),
            },
            open: new[] { new RoomOpenSpan(WallSide.SOUTH, PoolHallWest, PoolHallEast) });

        /// <summary>The east hall, from the Great Room's east hall door to the dog's bedroom door, with the boy's door on its north side.</summary>
        [Unity.Scripting.LifecycleManagement.NoAutoStaticsCleanup]
        internal static readonly RoomPlan East = new RoomPlan(
            "house-hall-east", "East Hall", "HallEast", 10.868f, 35.1f, 1.6f, 4.2f,
            doors: new[]
            {
                new RoomDoorGap(WallSide.WEST, EastHallDoorZ, HouseSideWalls.CasingHalfWidth),
                new RoomDoorGap(WallSide.NORTH, BoyDoorX, HouseSideWalls.CasingHalfWidth),
                new RoomDoorGap(WallSide.EAST, DogDoorZ, HouseSideWalls.CasingHalfWidth),
            },
            open: new[] { new RoomOpenSpan(WallSide.NORTH, KidsHallWest, KidsHallEast) });

        /// <summary>The kids' hall, open at both ends, from the east hall north to the north hall.</summary>
        [Unity.Scripting.LifecycleManagement.NoAutoStaticsCleanup]
        internal static readonly RoomPlan Kids = new RoomPlan(
            "house-hall-kids", "Kids' Hall", "HallKids", KidsHallWest, KidsHallEast, 4.2f, 10.8f,
            open: new[]
            {
                new RoomOpenSpan(WallSide.SOUTH, KidsHallWest, KidsHallEast),
                new RoomOpenSpan(WallSide.NORTH, KidsHallWest, KidsHallEast),
            });

        /// <summary>The north hall, with the weight room's and the girl's doors in its north wall.</summary>
        [Unity.Scripting.LifecycleManagement.NoAutoStaticsCleanup]
        internal static readonly RoomPlan North = new RoomPlan(
            "house-hall-north", "North Hall", "HallNorth", 8.2f, KidsHallEast, 10.8f, 13.4f,
            doors: new[]
            {
                new RoomDoorGap(WallSide.NORTH, GymDoorX, HouseSideWalls.CasingHalfWidth),
                new RoomDoorGap(WallSide.NORTH, GirlDoorX, HouseSideWalls.CasingHalfWidth),
            },
            open: new[] { new RoomOpenSpan(WallSide.SOUTH, KidsHallWest, KidsHallEast) });

        /// <summary>Every hall, west first.</summary>
        internal static RoomPlan[] Plans() => new[] { West, PoolHall, East, Kids, North };

        /// <summary>
        /// Rule 3.27: each hall's consoles (the wall and the center along it) and pictures (the wall, the center along it, the width
        /// and the height). Consoles alternate sides, never stand opposite each other, and stay at least 0.6 m beyond each door's
        /// casing and the ends where halls meet; pictures clear every casing, opening and corner by at least 0.3 m and hang over the
        /// consoles. Along is x on the south and north walls and z on the west and east walls.
        /// </summary>
        private static (RoomPlan Plan, (WallSide Side, float Along)[] Consoles, (WallSide Side, float Along, float Width, float Height)[] Pictures)[] Dressings() => new[]
        {
            (West,
                new[] { (WallSide.NORTH, -19.4f), (WallSide.SOUTH, -15.8f) },
                new[]
                {
                    (WallSide.SOUTH, -22.2f, LargeWidth, LargeHeight), (WallSide.SOUTH, -19.0f, SmallWidth, SmallHeight),
                    (WallSide.SOUTH, -15.8f, LargeWidth, LargeHeight), (WallSide.SOUTH, -12.6f, SmallWidth, SmallHeight),
                    (WallSide.NORTH, -19.4f, LargeWidth, LargeHeight), (WallSide.NORTH, -16.4f, SmallWidth, SmallHeight),
                    (WallSide.NORTH, -13.2f, LargeWidth, LargeHeight), (WallSide.WEST, 2.6f, LargeWidth, LargeHeight),
                }),
            (PoolHall,
                new[] { (WallSide.WEST, 6.0f), (WallSide.EAST, 8.6f) },
                new[]
                {
                    (WallSide.WEST, 6.0f, LargeWidth, LargeHeight), (WallSide.WEST, 8.8f, SmallWidth, SmallHeight),
                    (WallSide.WEST, 11.6f, LargeWidth, LargeHeight), (WallSide.EAST, 6.0f, SmallWidth, SmallHeight),
                    (WallSide.EAST, 8.6f, LargeWidth, LargeHeight),
                }),
            (East,
                new[] { (WallSide.NORTH, 14.0f), (WallSide.SOUTH, 16.0f), (WallSide.SOUTH, 28.0f), (WallSide.NORTH, 31.0f) },
                new[]
                {
                    (WallSide.SOUTH, 13.0f, SmallWidth, SmallHeight), (WallSide.SOUTH, 16.0f, LargeWidth, LargeHeight),
                    (WallSide.SOUTH, 19.0f, SmallWidth, SmallHeight), (WallSide.SOUTH, 22.0f, LargeWidth, LargeHeight),
                    (WallSide.SOUTH, 25.0f, SmallWidth, SmallHeight), (WallSide.SOUTH, 28.0f, LargeWidth, LargeHeight),
                    (WallSide.SOUTH, 31.0f, SmallWidth, SmallHeight), (WallSide.SOUTH, 33.8f, SmallWidth, SmallHeight),
                    (WallSide.NORTH, 14.0f, LargeWidth, LargeHeight), (WallSide.NORTH, 17.2f, SmallWidth, SmallHeight),
                    (WallSide.NORTH, 24.0f, SmallWidth, SmallHeight), (WallSide.NORTH, 28.5f, LargeWidth, LargeHeight),
                    (WallSide.NORTH, 31.0f, LargeWidth, LargeHeight), (WallSide.NORTH, 33.6f, SmallWidth, SmallHeight),
                }),
            (Kids,
                new[] { (WallSide.WEST, 7.5f) },
                new[]
                {
                    (WallSide.WEST, 5.6f, SmallWidth, SmallHeight), (WallSide.WEST, 7.5f, LargeWidth, LargeHeight),
                    (WallSide.WEST, 9.4f, SmallWidth, SmallHeight), (WallSide.EAST, 6.5f, LargeWidth, LargeHeight),
                    (WallSide.EAST, 8.5f, LargeWidth, LargeHeight),
                }),
            (North,
                new[] { (WallSide.SOUTH, 12.0f), (WallSide.NORTH, 14.4f) },
                new[]
                {
                    (WallSide.SOUTH, 9.4f, SmallWidth, SmallHeight), (WallSide.SOUTH, 12.0f, LargeWidth, LargeHeight),
                    (WallSide.SOUTH, 14.4f, SmallWidth, SmallHeight), (WallSide.SOUTH, 16.8f, LargeWidth, LargeHeight),
                    (WallSide.SOUTH, 19.0f, SmallWidth, SmallHeight), (WallSide.NORTH, 12.0f, SmallWidth, SmallHeight),
                    (WallSide.NORTH, 14.4f, LargeWidth, LargeHeight), (WallSide.NORTH, 20.0f, SmallWidth, SmallHeight),
                    (WallSide.NORTH, 21.9f, SmallWidth, SmallHeight), (WallSide.WEST, 12.1f, LargeWidth, LargeHeight),
                    (WallSide.EAST, 12.1f, LargeWidth, LargeHeight),
                }),
        };

        /// <summary>Replaces every hall's shell under <c>House</c>, the root <c>HallFurniture</c> and every hall's group under <c>Lighting</c>.</summary>
        internal static void Build(Scene scene)
        {
            var house = scene.GetRootGameObjects().FirstOrDefault(go => go.name == HouseName);
            if (house == null)
            {
                throw new System.InvalidOperationException("The house has no root House; HouseBuilder.Rebuild builds it.");
            }

            var lighting = scene.GetRootGameObjects().FirstOrDefault(go => go.name == PlaygroundBuilder.LightingName);
            if (lighting == null)
            {
                throw new System.InvalidOperationException("The house has no root Lighting; PlaygroundBuilder.BuildSun builds it.");
            }

            foreach (var plan in Plans())
            {
                DestroyChild(house.transform, plan.Root);
                DestroyChild(lighting.transform, plan.Root);
            }

            foreach (var old in scene.GetRootGameObjects().Where(go => go.name == FurnitureRootName))
            {
                Object.DestroyImmediate(old);
            }

            var m = new Palette();
            BuildWestShells(house.transform, m);
            BuildEastShells(house.transform, m);
            BuildDressing(scene, m);
            BuildLights(lighting.transform, m);
        }

        /// <summary>
        /// The west and pool halls. The west hall owns its south and west walls and its north wall east of the pool hall; the pool hall
        /// owns its west wall, its east wall (shared with the game room) with the game room's door, and the part of the pool's south
        /// wall in front of it with the pool's door. Floors and ceilings run under the walls their hall owns.
        /// </summary>
        private static void BuildWestShells(Transform house, Palette m)
        {
            var west = ShellRoot(house, West);
            var outerWest = West.MinX - Wall;
            FloorAndCeiling(west, outerWest, West.MaxX, West.MinZ - Wall, West.MaxZ + Wall, m);
            Run(west, "WallSouth", true, outerWest, West.MaxX, West.MinZ - Wall, West.MinZ, 1f, m, true);
            Run(west, "WallWest", false, West.MinZ, West.MaxZ + Wall, outerWest, West.MinX, 1f, m, true);
            Run(west, "WallNorth", true, PoolHall.MaxX, West.MaxX, West.MaxZ, West.MaxZ + Wall, -1f, m, true);

            var pool = ShellRoot(house, PoolHall);
            var south = West.MaxZ + Wall;
            FloorAndCeiling(pool, PoolHall.MinX - Wall, PoolHall.MaxX + Wall, south, PoolHall.MaxZ + Wall, m);
            Run(pool, "WallWest", false, south, PoolHall.MaxZ, PoolHall.MinX - Wall, PoolHall.MinX, 1f, m, true);
            Run(pool, "WallEast", false, south, PoolHall.MaxZ, PoolHall.MaxX, PoolHall.MaxX + Wall, -1f, m, true, ("OpeningGameRoom", GameRoomDoorZ));
            Run(pool, "WallNorth", true, PoolHall.MinX, PoolHall.MaxX, PoolHall.MaxZ, PoolHall.MaxZ + Wall, -1f, m, true, ("OpeningPool", PoolDoorX));
        }

        /// <summary>
        /// The east, kids' and north halls. The east hall owns its south wall, its north wall (shared with the boy's room east of the kids'
        /// hall) with the boy's door, and its east wall with the dog's bedroom door; the kids' hall owns its two side walls; the north
        /// hall owns its south and west walls, its east wall, and its north wall (shared with the weight room and the girl's room) with
        /// their doors. Floors and ceilings run under the walls their hall owns.
        /// </summary>
        private static void BuildEastShells(Transform house, Palette m)
        {
            var east = ShellRoot(house, East);
            var outerEast = East.MaxX + Wall;
            FloorAndCeiling(east, East.MinX, outerEast, East.MinZ - Wall, East.MaxZ + Wall, m);
            Run(east, "WallSouth", true, East.MinX, outerEast, East.MinZ - Wall, East.MinZ, 1f, m, true);
            Run(east, "WallNorthWest", true, East.MinX, Kids.MinX, East.MaxZ, East.MaxZ + Wall, -1f, m, true);
            Run(east, "WallNorthEast", true, Kids.MaxX, outerEast, East.MaxZ, East.MaxZ + Wall, -1f, m, true, ("OpeningKidBoy", BoyDoorX));
            Run(east, "WallEast", false, East.MinZ, East.MaxZ, East.MaxX, outerEast, -1f, m, false, ("DoorDogBedroom", DogDoorZ));
            BuildDogDoor(east, new Vector3(East.MaxX + (Wall / 2f), 0f, DogDoorZ), m);

            var kids = ShellRoot(house, Kids);
            var kidsSouth = East.MaxZ + Wall;
            var kidsNorth = North.MinZ - Wall;
            FloorAndCeiling(kids, Kids.MinX - Wall, Kids.MaxX + Wall, kidsSouth, kidsNorth, m);
            Run(kids, "WallWest", false, kidsSouth, kidsNorth, Kids.MinX - Wall, Kids.MinX, 1f, m, true);
            Run(kids, "WallEast", false, kidsSouth, kidsNorth, Kids.MaxX, Kids.MaxX + Wall, -1f, m, true);

            var north = ShellRoot(house, North);
            var outerWest = North.MinX - Wall;
            FloorAndCeiling(north, outerWest, North.MaxX + Wall, kidsNorth, North.MaxZ + Wall, m);
            Run(north, "WallSouth", true, outerWest, Kids.MinX, kidsNorth, North.MinZ, 1f, m, true);
            Run(north, "WallWest", false, North.MinZ, North.MaxZ + Wall, outerWest, North.MinX, 1f, m, true);
            Run(north, "WallEast", false, kidsNorth, North.MaxZ, North.MaxX, North.MaxX + Wall, -1f, m, true);
            Run(north, "WallNorth", true, North.MinX, North.MaxX + Wall, North.MaxZ, North.MaxZ + Wall, -1f, m, true, ("OpeningGym", GymDoorX), ("OpeningKidGirl", GirlDoorX));
        }

        /// <summary>A hall's empty shell root under <c>House</c>, named after its plan's root.</summary>
        private static Transform ShellRoot(Transform house, RoomPlan plan)
        {
            var room = new GameObject(plan.Root).transform;
            room.SetParent(house, false);
            return room;
        }

        /// <summary>The 0.2 m floor slab below y 0 and the ceiling slab above the 12 ft ceiling over the given bounds.</summary>
        private static void FloorAndCeiling(Transform room, float x0, float x1, float z0, float z1, Palette m)
        {
            Slab(room, "Floor", x0, x1, -Wall, 0f, z0, z1, m.Grid, false);
            Slab(room, "Ceiling", x0, x1, Height, Height + Wall, z0, z1, m.Wall, true);
        }

        /// <summary>
        /// A full-height wall running along x (<paramref name="alongX"/>) or z from <paramref name="a0"/> to <paramref name="a1"/>, its
        /// thickness spanning <paramref name="b0"/> to <paramref name="b1"/> across it. Without doors it is one slab named
        /// <paramref name="name"/>; with doors it is <c>&lt;name&gt;1..</c> between the 3 by 8 ft openings and <c>&lt;name&gt;Header1..</c>
        /// above them. With <paramref name="casings"/>, each opening gets an empty root at the wall's center plane holding the three-bar
        /// casing on the hall face (toward <paramref name="inward"/> across the wall) and the <c>Far</c> casing on the other face.
        /// </summary>
        private static void Run(Transform room, string name, bool alongX, float a0, float a1, float b0, float b1, float inward, Palette m, bool casings, params (string Name, float At)[] doors)
        {
            if (doors.Length == 0)
            {
                WallBox(room, name, alongX, a0, a1, 0f, b0, b1, m.Wall);
                return;
            }

            var half = HouseSideWalls.OpeningHalfWidth;
            var ordered = doors.OrderBy(d => d.At).ToArray();
            var from = a0;
            for (var i = 0; i < ordered.Length; i++)
            {
                var at = ordered[i].At;
                WallBox(room, $"{name}{i + 1}", alongX, from, at - half, 0f, b0, b1, m.Wall);
                WallBox(room, $"{name}Header{i + 1}", alongX, at - half, at + half, HouseSideWalls.OpeningHeight, b0, b1, m.Wall);
                from = at + half;
            }

            WallBox(room, $"{name}{ordered.Length + 1}", alongX, from, a1, 0f, b0, b1, m.Wall);
            if (!casings)
            {
                return;
            }

            var plane = (b0 + b1) / 2f;
            foreach (var (doorName, at) in ordered)
            {
                var root = DoorRoot(room, doorName, alongX ? new Vector3(at, 0f, plane) : new Vector3(plane, 0f, at));
                Casing(root, string.Empty, alongX, inward, m.Frame);
                Casing(root, "Far", alongX, -inward, m.Frame);
            }
        }

        /// <summary>A wall slab from <paramref name="a0"/> to <paramref name="a1"/> along the wall and from <paramref name="y0"/> to the ceiling.</summary>
        private static void WallBox(Transform room, string name, bool alongX, float a0, float a1, float y0, float b0, float b1, Material material)
        {
            if (alongX)
            {
                Slab(room, name, a0, a1, y0, Height, b0, b1, material, true);
            }
            else
            {
                Slab(room, name, b0, b1, y0, Height, a0, a1, material, true);
            }
        }

        /// <summary>An empty root on layer Environment at a door's floor point on its wall's center plane.</summary>
        private static Transform DoorRoot(Transform room, string name, Vector3 position)
        {
            var root = new GameObject(name) { layer = PlaygroundBuilder.EnvironmentLayer };
            root.transform.SetParent(room, false);
            root.transform.localPosition = position;
            return root.transform;
        }

        /// <summary>
        /// Rule 3.11.2's casing: three collider-less <c>Frame.mat</c> bars 0.08 m wide, 0.02 m proud of the wall face toward
        /// <paramref name="facing"/>: <c>{prefix}CasingWest</c> and <c>East</c> on a wall along x, <c>{prefix}CasingSouth</c> and
        /// <c>North</c> on a wall along z, and <c>{prefix}CasingHead</c> over the opening.
        /// </summary>
        private static void Casing(Transform root, string prefix, bool alongX, float facing, Material frame)
        {
            var proud = facing * ((Wall / 2f) + (CasingDepth / 2f));
            var side = HouseSideWalls.OpeningHalfWidth + (HouseSideWalls.CasingWidth / 2f);
            var height = HouseSideWalls.OpeningHeight;
            var bar = HouseSideWalls.CasingWidth;
            var headY = height + (bar / 2f);
            var headLength = HouseSideWalls.CasingHalfWidth * 2f;
            if (alongX)
            {
                var sideSize = new Vector3(bar, height, CasingDepth);
                PlaygroundBuilder.Part(PrimitiveType.Cube, prefix + "CasingWest", root, new Vector3(-side, height / 2f, proud), sideSize, frame);
                PlaygroundBuilder.Part(PrimitiveType.Cube, prefix + "CasingEast", root, new Vector3(side, height / 2f, proud), sideSize, frame);
                PlaygroundBuilder.Part(PrimitiveType.Cube, prefix + "CasingHead", root, new Vector3(0f, headY, proud), new Vector3(headLength, bar, CasingDepth), frame);
            }
            else
            {
                var sideSize = new Vector3(CasingDepth, height, bar);
                PlaygroundBuilder.Part(PrimitiveType.Cube, prefix + "CasingSouth", root, new Vector3(proud, height / 2f, -side), sideSize, frame);
                PlaygroundBuilder.Part(PrimitiveType.Cube, prefix + "CasingNorth", root, new Vector3(proud, height / 2f, side), sideSize, frame);
                PlaygroundBuilder.Part(PrimitiveType.Cube, prefix + "CasingHead", root, new Vector3(proud, headY, 0f), new Vector3(CasingDepth, bar, headLength), frame);
            }
        }

        /// <summary>
        /// Rule 3.23.6: <c>DoorDogBedroom</c> at the east wall's center plane, built like rule 3.11.2's placeholders and never a
        /// <c>DoorStation</c>: <c>Leaf</c>, a fixed 0.05 m leaf with a collider that blocks the player and the focus ray, <c>Pull</c> on the
        /// hall side 0.12 m from the leaf's north edge, and the three casing bars on the hall face. The hall lies toward -x.
        /// </summary>
        private static void BuildDogDoor(Transform room, Vector3 position, Palette m)
        {
            var root = DoorRoot(room, "DoorDogBedroom", position);
            var half = HouseSideWalls.OpeningHalfWidth;
            var height = HouseSideWalls.OpeningHeight;
            var leaf = PlaygroundBuilder.Box(root, "Leaf", new Vector3(0f, height / 2f, 0f), new Vector3(LeafThickness, height, half * 2f), m.Door);
            PlaygroundBuilder.Shell(leaf);

            var pullX = -((LeafThickness / 2f) + (PullThickness / 2f));
            PlaygroundBuilder.Part(PrimitiveType.Cube, "Pull", root, new Vector3(pullX, PullHeight, half - PullInset), new Vector3(PullThickness, PullLength, PullThickness), m.Frame);
            Casing(root, string.Empty, false, -1f, m.Frame);
        }

        /// <summary>Rule 3.27: writes the console prefab and places every hall's runner, pictures, consoles and console dressing under the root <c>HallFurniture</c>.</summary>
        private static void BuildDressing(Scene scene, Palette m)
        {
            var root = new GameObject(FurnitureRootName);
            SceneManager.MoveGameObjectToScene(root, scene);
            var parent = root.transform;
            var console = ConsolePrefab(m);
            foreach (var (plan, consoles, pictures) in Dressings())
            {
                BuildRunner(parent, plan, m);
                for (var i = 0; i < pictures.Length; i++)
                {
                    var (side, along, width, height) = pictures[i];
                    var (point, inward) = WallPoint(plan, side, along);
                    HouseDecor.Framed(
                        parent, $"{plan.Root}Picture{i + 1}", DecorKind.PICTURE, plan.RoomId, point + (Vector3.up * HouseDecor.PictureHeightCenter), inward,
                        width, height, HouseDecor.PictureDepth, HouseDecor.PictureBorder, m.Canvas, m.Frame);
                }

                for (var i = 0; i < consoles.Length; i++)
                {
                    var (side, along) = consoles[i];
                    var (point, inward) = WallPoint(plan, side, along);
                    var name = $"{plan.Root}Console{i + 1}";
                    var rotation = Quaternion.LookRotation(-inward, Vector3.up);
                    var placed = Place(console, name, parent, scene, point + (inward * (ConsoleDepth / 2f)), rotation);
                    var top = placed.transform;
                    Candles(parent, name + "Candles", plan.RoomId, top.TransformPoint(new Vector3(-DressingOffset, ConsoleHeight, 0f)), rotation, m);
                    Trinket(parent, name + "Trinket", plan.RoomId, top.TransformPoint(new Vector3(0f, ConsoleHeight, 0f)), rotation, m);
                    Vase(parent, name + "Vase", plan.RoomId, top.TransformPoint(new Vector3(DressingOffset, ConsoleHeight, 0f)), rotation, m);
                }
            }
        }

        /// <summary>The floor point on a hall wall's face at <paramref name="along"/>, and the wall's normal into the hall.</summary>
        private static (Vector3 Point, Vector3 Inward) WallPoint(RoomPlan plan, WallSide side, float along) => side switch
        {
            WallSide.SOUTH => (new Vector3(along, 0f, plan.MinZ), Vector3.forward),
            WallSide.NORTH => (new Vector3(along, 0f, plan.MaxZ), Vector3.back),
            WallSide.WEST => (new Vector3(plan.MinX, 0f, along), Vector3.right),
            WallSide.EAST => (new Vector3(plan.MaxX, 0f, along), Vector3.left),
            _ => throw new System.ArgumentException($"No wall side {side}.", nameof(side)),
        };

        /// <summary>True when the hall runs along x, false when it runs along z.</summary>
        private static bool AlongX(RoomPlan plan) => plan.MaxX - plan.MinX >= plan.MaxZ - plan.MinZ;

        /// <summary>Rule 3.27: the hall's runner, one thin collider-less slab of cloth down the hall's middle, 0.5 m short of each end.</summary>
        private static void BuildRunner(Transform parent, RoomPlan plan, Palette m)
        {
            var alongX = AlongX(plan);
            var center = new Vector3((plan.MinX + plan.MaxX) / 2f, 0f, (plan.MinZ + plan.MaxZ) / 2f);
            var length = (alongX ? plan.MaxX - plan.MinX : plan.MaxZ - plan.MinZ) - (2f * RunnerInset);
            var size = alongX ? new Vector3(length, RugThickness, RunnerWidth) : new Vector3(RunnerWidth, RugThickness, length);
            var piece = Dressing(parent, plan.Root + "Runner", DecorKind.CARPET, plan.RoomId, center, Quaternion.identity);
            PlaygroundBuilder.Part(PrimitiveType.Cube, "Rug", piece, new Vector3(0f, RugThickness / 2f, 0f), size, m.Runner);
        }

        /// <summary>Three pillar candles of falling height with black wicks on a round bronze tray; no flame and no light.</summary>
        private static void Candles(Transform parent, string name, string roomId, Vector3 position, Quaternion rotation, Palette m)
        {
            const float tray = 0.015f;
            var piece = Dressing(parent, name, DecorKind.HALL_CANDLE, roomId, position, rotation);
            Cylinder(piece, "Tray", new Vector3(0f, tray / 2f, 0f), 0.26f, tray, m.Bronze);
            foreach (var (label, x, z, height) in new[] { ("Tall", -0.06f, 0.03f, 0.24f), ("Middle", 0.05f, 0.04f, 0.18f), ("Short", 0f, -0.06f, 0.12f) })
            {
                Cylinder(piece, "Candle" + label, new Vector3(x, tray + (height / 2f), z), 0.075f, height, m.Wax);
                Cylinder(piece, "Wick" + label, new Vector3(x, tray + height + 0.008f, z), 0.006f, 0.016f, m.Soot);
            }
        }

        /// <summary>A stone vase with a narrow neck holding three leafy stems; its top stays below the pictures hung over the console.</summary>
        private static void Vase(Transform parent, string name, string roomId, Vector3 position, Quaternion rotation, Palette m)
        {
            var piece = Dressing(parent, name, DecorKind.HALL_VASE, roomId, position, rotation);
            Cylinder(piece, "Body", new Vector3(0f, 0.13f, 0f), 0.18f, 0.26f, m.Stone);
            Cylinder(piece, "Neck", new Vector3(0f, 0.29f, 0f), 0.09f, 0.06f, m.Stone);
            foreach (var (label, x, z, height) in new[] { ("West", -0.025f, 0f, 0.16f), ("Middle", 0f, 0.015f, 0.2f), ("East", 0.025f, -0.01f, 0.14f) })
            {
                Cylinder(piece, "Stem" + label, new Vector3(x, 0.32f + (height / 2f), z), 0.008f, height, m.Foliage);
                PlaygroundBuilder.Part(PrimitiveType.Sphere, "Leaves" + label, piece, new Vector3(x, 0.32f + height, z), Vector3.one * 0.08f, m.Foliage);
            }
        }

        /// <summary>A stack of two books with a bronze orb on top and a small keepsake box beside them.</summary>
        private static void Trinket(Transform parent, string name, string roomId, Vector3 position, Quaternion rotation, Palette m)
        {
            var piece = Dressing(parent, name, DecorKind.HALL_TRINKET, roomId, position, rotation);
            Cube(piece, "BookLower", new Vector3(0f, 0.02f, 0f), new Vector3(0.24f, 0.04f, 0.17f), m.Fabric);
            Cube(piece, "BookUpper", new Vector3(0.01f, 0.06f, -0.005f), new Vector3(0.21f, 0.04f, 0.15f), m.Canvas);
            PlaygroundBuilder.Part(PrimitiveType.Sphere, "Orb", piece, new Vector3(0f, 0.115f, 0f), Vector3.one * 0.07f, m.Bronze);
            Cube(piece, "Box", new Vector3(0.2f, 0.03f, 0.03f), new Vector3(0.08f, 0.06f, 0.06f), m.DarkWood);
        }

        /// <summary>A collider-less dressing root under <c>HallFurniture</c> holding <see cref="DecorAuthoring"/> of its kind in its hall.</summary>
        private static Transform Dressing(Transform parent, string name, DecorKind kind, string roomId, Vector3 position, Quaternion rotation)
        {
            var piece = new GameObject(name);
            piece.transform.SetParent(parent, false);
            piece.transform.SetPositionAndRotation(position, rotation);
            piece.AddComponent<DecorAuthoring>().Configure(kind, roomId);
            return piece.transform;
        }

        /// <summary>
        /// Rule 3.27: <c>HallConsole.prefab</c>, a console table 1.4 by 0.4 m and 0.85 m high: a dark wood top, an apron with two
        /// drawer fronts and bronze knobs on its front (local -z), four legs and a low shelf. Its one collider fills its bounds.
        /// </summary>
        private static GameObject ConsolePrefab(Palette m)
        {
            var collider = (new Vector3(0f, ConsoleHeight / 2f, 0f), new Vector3(ConsoleLength, ConsoleHeight, ConsoleDepth));
            var top = (new Vector3(0f, ConsoleHeight, 0f), new Vector2(ConsoleLength, ConsoleDepth));
            return FurnitureAsset(ConsolePrefabName, FurnitureKind.HALL_CONSOLE, collider, top, root =>
            {
                Cube(root, "Top", new Vector3(0f, ConsoleHeight - (ConsoleTop / 2f), 0f), new Vector3(ConsoleLength, ConsoleTop, ConsoleDepth), m.DarkWood);
                var apronY = ConsoleHeight - ConsoleTop - (ApronHeight / 2f);
                Cube(root, "Apron", new Vector3(0f, apronY, 0f), new Vector3(ConsoleLength - (2f * ConsoleLeg), ApronHeight, ConsoleDepth - (2f * ConsoleLeg)), m.DarkWood);
                var legX = (ConsoleLength - ConsoleLeg) / 2f;
                var legZ = (ConsoleDepth - ConsoleLeg) / 2f;
                var legHeight = ConsoleHeight - ConsoleTop;
                foreach (var (label, x, z) in new[] { ("FrontWest", -legX, -legZ), ("FrontEast", legX, -legZ), ("BackWest", -legX, legZ), ("BackEast", legX, legZ) })
                {
                    Cube(root, "Leg" + label, new Vector3(x, legHeight / 2f, z), new Vector3(ConsoleLeg, legHeight, ConsoleLeg), m.DarkWood);
                }

                Cube(root, "Shelf", new Vector3(0f, ShelfHeight, 0f), new Vector3(ConsoleLength - (2f * ConsoleLeg), ShelfThickness, ConsoleDepth - (2f * ConsoleLeg)), m.Wood);
                var front = -((ConsoleDepth / 2f) - ConsoleLeg) - (DrawerThickness / 2f);
                foreach (var (label, x) in new[] { ("West", (-DrawerWidth / 2f) - 0.02f), ("East", (DrawerWidth / 2f) + 0.02f) })
                {
                    Cube(root, "Drawer" + label, new Vector3(x, apronY, front), new Vector3(DrawerWidth, DrawerHeight, DrawerThickness), m.Wood);
                    PlaygroundBuilder.Part(PrimitiveType.Sphere, "Knob" + label, root, new Vector3(x, apronY, front - (KnobDiameter / 2f)), Vector3.one * KnobDiameter, m.Bronze);
                }
            });
        }

        /// <summary>Rule 3.18.5: each hall's downlights in one line down its middle under <c>Lighting/&lt;Root&gt;</c>, pitched 4 m along x and 2 m along z.</summary>
        private static void BuildLights(Transform lighting, Palette m)
        {
            foreach (var plan in Plans())
            {
                var group = new GameObject(plan.Root).transform;
                group.SetParent(lighting, false);
                var alongX = AlongX(plan);
                var (a0, a1) = alongX ? (plan.MinX, plan.MaxX) : (plan.MinZ, plan.MaxZ);
                var cross = alongX ? (plan.MinZ + plan.MaxZ) / 2f : (plan.MinX + plan.MaxX) / 2f;
                var pitch = alongX ? LightPitchX : LightPitchZ;
                var count = Mathf.FloorToInt((a1 - a0 - (2f * LightClearance)) / pitch) + 1;
                var first = ((a0 + a1) / 2f) - (pitch * (count - 1) / 2f);
                for (var i = 0; i < count; i++)
                {
                    var along = first + (pitch * i);
                    var position = alongX ? new Vector3(along, Height - RecessDepth, cross) : new Vector3(cross, Height - RecessDepth, along);
                    HouseLighting.Downlight(group, $"{plan.Root}Downlight{i + 1:00}", position, m.Emissive);
                }
            }
        }

        /// <summary>Places an instance of <paramref name="prefab"/> named <paramref name="name"/>; its furniture label is set to the same text.</summary>
        private static GameObject Place(GameObject prefab, string name, Transform root, Scene scene, Vector3 position, Quaternion rotation)
        {
            var piece = (GameObject)PrefabUtility.InstantiatePrefab(prefab, scene);
            piece.name = name;
            piece.transform.SetParent(root, false);
            piece.transform.SetPositionAndRotation(position, rotation);
            var furniture = piece.GetComponent<FurnitureAuthoring>();
            if (furniture != null)
            {
                var authoring = new SerializedObject(furniture);
                authoring.FindProperty("label").stringValue = name;
                authoring.ApplyModifiedPropertiesWithoutUndo();
            }

            return piece;
        }

        /// <summary>
        /// Writes <c>Assets/Prefabs/House/&lt;name&gt;.prefab</c>: a static root on layer Environment with one BoxCollider, <c>FurnitureAuthoring</c>
        /// with its top surface, and collider-less parts (docs/specs/14-furniture.md rule 3.1).
        /// </summary>
        private static GameObject FurnitureAsset(string name, FurnitureKind kind, (Vector3 Center, Vector3 Size) collider, (Vector3 Center, Vector2 Size) top, System.Action<Transform> parts)
        {
            var root = new GameObject(name) { layer = PlaygroundBuilder.EnvironmentLayer };
            try
            {
                var box = root.AddComponent<BoxCollider>();
                box.center = collider.Center;
                box.size = collider.Size;
                root.AddComponent<FurnitureAuthoring>().Configure(kind, name, top.Center, top.Size);
                parts(root.transform);
                foreach (var t in root.GetComponentsInChildren<Transform>(true))
                {
                    t.gameObject.isStatic = true;
                }

                Directory.CreateDirectory(PrefabFolder);
                return PrefabUtility.SaveAsPrefabAsset(root, $"{PrefabFolder}/{name}.prefab");
            }
            finally
            {
                Object.DestroyImmediate(root);
            }
        }

        private static void DestroyChild(Transform parent, string name)
        {
            var old = parent.Find(name);
            if (old != null)
            {
                Object.DestroyImmediate(old.gameObject);
            }
        }

        private static void Cube(Transform root, string name, Vector3 center, Vector3 size, Material material) =>
            PlaygroundBuilder.Part(PrimitiveType.Cube, name, root, center, size, material);

        /// <summary>A cylinder of <paramref name="diameter"/> and <paramref name="height"/>; the primitive is 2 units tall, so its y scale is half the height.</summary>
        private static void Cylinder(Transform root, string name, Vector3 center, float diameter, float height, Material material) =>
            PlaygroundBuilder.Part(PrimitiveType.Cylinder, name, root, center, new Vector3(diameter, height / 2f, diameter), material);

        /// <summary>A box with a collider on layer <c>Environment</c> spanning the given bounds; walls and ceilings cast shadows.</summary>
        private static void Slab(Transform parent, string name, float x0, float x1, float y0, float y1, float z0, float z1, Material material, bool shell)
        {
            var center = new Vector3((x0 + x1) / 2f, (y0 + y1) / 2f, (z0 + z1) / 2f);
            var size = new Vector3(x1 - x0, y1 - y0, z1 - z0);
            var box = PlaygroundBuilder.Box(parent, name, center, size, material);
            if (shell)
            {
                PlaygroundBuilder.Shell(box);
            }
        }

        /// <summary>A material from <c>Assets/Art/Placeholder</c>, loaded as it is; throws when it is missing.</summary>
        private static Material Placeholder(string name)
        {
            var path = $"{PlaygroundBuilder.ArtFolder}/{name}.mat";
            var material = AssetDatabase.LoadAssetAtPath<Material>(path);
            if (material == null)
            {
                throw new System.InvalidOperationException($"{path} is missing; rebuild the playground and the house first.");
            }

            return material;
        }

        /// <summary><c>HallRunner.mat</c>, the runners' deep red cloth, created only when its asset is missing.</summary>
        private static Material RunnerMaterial()
        {
            var existing = AssetDatabase.LoadAssetAtPath<Material>($"{PlaygroundBuilder.ArtFolder}/{RunnerMaterialName}.mat");
            return existing != null ? existing : PlaygroundBuilder.LitMaterial(RunnerMaterialName, PlaygroundBuilder.Hex(RunnerColor));
        }

        /// <summary>The halls' materials, loaded once per build.</summary>
        private sealed class Palette
        {
            internal Palette()
            {
                Grid = Placeholder("Grid");
                Wall = Placeholder("Wall");
                Door = Placeholder("Door");
                Frame = Placeholder("Frame");
                Canvas = Placeholder("Canvas");
                Wood = Placeholder("Wood");
                DarkWood = Placeholder("DarkWood");
                Bronze = Placeholder("Bronze");
                Soot = Placeholder("Soot");
                Stone = Placeholder("Stone");
                Wax = Placeholder("LampShade");
                Foliage = Placeholder("Foliage");
                Fabric = Placeholder("Fabric");
                Emissive = Placeholder(HouseLighting.EmissiveName);
                Runner = RunnerMaterial();
            }

            internal Material Grid { get; }

            internal Material Wall { get; }

            internal Material Door { get; }

            internal Material Frame { get; }

            internal Material Canvas { get; }

            internal Material Wood { get; }

            internal Material DarkWood { get; }

            internal Material Bronze { get; }

            internal Material Soot { get; }

            internal Material Stone { get; }

            /// <summary><c>LampShade.mat</c>'s pale cream, for the candles' wax.</summary>
            internal Material Wax { get; }

            internal Material Foliage { get; }

            internal Material Fabric { get; }

            /// <summary><c>HouseEmissive.mat</c>, for the downlights' trims.</summary>
            internal Material Emissive { get; }

            internal Material Runner { get; }
        }
    }
}
