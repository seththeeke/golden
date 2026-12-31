using System.Collections.Generic;
using System.Linq;
using Golden.Presentation.Equipment;
using Golden.Runtime.Architecture;
using Golden.Runtime.Furniture;
using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.SceneManagement;

namespace Golden.Editor
{
    /// <summary>
    /// Builds the kids' wing of docs/specs/23-house-graybox.md rule 3.30: the boy's bedroom, the girl's bedroom and the Jack and Jill
    /// bath. Each room's shell (the walls it owns by rule 3.23.3, its floor, its ceiling and its windows) stands under
    /// <c>House/&lt;Root&gt;</c>, its furniture and dressing under the root <c>&lt;Root&gt;Furniture</c>, and its downlights under
    /// <c>Lighting/&lt;Root&gt;</c>. The boy's south wall belongs to the east hall and the girl's south wall west of x 22.9 to the north
    /// hall; the boy's room owns the wall it shares with the girl's room, and the bath owns its whole west wall with both doors.
    /// </summary>
    /// <remarks>Runs after <c>House</c> and <c>Lighting</c> exist and after <see cref="HouseLighting.Build"/> has made <c>HouseEmissive.mat</c>, before <c>HouseTrim.Build</c>.</remarks>
    internal static class HouseKids
    {
        /// <summary>Rule 3.23.2: the boy's bedroom's room id.</summary>
        internal const string BoyRoom = "house-kid-boy";

        /// <summary>Rule 3.23.2: the girl's bedroom's room id.</summary>
        internal const string GirlRoom = "house-kid-girl";

        /// <summary>Rule 3.23.2: the Jack and Jill bath's room id.</summary>
        internal const string BathRoom = "house-kids-bath";

        /// <summary>Each room's furniture root is its shell root's name with this suffix.</summary>
        internal const string FurnitureSuffix = "Furniture";

        /// <summary>The name of the dev hammer's model under <c>HeroHammer</c>.</summary>
        internal const string HammerModelName = "HammerModel";

        private const string HouseName = "House";

        private const float Wall = 0.2f;
        private const float Height = 3.6576f;

        /// <summary>The gap left between a piece's back and the wall it stands against, clear of the 0.019 m baseboard.</summary>
        private const float WallGap = 0.025f;

        // Rule 3.23.2: the interiors.
        private const float BoyWest = 24.2f;
        private const float BoyEast = 33.3f;
        private const float BoySouth = 4.4f;
        private const float BoyNorth = 13.4f;
        private const float GirlWest = 15.4f;
        private const float GirlEast = 33.3f;
        private const float GirlSouth = 13.6f;
        private const float GirlNorth = 21.0f;
        private const float BathWest = 33.5f;
        private const float BathEast = 39.5f;
        private const float BathSouth = 9.6f;
        private const float BathNorth = 17.2f;

        /// <summary>Rule 3.23.2: the north hall's east interior edge; the girl's south wall west of it is the hall's.</summary>
        private const float HallNorthEast = 22.9f;

        // Rule 3.23.5: the doors' centers along their walls.
        private const float BoyDoorX = 26.0f;
        private const float GirlDoorX = 17.5f;
        private const float BathBoyDoorZ = 11.5f;
        private const float BathGirlDoorZ = 15.3f;

        // Rule 3.11.2: the openings and their casing bars.
        private const float OpeningHalfWidth = HouseSideWalls.OpeningHalfWidth;
        private const float OpeningHeight = HouseSideWalls.OpeningHeight;
        private const float CasingWidth = HouseSideWalls.CasingWidth;
        private const float CasingDepth = 0.02f;

        // Rules 3.4.4 and 3.22.4: floor-to-ceiling windows from 0.15 to 3.45 m, 12 ft wide, framed like the kitchen's.
        private const float Sill = 0.15f;
        private const float Head = 3.45f;
        private const float WindowHalfWidth = 1.8f;
        private const float TransomHeight = 2.6f;
        private const int WindowMullions = 3;
        private const float FrameBar = 0.06f;
        private const float FrameDepth = 0.1f;
        private const float GlassThickness = 0.02f;
        private const float BoyWindowZ = 7.0f;
        private const float GirlWestWindowZ = 17.3f;

        // The girl's floor-to-ceiling window in her own east wall north of the bath (z 17.4 to 21.0), 2.4 m wide.
        private const float GirlEastWindowZ = 19.2f;
        private const float GirlEastWindowHalfWidth = 1.2f;
        private const int GirlEastWindowMullions = 2;

        // The bath's two high windows, one in its east wall between the vanity and the shower, one in its south wall west of the tub.
        private const float BathEastWindowZ = 14.9f;
        private const float BathSouthWindowX = 36.2f;
        private const float BathWindowHalfWidth = 0.6f;
        private const float BathWindowSill = 2.3f;
        private const float BathWindowHead = 3.3f;

        /// <summary>A window or door in a wall that runs along z is turned so its local x runs along the wall.</summary>
        private const float AlongZYaw = 90f;

        // Rule 3.18.5: downlights 0.02 m below the ceiling on a 4 by 2 m grid, at least 0.6 m from every wall.
        private const float RecessDepth = 0.02f;
        private const float ColumnSpacing = 4f;
        private const float RowSpacing = 2f;
        private const float WallClearance = 0.6f;

        // Rule 3.30.1: a generous queen bed, its headboard at local +z: a platform 1.7 by 2.15 m, the mattress top at 0.62 m.
        private const float PlatformWidth = 1.7f;
        private const float PlatformLength = 2.15f;
        private const float PlatformTop = 0.35f;
        private const float PlinthHeight = 0.08f;
        private const float MattressWidth = 1.55f;
        private const float MattressLength = 2.05f;
        private const float MattressTop = 0.62f;
        private const float MattressHeadGap = 0.02f;
        private const float HeadboardWidth = 1.8f;
        private const float HeadboardHeight = 1.25f;
        private const float HeadboardDepth = 0.08f;
        private const float BedDepth = PlatformLength + HeadboardDepth;

        // The nightstands either side of each bed and the lamps on them.
        private const float NightstandWidth = 0.55f;
        private const float NightstandHeight = 0.6f;
        private const float NightstandDepth = 0.45f;
        private const float NightstandGap = 0.08f;
        private const float LampHeight = 0.6f;
        private const float LampShade = 0.36f;

        // The dressers: 1.6 m long, 0.95 m high, two columns of three drawers.
        private const float DresserLength = 1.6f;
        private const float DresserHeight = 0.95f;
        private const float DresserDepth = 0.5f;

        // The desks and their chairs.
        private const float DeskWidth = 1.4f;
        private const float DeskHeight = 0.76f;
        private const float DeskDepth = 0.65f;
        private const float ChairSide = 0.5f;
        private const float ChairHeight = 0.92f;
        private const float SeatHeight = 0.46f;
        private const float ChairGap = 0.05f;

        // Rule 3.30.1: the built-in closets, 0.6 m deep and 2.4 m high, with sliding doors on two tracks.
        private const float ClosetDepth = 0.6f;
        private const float ClosetHeight = 2.4f;
        private const float ClosetBoard = 0.03f;
        private const float ClosetPlinth = 0.08f;
        private const float ClosetDoorTarget = 1.2f;

        // The rugs.
        private const float RugThickness = 0.015f;
        private const float RugBorder = 0.2f;

        // Board sizes shared by the case pieces.
        private const float CaseTop = 0.04f;
        private const float FrontThickness = 0.02f;

        // The boy's room: the bed against the west wall, the closet and the dresser on the north wall, the desk on the south wall.
        private const float BoyBedZ = 8.6f;
        private const float BoyClosetX = 26.6f;
        private const float BoyClosetLength = 4.0f;
        private const float BoyDresserX = 30.4f;
        private const float BoyDeskX = 29.2f;
        private const float BoyRugX = 29.2f;

        // Rule 3.30.2: the hero props.
        private const float BoyShieldX = 31.6f;
        private const float BoyShieldY = 1.75f;
        private const float BoyShelfZ = 11.6f;
        private const float BoyShelfY = 1.5f;
        private const float ShelfLength = 0.9f;
        private const float ShelfDepth = 0.28f;
        private const float ShelfThickness = 0.03f;
        private const float PedestalX = 32.85f;
        private const float PedestalZ = 4.95f;
        private const float PedestalSide = 0.45f;
        private const float PedestalHeight = 0.9f;
        private const float HammerScale = 1.5f;
        private const float HammerHeadRest = 0.2f;
        private const float HammerYaw = 30f;
        private const float DresserPropOffset = 0.45f;
        private const float DeskPropOffset = 0.45f;

        // The girl's room: the desk, the bed and nightstands, the dresser and the closet along the south wall, west to east; the closet
        // stands in the south-east corner clear of the bath door's 1.2 m zone.
        private const float GirlBedX = 27.2f;
        private const float GirlDresserX = 29.8f;
        private const float GirlDeskX = 24.8f;
        private const float GirlClosetX = 32.05f;
        private const float GirlClosetLength = 2.4f;
        private const float GirlRugZ = 16.6f;

        // Rule 3.30.3 (revised 2026-12-31): the studio's continuous L of desks, the north run wall to wall, the west run from z 14.4 to the
        // north run's front edge, 0.76 m high and 0.7 m deep, on drawer pedestals about 2.2 m apart.
        private const float StudioDeskHeight = 0.76f;
        private const float StudioDeskDepth = 0.7f;
        private const float StudioWestStart = 14.4f;
        private const float PedestalSpacing = 2.2f;
        private const float PedestalWidth = 0.45f;
        private const float PedestalBack = 0.04f;

        // The studio's stools, its floor-to-ceiling supply shelves on the south wall east of the door, and its free-standing pieces.
        private const float StoolDiameter = 0.4f;
        private const float StoolHeight = 0.62f;
        private const float StoolStandoff = 0.3f;
        private const float ShelfUnitLength = 1.75f;
        private const float ShelfUnitHeight = 3.45f;
        private const float ShelfUnitDepth = 0.4f;
        private const float ShelfPitch = 0.49f;
        private const float ShelfRunWest = 18.25f;
        private const float ShelfUnitGap = 0.1f;
        private const float CraftTableX = 19.6f;
        private const float CraftTableZ = 16.6f;
        private const float CraftTableLength = 1.8f;
        private const float CraftTableHeight = 0.74f;
        private const float CraftTableDepth = 0.9f;
        private const float EaselZ = 18.9f;
        private const float EaselWidth = 0.7f;
        private const float EaselHeight = 1.85f;
        private const float EaselDepth = 0.65f;
        private const float EaselTurn = 15f;
        private const float StationX = 23.0f;
        private const float StationZ = 16.6f;
        private const float StationLength = 1.2f;
        private const float StationHeight = 0.95f;
        private const float StationDepth = 0.6f;
        private const float BasketDiameter = 0.42f;
        private const float BasketHeight = 0.3f;
        private const float BoltBinDiameter = 0.5f;
        private const float BoltBinHeight = 0.5f;
        private const float BoltBinX = 15.9f;
        private const float BoltBinZ = 14.05f;

        // Rule 3.30.4 (revised 2026-12-31): the bath's fixtures at full adult size.
        private const float TubLength = 1.8f;
        private const float TubWidth = 0.85f;
        private const float TubHeight = 0.58f;
        private const float CurtainRodY = 2.0f;
        private const float VanityZ = 12.6f;
        private const float VanityWidth = 2.6f;
        private const float VanityDepth = 0.56f;
        private const float VanityCabinet = 0.82f;
        private const float VanityCounter = 0.04f;
        private const float MirrorY = 1.6f;
        private const float MirrorWidth = 0.95f;
        private const float MirrorHeight = 1.0f;
        private const float ShowerSide = 1.2f;
        private const float ShowerTray = 0.06f;
        private const float ShowerGlassHeight = 2.0f;
        private const float ShowerGlass = 0.01f;
        private const float ShowerCladding = 0.01f;
        private const float ShowerDoorWidth = 0.6f;
        private const float ToiletX = 36.0f;
        private const float LinenX = 34.05f;
        private const float LinenWidth = 0.9f;
        private const float LinenHeight = 2.2f;
        private const float LinenDepth = 0.45f;
        private const float LinenDoorHeight = 1.0f;
        private const float TowelBarY = 1.2f;
        private const float TowelBarLength = 0.66f;
        private const float TowelBarStandoff = 0.07f;

        /// <summary>Rule 3.30.1: the boy's bedroom, with the east hall's door on its south wall and the bath's door on its east wall.</summary>
        [Unity.Scripting.LifecycleManagement.NoAutoStaticsCleanup]
        internal static readonly RoomPlan Boy = new RoomPlan(
            BoyRoom, "Boy's Bedroom", "KidBoy", BoyWest, BoyEast, BoySouth, BoyNorth, Height, false,
            new[]
            {
                new RoomDoorGap(WallSide.SOUTH, BoyDoorX, HouseSideWalls.CasingHalfWidth),
                new RoomDoorGap(WallSide.EAST, BathBoyDoorZ, HouseSideWalls.CasingHalfWidth),
            });

        /// <summary>Rule 3.30.1: the girl's bedroom, with the north hall's door on its south wall and the bath's door on its east wall.</summary>
        [Unity.Scripting.LifecycleManagement.NoAutoStaticsCleanup]
        internal static readonly RoomPlan Girl = new RoomPlan(
            GirlRoom, "Girl's Bedroom", "KidGirl", GirlWest, GirlEast, GirlSouth, GirlNorth, Height, false,
            new[]
            {
                new RoomDoorGap(WallSide.SOUTH, GirlDoorX, HouseSideWalls.CasingHalfWidth),
                new RoomDoorGap(WallSide.EAST, BathGirlDoorZ, HouseSideWalls.CasingHalfWidth),
            });

        /// <summary>Rule 3.30.4: the Jack and Jill bath, with both bedrooms' doors in its west wall.</summary>
        [Unity.Scripting.LifecycleManagement.NoAutoStaticsCleanup]
        internal static readonly RoomPlan Bath = new RoomPlan(
            BathRoom, "Jack and Jill Bath", "KidsBath", BathWest, BathEast, BathSouth, BathNorth, Height, false,
            new[]
            {
                new RoomDoorGap(WallSide.WEST, BathBoyDoorZ, HouseSideWalls.CasingHalfWidth),
                new RoomDoorGap(WallSide.WEST, BathGirlDoorZ, HouseSideWalls.CasingHalfWidth),
            });

        /// <summary>Rule 3.30.2: the girl's north wall windows' centers along x, west first.</summary>
        [Unity.Scripting.LifecycleManagement.NoAutoStaticsCleanup]
        private static readonly float[] GirlNorthWindowX = { 18.5f, 24.3f, 30.1f };

        /// <summary>Rule 3.30.2: the hero posters: wall, center along it, center height, width and height. Each clears the doors' casings, the furniture under it and the wall ends.</summary>
        [Unity.Scripting.LifecycleManagement.NoAutoStaticsCleanup]
        private static readonly (WallSide Side, float Along, float Y, float Width, float Height)[] BoyPosters =
        {
            (WallSide.SOUTH, 27.6f, 1.9f, 0.8f, 1.2f),
            (WallSide.SOUTH, BoyDeskX, 1.95f, 1.0f, 1.0f),
            (WallSide.WEST, 5.6f, 1.9f, 0.8f, 1.1f),
            (WallSide.WEST, BoyBedZ, 2.4f, 1.2f, 0.8f),
            (WallSide.NORTH, BoyDresserX, 2.1f, 1.0f, 1.0f),
        };

        /// <summary>Rule 3.30.3: the colour-splash posters, as <see cref="BoyPosters"/>; the north wall's hang between its windows, above the desk run's supplies.</summary>
        [Unity.Scripting.LifecycleManagement.NoAutoStaticsCleanup]
        private static readonly (WallSide Side, float Along, float Y, float Width, float Height)[] GirlPosters =
        {
            (WallSide.SOUTH, 16.2f, 2.0f, 0.7f, 1.0f),
            (WallSide.SOUTH, 22.9f, 1.95f, 0.8f, 1.1f),
            (WallSide.NORTH, 21.4f, 2.45f, 0.8f, 0.9f),
            (WallSide.NORTH, 27.2f, 2.2f, 1.0f, 1.4f),
            (WallSide.SOUTH, GirlDeskX, 1.75f, 1.0f, 0.8f),
        };

        /// <summary>Rule 3.30.3: the free-standing yarn baskets' floor centers (x, z); two more stand under the north desk run's knee spaces.</summary>
        [Unity.Scripting.LifecycleManagement.NoAutoStaticsCleanup]
        private static readonly Vector2[] Baskets = { new Vector2(22.15f, 14.05f), new Vector2(22.65f, 14.05f), new Vector2(20.4f, 17.6f) };

        /// <summary>Rule 3.30.3: the centers along x of the supply clusters on the north desk run, west first, each about 1.5 m wide.</summary>
        [Unity.Scripting.LifecycleManagement.NoAutoStaticsCleanup]
        private static readonly float[] NorthSupplyX = { 17.3f, 19.4f, 21.4f, 23.4f, 25.4f, 27.4f, 29.4f, 31.6f };

        /// <summary>Rule 3.30.3: the centers along z of the supply clusters on the west desk run, south first.</summary>
        [Unity.Scripting.LifecycleManagement.NoAutoStaticsCleanup]
        private static readonly float[] WestSupplyZ = { 15.2f, 17.3f, 19.3f };

        /// <summary>Rule 3.30.3: the stools at the desk run, each a wall and a center along it.</summary>
        [Unity.Scripting.LifecycleManagement.NoAutoStaticsCleanup]
        private static readonly (WallSide Side, float Along)[] Stools =
        {
            (WallSide.NORTH, 19.4f),
            (WallSide.NORTH, 24.3f),
            (WallSide.NORTH, 29.4f),
            (WallSide.WEST, 17.3f),
        };

        /// <summary>Rule 3.30.3: the studio's three rugs, none overlapping: name, center (x, z), size (x, z), base and border colours by <c>Splash</c> index.</summary>
        [Unity.Scripting.LifecycleManagement.NoAutoStaticsCleanup]
        private static readonly (string Name, Vector2 Center, Vector2 Size, int Base, int Border)[] StudioRugs =
        {
            ("StudioRugNorth", new Vector2(24.0f, 20.175f), new Vector2(17.0f, 1.55f), 1, 0),
            ("StudioRugWest", new Vector2(16.375f, 17.05f), new Vector2(1.85f, 4.3f), 3, 2),
            ("StudioRugCenter", new Vector2(20.7f, 17.125f), new Vector2(6.4f, 4.25f), 0, 4),
        };

        /// <summary>Replaces the three rooms' shells under <c>House</c>, their furniture roots and their downlights.</summary>
        internal static void Build(Scene scene)
        {
            var house = Root(scene, HouseName);
            var lighting = Root(scene, PlaygroundBuilder.LightingName);
            foreach (var plan in Plans())
            {
                var oldShell = house.transform.Find(plan.Root);
                if (oldShell != null)
                {
                    Object.DestroyImmediate(oldShell.gameObject);
                }

                var oldLights = lighting.transform.Find(plan.Root);
                if (oldLights != null)
                {
                    Object.DestroyImmediate(oldLights.gameObject);
                }

                foreach (var old in scene.GetRootGameObjects().Where(go => go.name == plan.Root + FurnitureSuffix))
                {
                    Object.DestroyImmediate(old);
                }
            }

            var m = new Palette();
            BoyShell(Room(house.transform, Boy.Root), m);
            GirlShell(Room(house.transform, Girl.Root), m);
            BathShell(Room(house.transform, Bath.Root), m);

            var boy = NewRoot(scene, Boy.Root + FurnitureSuffix);
            BoyFurniture(boy, m);
            var girl = NewRoot(scene, Girl.Root + FurnitureSuffix);
            GirlFurniture(girl, m);
            var bath = NewRoot(scene, Bath.Root + FurnitureSuffix);
            BathFurniture(bath, m);
            foreach (var root in new[] { boy, girl, bath })
            {
                MarkStatic(root);
            }

            foreach (var plan in Plans())
            {
                Downlights(lighting.transform, plan, m.Trim);
            }
        }

        private static RoomPlan[] Plans() => new[] { Boy, Girl, Bath };

        /// <summary>
        /// The boy's shell: the floor and ceiling, the west wall, the north wall it shares with the girl's room, and the east wall
        /// south of the bath around its floor-to-ceiling window. The south wall is the east hall's.
        /// </summary>
        private static void BoyShell(Transform room, Palette m)
        {
            var p = Boy;
            var bathOuterSouth = Bath.MinZ - Wall;
            Slab(room, "Floor", p.MinX - Wall, p.MaxX, -Wall, 0f, p.MinZ, p.MaxZ + Wall, m.Grid, false);
            Slab(room, "Ceiling", p.MinX - Wall, p.MaxX + Wall, Height, Height + Wall, p.MinZ, p.MaxZ + Wall, m.Wall, true);
            Slab(room, "WallWest", p.MinX - Wall, p.MinX, 0f, Height, p.MinZ, p.MaxZ, m.Wall, true);
            Slab(room, "WallNorth", p.MinX - Wall, p.MaxX, 0f, Height, p.MaxZ, p.MaxZ + Wall, m.Wall, true);
            WallRun(room, "WallEast", false, p.MinZ, bathOuterSouth, p.MaxX, p.MaxX + Wall, new[] { WindowGap(BoyWindowZ) }, m.Wall);
            Window(room, "BoyWindowEast", new Vector3(p.MaxX + (Wall / 2f), 0f, BoyWindowZ), false, 2f * WindowHalfWidth, Sill, Head, WindowMullions, true, m);
        }

        /// <summary>
        /// The girl's shell: the floor and ceiling, the west and north walls around their floor-to-ceiling windows, her own exterior east
        /// wall north of the bath (z 17.4 to 21.0) around its window, and the short piece of the south wall between the north hall and the
        /// boy's room. South of z 17.4 her east wall is the bath's west wall; her north wall and ceiling run on to x 33.5 and close the
        /// north-east corner.
        /// </summary>
        private static void GirlShell(Transform room, Palette m)
        {
            var p = Girl;
            Slab(room, "Floor", p.MinX - Wall, p.MaxX, -Wall, 0f, p.MinZ, p.MaxZ + Wall, m.Grid, false);
            Slab(room, "Ceiling", p.MinX - Wall, p.MaxX + Wall, Height, Height + Wall, p.MinZ, p.MaxZ + Wall, m.Wall, true);
            WallRun(room, "WallWest", false, p.MinZ, p.MaxZ, p.MinX - Wall, p.MinX, new[] { WindowGap(GirlWestWindowZ) }, m.Wall);
            WallRun(room, "WallNorth", true, p.MinX - Wall, p.MaxX + Wall, p.MaxZ, p.MaxZ + Wall, GirlNorthWindowX.Select(WindowGap).ToArray(), m.Wall);
            var eastGap = (Center: GirlEastWindowZ, HalfWidth: GirlEastWindowHalfWidth, Bottom: Sill, Top: Head);
            WallRun(room, "WallEast", false, Bath.MaxZ + Wall, p.MaxZ, p.MaxX, p.MaxX + Wall, new[] { eastGap }, m.Wall);
            Window(room, "GirlWindowEast", new Vector3(p.MaxX + (Wall / 2f), 0f, GirlEastWindowZ), false, 2f * GirlEastWindowHalfWidth, Sill, Head, GirlEastWindowMullions, true, m);
            Slab(room, "WallSouth", HallNorthEast, Boy.MinX - Wall, 0f, Height, p.MinZ - Wall, p.MinZ, m.Wall, true);

            Window(room, "GirlWindowWest", new Vector3(p.MinX - (Wall / 2f), 0f, GirlWestWindowZ), false, 2f * WindowHalfWidth, Sill, Head, WindowMullions, true, m);
            for (var i = 0; i < GirlNorthWindowX.Length; i++)
            {
                Window(room, $"GirlWindowNorth{i + 1}", new Vector3(GirlNorthWindowX[i], 0f, p.MaxZ + (Wall / 2f)), true, 2f * WindowHalfWidth, Sill, Head, WindowMullions, true, m);
            }
        }

        /// <summary>
        /// The bath's shell: the floor and ceiling, the whole west wall (z 9.4 to 17.4, closing both west corners) with both empty door
        /// openings and their casings on both faces, the exterior north wall, and the exterior south and east walls each around a high
        /// window above the fixtures.
        /// </summary>
        private static void BathShell(Transform room, Palette m)
        {
            var p = Bath;
            Slab(room, "Floor", p.MinX - Wall, p.MaxX + Wall, -Wall, 0f, p.MinZ - Wall, p.MaxZ + Wall, m.Grid, false);
            Slab(room, "Ceiling", p.MinX - Wall, p.MaxX + Wall, Height, Height + Wall, p.MinZ - Wall, p.MaxZ + Wall, m.Wall, true);
            WallRun(room, "WallWest", false, p.MinZ - Wall, p.MaxZ + Wall, p.MinX - Wall, p.MinX, new[] { DoorGap(BathBoyDoorZ), DoorGap(BathGirlDoorZ) }, m.Wall);
            WallRun(room, "WallSouth", true, p.MinX, p.MaxX + Wall, p.MinZ - Wall, p.MinZ, new[] { HighGap(BathSouthWindowX) }, m.Wall);
            Slab(room, "WallNorth", p.MinX, p.MaxX + Wall, 0f, Height, p.MaxZ, p.MaxZ + Wall, m.Wall, true);
            WallRun(room, "WallEast", false, p.MinZ, p.MaxZ, p.MaxX, p.MaxX + Wall, new[] { HighGap(BathEastWindowZ) }, m.Wall);
            Window(room, "KidsBathWindowEast", new Vector3(p.MaxX + (Wall / 2f), 0f, BathEastWindowZ), false, 2f * BathWindowHalfWidth, BathWindowSill, BathWindowHead, 1, false, m);
            Window(room, "KidsBathWindowSouth", new Vector3(BathSouthWindowX, 0f, p.MinZ - (Wall / 2f)), true, 2f * BathWindowHalfWidth, BathWindowSill, BathWindowHead, 1, false, m);

            var x = p.MinX - (Wall / 2f);
            Casing(room, "OpeningBathBoy", x, BathBoyDoorZ, m.Frame);
            Casing(room, "OpeningBathGirl", x, BathGirlDoorZ, m.Frame);
        }

        private static (float Center, float HalfWidth, float Bottom, float Top) WindowGap(float center) => (center, WindowHalfWidth, Sill, Head);

        private static (float Center, float HalfWidth, float Bottom, float Top) DoorGap(float center) => (center, OpeningHalfWidth, 0f, OpeningHeight);

        private static (float Center, float HalfWidth, float Bottom, float Top) HighGap(float center) => (center, BathWindowHalfWidth, BathWindowSill, BathWindowHead);

        /// <summary>
        /// A wall from <paramref name="from"/> to <paramref name="to"/> along x (or along z), between <paramref name="across0"/> and
        /// <paramref name="across1"/> across it: full-height pieces <c>&lt;name&gt;1..</c> between its openings, and under and over each
        /// opening a <c>&lt;name&gt;Sill</c> and a <c>&lt;name&gt;Header</c> piece where the opening stops short of the floor or ceiling.
        /// </summary>
        private static void WallRun(
            Transform room, string name, bool alongX, float from, float to, float across0, float across1,
            (float Center, float HalfWidth, float Bottom, float Top)[] openings, Material wall)
        {
            var cursor = from;
            var index = 1;
            foreach (var opening in openings.OrderBy(o => o.Center))
            {
                var start = opening.Center - opening.HalfWidth;
                var end = opening.Center + opening.HalfWidth;
                WallPiece(room, $"{name}{index}", alongX, cursor, start, 0f, Height, across0, across1, wall);
                if (opening.Bottom > 0f)
                {
                    WallPiece(room, $"{name}Sill{index}", alongX, start, end, 0f, opening.Bottom, across0, across1, wall);
                }

                if (opening.Top < Height)
                {
                    WallPiece(room, $"{name}Header{index}", alongX, start, end, opening.Top, Height, across0, across1, wall);
                }

                cursor = end;
                index++;
            }

            WallPiece(room, $"{name}{index}", alongX, cursor, to, 0f, Height, across0, across1, wall);
        }

        private static void WallPiece(Transform room, string name, bool alongX, float a0, float a1, float y0, float y1, float c0, float c1, Material wall)
        {
            if (a1 - a0 < 0.001f)
            {
                return;
            }

            if (alongX)
            {
                Slab(room, name, a0, a1, y0, y1, c0, c1, wall, true);
            }
            else
            {
                Slab(room, name, c0, c1, y0, y1, a0, a1, wall, true);
            }
        }

        /// <summary>
        /// A window centered on the wall plane at <paramref name="center"/> (its y ignored) from <paramref name="sill"/> to
        /// <paramref name="head"/>, as the kitchen's (rule 3.4.4): a glass pane with no collider or shadow, the solid <c>Opening</c>
        /// stop, and a frame of sill, head, two jambs, mullions and a transom casting shadows with no collider.
        /// </summary>
        private static void Window(Transform room, string name, Vector3 center, bool alongX, float width, float sill, float head, int mullions, bool transom, Palette m)
        {
            var window = new GameObject(name) { layer = PlaygroundBuilder.EnvironmentLayer };
            window.transform.SetParent(room, false);
            window.transform.localPosition = new Vector3(center.x, (sill + head) / 2f, center.z);
            window.transform.localRotation = Quaternion.Euler(0f, alongX ? 0f : AlongZYaw, 0f);
            var height = head - sill;
            Cube(window.transform, "Glass", Vector3.zero, new Vector3(width, height, GlassThickness), m.Glass).shadowCastingMode = ShadowCastingMode.Off;
            PlaygroundBuilder.WindowStop(window.transform, width, height);

            var half = FrameBar / 2f;
            Cube(window.transform, "Sill", new Vector3(0f, (-height / 2f) + half, 0f), new Vector3(width, FrameBar, FrameDepth), m.Frame);
            Cube(window.transform, "Head", new Vector3(0f, (height / 2f) - half, 0f), new Vector3(width, FrameBar, FrameDepth), m.Frame);
            Cube(window.transform, "JambA", new Vector3((-width / 2f) + half, 0f, 0f), new Vector3(FrameBar, height, FrameDepth), m.Frame);
            Cube(window.transform, "JambB", new Vector3((width / 2f) - half, 0f, 0f), new Vector3(FrameBar, height, FrameDepth), m.Frame);
            if (transom)
            {
                Cube(window.transform, "Transom", new Vector3(0f, TransomHeight - ((sill + head) / 2f), 0f), new Vector3(width, FrameBar, FrameDepth), m.Frame);
            }

            for (var i = 1; i <= mullions; i++)
            {
                Cube(window.transform, $"Mullion{i}", new Vector3((-width / 2f) + (width * i / (mullions + 1)), 0f, 0f), new Vector3(FrameBar, height, FrameDepth), m.Frame);
            }
        }

        /// <summary>
        /// An empty doorway's casing on both faces of a wall along z (rule 3.11.2): on each face two side bars and a head bar, 0.08 m wide
        /// and 0.02 m proud, without colliders, under a root at the opening's floor center in the wall's center plane.
        /// </summary>
        private static void Casing(Transform room, string name, float x, float z, Material frame)
        {
            var root = new GameObject(name) { layer = PlaygroundBuilder.EnvironmentLayer };
            root.transform.SetParent(room, false);
            root.transform.localPosition = new Vector3(x, 0f, z);
            var sideZ = OpeningHalfWidth + (CasingWidth / 2f);
            var sideSize = new Vector3(CasingDepth, OpeningHeight, CasingWidth);
            var headSize = new Vector3(CasingDepth, CasingWidth, HouseSideWalls.CasingHalfWidth * 2f);
            foreach (var (face, outward) in new[] { ("West", -1f), ("East", 1f) })
            {
                var faceX = outward * ((Wall / 2f) + (CasingDepth / 2f));
                Cube(root.transform, $"Casing{face}South", new Vector3(faceX, OpeningHeight / 2f, -sideZ), sideSize, frame);
                Cube(root.transform, $"Casing{face}North", new Vector3(faceX, OpeningHeight / 2f, sideZ), sideSize, frame);
                Cube(root.transform, $"Casing{face}Head", new Vector3(faceX, OpeningHeight + (CasingWidth / 2f), 0f), headSize, frame);
            }
        }

        /// <summary>
        /// Rules 3.30.1 and 3.30.2: the boy's bed, nightstands and lamps, closet, dresser, desk and chair and rug, and the hero props:
        /// <c>HeroShield</c> on the south wall, <c>HeroHelmet</c> on <c>HeroShelf</c>, <c>HeroHammer</c> on <c>HeroPedestal</c>, the
        /// gauntlet and the mask on the dresser, the winged helmet on the desk, and the hero posters.
        /// </summary>
        private static void BoyFurniture(Transform root, Palette m)
        {
            var p = Boy;
            var (bedAt, bedYaw) = Against(p, WallSide.WEST, BoyBedZ, BedDepth);
            Bed(root, "BoyBed", bedAt, bedYaw, m.HeroBlue, m.HeroRed, m.HeroGold, m);
            Nightstands(root, "Boy", p, WallSide.WEST, BoyBedZ, m);
            var (closetAt, closetYaw) = Against(p, WallSide.NORTH, BoyClosetX, ClosetDepth);
            Closet(root, "BoyCloset", closetAt, closetYaw, BoyClosetLength, m.HeroBlue, m);
            var (dresserAt, dresserYaw) = Against(p, WallSide.NORTH, BoyDresserX, DresserDepth);
            Dresser(root, "BoyDresser", dresserAt, dresserYaw, m.HeroRed, m);
            var deskAt = DeskAndChair(root, "Boy", p, WallSide.SOUTH, BoyDeskX, m.HeroRed, m);
            Rug(root, "BoyRug", BoyRoom, new Vector3(BoyRugX, 0f, BoyBedZ), new Vector2(3.2f, 2.6f), m.HeroBlue, m);

            var (shieldPoint, shieldInward) = WallPoint(p, WallSide.SOUTH, BoyShieldX, BoyShieldY);
            HeroShield(Decor(root, "HeroShield", DecorKind.KID_HERO_PROP, BoyRoom, shieldPoint, Look(shieldInward)), m);

            var (shelfPoint, shelfInward) = WallPoint(p, WallSide.WEST, BoyShelfZ, BoyShelfY);
            HeroShelf(Decor(root, "HeroShelf", DecorKind.KID_WALL_SHELF, BoyRoom, shelfPoint, Look(shelfInward)), m);
            HeroHelmet(Decor(root, "HeroHelmet", DecorKind.KID_HERO_PROP, BoyRoom, shelfPoint + (shelfInward * (ShelfDepth / 2f)), Look(shelfInward)), m);

            var pedestal = Furniture(
                root, "HeroPedestal", FurnitureKind.KID_PEDESTAL, new Vector3(PedestalX, 0f, PedestalZ), 0f,
                new Vector3(PedestalSide, PedestalHeight, PedestalSide), new Vector3(0f, PedestalHeight, 0f), new Vector2(PedestalSide, PedestalSide));
            Pedestal(pedestal, m);
            HeroHammer(Decor(root, "HeroHammer", DecorKind.KID_HERO_PROP, BoyRoom, new Vector3(PedestalX, PedestalHeight, PedestalZ), Quaternion.Euler(0f, HammerYaw, 0f)), m);

            // The dresser stands against the north wall, so its props face south into the room.
            var dresserTop = dresserAt + (Vector3.up * DresserHeight);
            HeroGauntlet(Decor(root, "HeroGauntlet", DecorKind.KID_HERO_PROP, BoyRoom, dresserTop + (Vector3.left * DresserPropOffset), Look(Vector3.back)), m);
            HeroMask(Decor(root, "HeroMask", DecorKind.KID_HERO_PROP, BoyRoom, dresserTop + (Vector3.right * DresserPropOffset), Look(Vector3.back)), m);
            var deskTop = deskAt + (Vector3.up * DeskHeight);
            HeroWingedHelmet(Decor(root, "HeroWingedHelmet", DecorKind.KID_HERO_PROP, BoyRoom, deskTop + (Vector3.right * DeskPropOffset), Look(Vector3.forward)), m);

            for (var i = 0; i < BoyPosters.Length; i++)
            {
                var poster = BoyPosters[i];
                var face = i % 2 == 0 ? m.HeroBlue : m.HeroRed;
                var core = i % 2 == 0 ? m.HeroRed : m.HeroBlue;
                var piece = Poster(root, $"HeroPoster{i + 1}", BoyRoom, p, poster.Side, poster.Along, poster.Y, poster.Width, poster.Height, face, m);
                HeroEmblem(piece, poster.Width, poster.Height, core, m);
            }
        }

        /// <summary>
        /// Rules 3.30.1 and 3.30.3: the girl's desk and chair, bed, nightstands and lamps, dresser and closet on the south wall and the
        /// rug; the studio of <see cref="Studio"/>; and the colour-splash posters.
        /// </summary>
        private static void GirlFurniture(Transform root, Palette m)
        {
            var p = Girl;
            var (bedAt, bedYaw) = Against(p, WallSide.SOUTH, GirlBedX, BedDepth);
            Bed(root, "GirlBed", bedAt, bedYaw, m.SplashPurple, m.SplashPink, m.SplashYellow, m);
            Nightstands(root, "Girl", p, WallSide.SOUTH, GirlBedX, m);
            var (dresserAt, dresserYaw) = Against(p, WallSide.SOUTH, GirlDresserX, DresserDepth);
            Dresser(root, "GirlDresser", dresserAt, dresserYaw, m.SplashTeal, m);
            DeskAndChair(root, "Girl", p, WallSide.SOUTH, GirlDeskX, m.SplashTeal, m);
            var (closetAt, closetYaw) = Against(p, WallSide.SOUTH, GirlClosetX, ClosetDepth);
            Closet(root, "GirlCloset", closetAt, closetYaw, GirlClosetLength, m.SplashPurple, m);
            Rug(root, "GirlRug", GirlRoom, new Vector3(GirlBedX, 0f, GirlRugZ), new Vector2(3.0f, 2.4f), m.SplashPink, m);

            Studio(root, m);

            for (var i = 0; i < GirlPosters.Length; i++)
            {
                var poster = GirlPosters[i];
                var piece = Poster(root, $"SplashPoster{i + 1}", GirlRoom, p, poster.Side, poster.Along, poster.Y, poster.Width, poster.Height, m.Canvas, m);
                Splashes(piece, poster.Width, poster.Height, i, m);
            }
        }

        /// <summary>
        /// Rule 3.30.3 (revised 2026-12-31): the studio wrapping the room's north-west corner. A continuous L of desks, the north run wall
        /// to wall under and between its three windows and the west run around its window from z 14.4 to the north run's front edge,
        /// crowded with supply clusters; four stools; three colourful rugs under the desks and the studio floor; two floor-to-ceiling
        /// supply shelves on the south wall east of the door; three easels; the craft table and its supplies; the painting station; a bin
        /// of fabric bolts; and five yarn baskets, two under the north run. The desks, stools, shelves, easels, table and station carry
        /// one collider each; the supplies, rugs, bolts and baskets none.
        /// </summary>
        private static void Studio(Transform root, Palette m)
        {
            var p = Girl;
            for (var i = 0; i < StudioRugs.Length; i++)
            {
                var rug = StudioRugs[i];
                var piece = Decor(root, rug.Name, DecorKind.CARPET, GirlRoom, new Vector3(rug.Center.x, 0f, rug.Center.y), Quaternion.identity);
                StudioRug(piece, rug.Size, i, m.Splash[rug.Base], m.Splash[rug.Border], m);
            }

            var northLength = p.MaxX - p.MinX - (2f * WallGap);
            var (northAt, northYaw) = Against(p, WallSide.NORTH, (p.MinX + p.MaxX) / 2f, StudioDeskDepth);
            StudioDesk(root, "StudioDeskNorth", northAt, northYaw, northLength, m);
            var westEnd = p.MaxZ - WallGap - StudioDeskDepth;
            var westLength = westEnd - StudioWestStart;
            var (westAt, westYaw) = Against(p, WallSide.WEST, (StudioWestStart + westEnd) / 2f, StudioDeskDepth);
            StudioDesk(root, "StudioDeskWest", westAt, westYaw, westLength, m);

            var top = Vector3.up * StudioDeskHeight;
            for (var i = 0; i < NorthSupplyX.Length; i++)
            {
                var at = new Vector3(NorthSupplyX[i], 0f, northAt.z) + top;
                DeskSupplies(Decor(root, $"StudioSuppliesNorth{i + 1}", DecorKind.KID_ART_SUPPLY, GirlRoom, at, Quaternion.Euler(0f, northYaw, 0f)), i, m);
            }

            for (var i = 0; i < WestSupplyZ.Length; i++)
            {
                var at = new Vector3(westAt.x, 0f, WestSupplyZ[i]) + top;
                DeskSupplies(Decor(root, $"StudioSuppliesWest{i + 1}", DecorKind.KID_ART_SUPPLY, GirlRoom, at, Quaternion.Euler(0f, westYaw, 0f)), i + 2, m);
            }

            for (var i = 0; i < Stools.Length; i++)
            {
                var (side, along) = Stools[i];
                var (deskAt, _) = Against(p, side, along, StudioDeskDepth);
                var at = deskAt + (Inward(side) * ((StudioDeskDepth / 2f) + StoolStandoff));
                Stool(Furniture(
                    root, $"StudioStool{i + 1}", FurnitureKind.STOOL, at, 0f,
                    new Vector3(StoolDiameter, StoolHeight, StoolDiameter), new Vector3(0f, StoolHeight, 0f), new Vector2(StoolDiameter, StoolDiameter)), m.Splash[(i + 2) % m.Splash.Length], m);
            }

            for (var i = 0; i < 2; i++)
            {
                var along = ShelfRunWest + (ShelfUnitLength / 2f) + ((ShelfUnitLength + ShelfUnitGap) * i);
                var (shelfAt, shelfYaw) = Against(p, WallSide.SOUTH, along, ShelfUnitDepth);
                SupplyShelf(Furniture(
                    root, $"SupplyShelf{i + 1}", FurnitureKind.KID_SUPPLY_SHELF, shelfAt, shelfYaw,
                    new Vector3(ShelfUnitLength, ShelfUnitHeight, ShelfUnitDepth), new Vector3(0f, ShelfUnitHeight, 0f), new Vector2(ShelfUnitLength, ShelfUnitDepth)), i, m);
            }

            var table = new Vector3(CraftTableX, 0f, CraftTableZ);
            CraftTable(Furniture(
                root, "CraftTable", FurnitureKind.KID_CRAFT_TABLE, table, 0f,
                new Vector3(CraftTableLength, CraftTableHeight, CraftTableDepth), new Vector3(0f, CraftTableHeight, 0f), new Vector2(CraftTableLength, CraftTableDepth)), m);
            CraftSupplies(Decor(root, "CraftSupplies", DecorKind.KID_ART_SUPPLY, GirlRoom, table + (Vector3.up * CraftTableHeight), Quaternion.identity), m);

            // The easels face south into the studio, the outer two turned a little toward the craft table.
            var easels = new[] { (18.0f, EaselTurn), (20.6f, 0f), (23.2f, -EaselTurn) };
            for (var i = 0; i < easels.Length; i++)
            {
                var (x, turn) = easels[i];
                Easel(Furniture(
                    root, $"StudioEasel{i + 1}", FurnitureKind.KID_EASEL, new Vector3(x, 0f, EaselZ), turn,
                    new Vector3(EaselWidth, EaselHeight, EaselDepth), new Vector3(0f, 0.765f, -0.09f), new Vector2(EaselWidth, 0.08f)), i, m);
            }

            PaintingStation(Furniture(
                root, "PaintingStation", FurnitureKind.KID_PAINTING_STATION, new Vector3(StationX, 0f, StationZ), 0f,
                new Vector3(StationLength, StationHeight, StationDepth), new Vector3(0f, StationHeight, 0f), new Vector2(StationLength, StationDepth)), m);

            FabricBolts(Decor(root, "FabricBolts", DecorKind.KID_ART_SUPPLY, GirlRoom, new Vector3(BoltBinX, 0f, BoltBinZ), Quaternion.identity), m);

            for (var i = 0; i < Baskets.Length; i++)
            {
                YarnBasket(Decor(root, $"YarnBasket{i + 1}", DecorKind.KID_YARN_BASKET, GirlRoom, new Vector3(Baskets[i].x, 0f, Baskets[i].y), Quaternion.Euler(0f, 40f * i, 0f)), i, m);
            }

            // Two more baskets stand under the north run, in the knee spaces between its second and third, and fifth and sixth, pedestals.
            var pedestals = PedestalOffsets(northLength);
            foreach (var k in new[] { 1, 4 })
            {
                var index = Baskets.Length + (k == 1 ? 1 : 2);
                var x = northAt.x + ((pedestals[k] + pedestals[k + 1]) / 2f);
                YarnBasket(Decor(root, $"YarnBasket{index}", DecorKind.KID_YARN_BASKET, GirlRoom, new Vector3(x, 0f, northAt.z), Quaternion.Euler(0f, 25f * k, 0f)), index - 1, m);
            }
        }

        /// <summary>
        /// Rule 3.30.4 (revised 2026-12-31): the shared bath at full adult size: a 1.8 by 0.85 m tub in the south-east corner with an
        /// L-shaped curtain rod and a curtain, a 2.6 m double vanity on the east wall with a mirror over each sink, a 1.2 m square glass
        /// shower in the north-east corner, a toilet and a linen cabinet on the north wall, four towel bars and two bath mats. The fixtures carry one collider each; the mirrors, the towel bars and the mats carry none. Both doors keep 1.2 m
        /// clear in front of them.
        /// </summary>
        private static void BathFurniture(Transform root, Palette m)
        {
            var p = Bath;
            var tubEast = p.MaxX - WallGap;
            var tubSouth = p.MinZ + WallGap;
            var tubCenter = new Vector3(tubEast - (TubLength / 2f), 0f, tubSouth + (TubWidth / 2f));
            Tub(Decor(root, "KidsBathTub", DecorKind.BATH_TUB, BathRoom, tubCenter, Quaternion.identity), m);

            var vanity = Decor(root, "KidsBathVanity", DecorKind.BATH_VANITY, BathRoom, new Vector3(p.MaxX - WallGap, 0f, VanityZ), Look(Vector3.left));
            Vanity(vanity, m);
            Enclose(vanity);
            for (var i = 0; i < 2; i++)
            {
                // The vanity's local x runs along world +z, so its sinks stand a quarter of its width either side of its center.
                var z = VanityZ + ((i == 0 ? -1f : 1f) * (VanityWidth / 4f));
                BathMirror(Decor(root, $"KidsBathMirror{i + 1}", DecorKind.BATH_MIRROR, BathRoom, new Vector3(p.MaxX, MirrorY, z), Look(Vector3.left)), m);
            }

            var showerCenter = new Vector3(p.MaxX - WallGap - (ShowerSide / 2f), 0f, p.MaxZ - WallGap - (ShowerSide / 2f));
            var shower = Decor(root, "KidsBathShower", DecorKind.BATH_SHOWER, BathRoom, showerCenter, Quaternion.identity);
            Shower(shower, m);
            Enclose(shower);

            var toilet = Decor(root, "KidsBathToilet", DecorKind.BATH_TOILET, BathRoom, new Vector3(ToiletX, 0f, p.MaxZ - WallGap), Look(Vector3.back));
            Toilet(toilet, m);
            Enclose(toilet);

            var (linenAt, linenYaw) = Against(p, WallSide.NORTH, LinenX, LinenDepth);
            LinenCabinet(Furniture(
                root, "KidsBathLinen", FurnitureKind.TALL_CABINET, linenAt, linenYaw,
                new Vector3(LinenWidth, LinenHeight, LinenDepth), new Vector3(0f, LinenHeight, 0f), new Vector2(LinenWidth, LinenDepth)), m);

            var bars = new[]
            {
                (WallSide.WEST, 13.4f),
                (WallSide.SOUTH, 37.0f),
                (WallSide.NORTH, 37.2f),
                (WallSide.SOUTH, 35.0f),
            };
            for (var i = 0; i < bars.Length; i++)
            {
                var (point, inward) = WallPoint(p, bars[i].Item1, bars[i].Item2, TowelBarY);
                TowelBar(Decor(root, $"KidsBathTowelBar{i + 1}", DecorKind.BATH_TOWEL_BAR, BathRoom, point, Look(inward)), m);
            }

            var mat = Decor(root, "KidsBathMat", DecorKind.CARPET, BathRoom, new Vector3(tubCenter.x, 0f, tubSouth + TubWidth + 0.325f), Quaternion.identity);
            Cast(Cube(mat, "Mat", new Vector3(0f, 0.006f, 0f), new Vector3(0.9f, 0.012f, 0.55f), m.Fabric));
            var vanityMat = Decor(root, "KidsBathVanityMat", DecorKind.CARPET, BathRoom, new Vector3(p.MaxX - WallGap - VanityDepth - 0.4f, 0f, VanityZ), Quaternion.identity);
            Cast(Cube(vanityMat, "Mat", new Vector3(0f, 0.006f, 0f), new Vector3(0.6f, 0.012f, 1.8f), m.Fabric));
        }

        /// <summary>
        /// Replaces <c>Lighting/&lt;Root&gt;</c> with <c>&lt;Root&gt;Downlight01..</c> on rule 3.18.5's grid, centered in the room's
        /// interior: as many 4 m columns and 2 m rows as fit with every light at least 0.6 m from each wall, south row first, west first.
        /// </summary>
        private static void Downlights(Transform lighting, RoomPlan plan, Material trim)
        {
            var group = new GameObject(plan.Root).transform;
            group.SetParent(lighting, false);
            var index = 1;
            foreach (var z in Line(plan.MinZ, plan.MaxZ, RowSpacing))
            {
                foreach (var x in Line(plan.MinX, plan.MaxX, ColumnSpacing))
                {
                    HouseLighting.Downlight(group, $"{plan.Root}Downlight{index++:00}", new Vector3(x, plan.Ceiling - RecessDepth, z), trim);
                }
            }
        }

        /// <summary>Evenly spaced points centered between <paramref name="from"/> and <paramref name="to"/>, each at least 0.6 m inside both.</summary>
        private static float[] Line(float from, float to, float spacing)
        {
            var count = Mathf.FloorToInt((to - from - (2f * WallClearance)) / spacing) + 1;
            var start = ((from + to) / 2f) - ((count - 1) * spacing / 2f);
            return Enumerable.Range(0, count).Select(i => start + (i * spacing)).ToArray();
        }

        /// <summary>
        /// The floor point and yaw for a piece <paramref name="depth"/> deep whose back (local +z) stands against the wall on
        /// <paramref name="side"/>, centered at <paramref name="along"/> along that wall, so its front (local -z) faces into the room.
        /// </summary>
        private static (Vector3 Position, float Yaw) Against(RoomPlan room, WallSide side, float along, float depth)
        {
            var inset = WallGap + (depth / 2f);
            return side switch
            {
                WallSide.NORTH => (new Vector3(along, 0f, room.MaxZ - inset), 0f),
                WallSide.SOUTH => (new Vector3(along, 0f, room.MinZ + inset), 180f),
                WallSide.WEST => (new Vector3(room.MinX + inset, 0f, along), -90f),
                _ => (new Vector3(room.MaxX - inset, 0f, along), 90f),
            };
        }

        /// <summary>The point on a wall's interior face at <paramref name="along"/> and height <paramref name="y"/>, and the wall's normal into the room.</summary>
        private static (Vector3 Point, Vector3 Inward) WallPoint(RoomPlan room, WallSide side, float along, float y) => side switch
        {
            WallSide.NORTH => (new Vector3(along, y, room.MaxZ), Vector3.back),
            WallSide.SOUTH => (new Vector3(along, y, room.MinZ), Vector3.forward),
            WallSide.WEST => (new Vector3(room.MinX, y, along), Vector3.right),
            _ => (new Vector3(room.MaxX, y, along), Vector3.left),
        };

        /// <summary>The normal into the room of the wall on <paramref name="side"/>.</summary>
        private static Vector3 Inward(WallSide side) => side switch
        {
            WallSide.NORTH => Vector3.back,
            WallSide.SOUTH => Vector3.forward,
            WallSide.WEST => Vector3.right,
            _ => Vector3.left,
        };

        /// <summary>A rotation whose local +z points along <paramref name="direction"/>.</summary>
        private static Quaternion Look(Vector3 direction) => Quaternion.LookRotation(direction, Vector3.up);

        /// <summary>
        /// A generous queen bed, its foot toward local -z: a dark wood plinth under a wood platform 1.7 by 2.15 m, a mattress whose top
        /// is at 0.62 m, a headboard 1.8 m wide and 1.25 m high, a duvet with a turned-down cuff, two leaning pillows and a cushion.
        /// </summary>
        private static void Bed(Transform root, string name, Vector3 at, float yaw, Material headboard, Material duvet, Material accent, Palette m)
        {
            var headFront = (BedDepth / 2f) - HeadboardDepth;
            var platformZ = headFront - (PlatformLength / 2f);
            var mattressHead = headFront - MattressHeadGap;
            var mattressZ = mattressHead - (MattressLength / 2f);
            var piece = Furniture(
                root, name, FurnitureKind.KID_BED, at, yaw, new Vector3(HeadboardWidth, HeadboardHeight, BedDepth),
                new Vector3(0f, MattressTop, mattressZ), new Vector2(MattressWidth, MattressLength));

            Cube(piece, "Plinth", new Vector3(0f, PlinthHeight / 2f, platformZ), new Vector3(PlatformWidth - 0.1f, PlinthHeight, PlatformLength - 0.1f), m.DarkWood);
            var platformHeight = PlatformTop - PlinthHeight;
            Cube(piece, "Platform", new Vector3(0f, PlinthHeight + (platformHeight / 2f), platformZ), new Vector3(PlatformWidth, platformHeight, PlatformLength), m.Wood);
            var mattressThickness = MattressTop - PlatformTop;
            Cube(piece, "Mattress", new Vector3(0f, PlatformTop + (mattressThickness / 2f), mattressZ), new Vector3(MattressWidth, mattressThickness, MattressLength), m.Linen);
            Cube(piece, "Headboard", new Vector3(0f, HeadboardHeight / 2f, (BedDepth / 2f) - (HeadboardDepth / 2f)), new Vector3(HeadboardWidth, HeadboardHeight, HeadboardDepth), headboard);
            Cube(piece, "HeadboardPanel", new Vector3(0f, (PlatformTop + HeadboardHeight) / 2f + 0.05f, headFront - 0.005f), new Vector3(HeadboardWidth - 0.2f, HeadboardHeight - PlatformTop - 0.2f, 0.01f), accent);

            const float duvetDrop = 0.25f;
            const float duvetLength = 1.6f;
            var duvetTop = MattressTop + 0.03f;
            var duvetWidth = MattressWidth + 0.08f;
            var duvetFoot = mattressHead - MattressLength - 0.04f;
            Cube(piece, "Duvet", new Vector3(0f, duvetTop - (duvetDrop / 2f), duvetFoot + (duvetLength / 2f)), new Vector3(duvetWidth, duvetDrop, duvetLength), duvet);
            Cube(piece, "DuvetCuff", new Vector3(0f, duvetTop + 0.015f, duvetFoot + duvetLength - 0.15f), new Vector3(duvetWidth, 0.03f, 0.3f), m.Linen);

            foreach (var (side, x) in new[] { ("West", -0.38f), ("East", 0.38f) })
            {
                Lean(Cube(piece, $"Pillow{side}", new Vector3(x, MattressTop + 0.2f, headFront - 0.14f), new Vector3(0.7f, 0.42f, 0.14f), m.Linen), 20f);
            }

            Lean(Cube(piece, "Cushion", new Vector3(0f, MattressTop + 0.15f, headFront - 0.32f), new Vector3(0.45f, 0.3f, 0.12f), accent), 15f);
        }

        /// <summary>Two nightstands with a lamp on each, either side of the bed centered at <paramref name="bedAlong"/> on the wall on <paramref name="side"/>.</summary>
        private static void Nightstands(Transform root, string prefix, RoomPlan plan, WallSide side, float bedAlong, Palette m)
        {
            var offset = (HeadboardWidth / 2f) + NightstandGap + (NightstandWidth / 2f);
            for (var i = 0; i < 2; i++)
            {
                var along = bedAlong + ((i == 0 ? -1f : 1f) * offset);
                var (at, yaw) = Against(plan, side, along, NightstandDepth);
                Nightstand(Furniture(
                    root, $"{prefix}Nightstand{i + 1}", FurnitureKind.NIGHTSTAND, at, yaw,
                    new Vector3(NightstandWidth, NightstandHeight, NightstandDepth), new Vector3(0f, NightstandHeight, 0f), new Vector2(NightstandWidth, NightstandDepth)), m);
                Lamp(Furniture(
                    root, $"{prefix}Lamp{i + 1}", FurnitureKind.LAMP, at + (Vector3.up * NightstandHeight), yaw,
                    new Vector3(LampShade, LampHeight, LampShade), new Vector3(0f, LampHeight, 0f), new Vector2(LampShade, LampShade)), m);
            }
        }

        /// <summary>A nightstand: a body, a top, and two drawer fronts with knobs on its local -z face.</summary>
        private static void Nightstand(Transform piece, Palette m)
        {
            var body = NightstandHeight - CaseTop;
            Cube(piece, "Body", new Vector3(0f, body / 2f, FrontThickness / 2f), new Vector3(NightstandWidth, body, NightstandDepth - FrontThickness), m.Wood);
            Cube(piece, "Top", new Vector3(0f, NightstandHeight - (CaseTop / 2f), 0f), new Vector3(NightstandWidth, CaseTop, NightstandDepth), m.Wood);
            var frontZ = (-NightstandDepth / 2f) + (FrontThickness / 2f);
            foreach (var (name, y) in new[] { ("Upper", body * 0.75f), ("Lower", body * 0.25f) })
            {
                Cube(piece, $"Drawer{name}", new Vector3(0f, y, frontZ), new Vector3(NightstandWidth - 0.06f, (body / 2f) - 0.04f, FrontThickness), m.DarkWood);
                Cube(piece, $"Knob{name}", new Vector3(0f, y, frontZ - 0.02f), new Vector3(0.04f, 0.03f, 0.02f), m.Steel);
            }
        }

        /// <summary>A bedside lamp 0.6 m tall: a round base, a ceramic body, a neck and a shade 0.36 m across. It holds no light.</summary>
        private static void Lamp(Transform piece, Palette m)
        {
            Cylinder(piece, "Base", new Vector3(0f, 0.015f, 0f), 0.18f, 0.03f, m.Frame);
            Cylinder(piece, "Body", new Vector3(0f, 0.165f, 0f), 0.14f, 0.27f, m.Frame);
            Cylinder(piece, "Neck", new Vector3(0f, 0.33f, 0f), 0.025f, 0.06f, m.Steel);
            Cylinder(piece, "Shade", new Vector3(0f, LampHeight - 0.13f, 0f), LampShade, 0.26f, m.Shade);
        }

        /// <summary>A dresser 1.6 by 0.95 by 0.5 m: a body, a top and two columns of three drawers on its local -z face, each with a pull.</summary>
        private static void Dresser(Transform root, string name, Vector3 at, float yaw, Material accent, Palette m)
        {
            var piece = Furniture(
                root, name, FurnitureKind.DRESSER, at, yaw, new Vector3(DresserLength, DresserHeight, DresserDepth),
                new Vector3(0f, DresserHeight, 0f), new Vector2(DresserLength, DresserDepth));
            var body = DresserHeight - CaseTop;
            Cube(piece, "Body", new Vector3(0f, body / 2f, FrontThickness / 2f), new Vector3(DresserLength, body, DresserDepth - FrontThickness), m.Wood);
            Cube(piece, "Top", new Vector3(0f, DresserHeight - (CaseTop / 2f), 0f), new Vector3(DresserLength, CaseTop, DresserDepth), m.Wood);
            const int rows = 3;
            const int columns = 2;
            var frontZ = (-DresserDepth / 2f) + (FrontThickness / 2f);
            var rowHeight = (body - 0.08f) / rows;
            var columnWidth = DresserLength / columns;
            for (var row = 0; row < rows; row++)
            {
                for (var column = 0; column < columns; column++)
                {
                    var x = (-DresserLength / 2f) + (columnWidth * (column + 0.5f));
                    var y = 0.08f + (rowHeight * (row + 0.5f));
                    var index = (row * columns) + column + 1;
                    Cube(piece, $"Drawer{index}", new Vector3(x, y, frontZ), new Vector3(columnWidth - 0.05f, rowHeight - 0.04f, FrontThickness), row == rows - 1 ? accent : m.DarkWood);
                    Cube(piece, $"DrawerPull{index}", new Vector3(x, y, frontZ - 0.02f), new Vector3(0.2f, 0.02f, 0.02f), m.Steel);
                }
            }
        }

        /// <summary>A desk against the wall on <paramref name="side"/> and its chair facing it from the room; returns the desk's floor point.</summary>
        private static Vector3 DeskAndChair(Transform root, string prefix, RoomPlan plan, WallSide side, float along, Material accent, Palette m)
        {
            var (at, yaw) = Against(plan, side, along, DeskDepth);
            var desk = Furniture(
                root, $"{prefix}Desk", FurnitureKind.KID_DESK, at, yaw, new Vector3(DeskWidth, DeskHeight, DeskDepth),
                new Vector3(0f, DeskHeight, 0f), new Vector2(DeskWidth, DeskDepth));
            Cube(desk, "Top", new Vector3(0f, DeskHeight - (CaseTop / 2f), 0f), new Vector3(DeskWidth, CaseTop, DeskDepth), m.Wood);
            PlaygroundBuilder.Legs(desk, (DeskWidth / 2f) - 0.04f, (DeskDepth / 2f) - 0.04f, new Vector3(0.05f, DeskHeight - CaseTop, 0.05f), m.DarkWood);
            var drawerY = DeskHeight - CaseTop - 0.06f;
            Cube(desk, "DrawerBox", new Vector3(0f, drawerY, 0.01f), new Vector3(0.6f, 0.12f, DeskDepth - 0.1f), m.Wood);
            Cube(desk, "Drawer", new Vector3(0f, drawerY, (-DeskDepth / 2f) + 0.05f), new Vector3(0.56f, 0.09f, FrontThickness), accent);
            Cube(desk, "DrawerPull", new Vector3(0f, drawerY, (-DeskDepth / 2f) + 0.03f), new Vector3(0.16f, 0.02f, 0.02f), m.Steel);

            var chairAt = at + (Inward(side) * ((DeskDepth / 2f) + ChairGap + (ChairSide / 2f)));
            var chair = Furniture(
                root, $"{prefix}DeskChair", FurnitureKind.CHAIR, chairAt, yaw + 180f, new Vector3(ChairSide, ChairHeight, ChairSide),
                new Vector3(0f, SeatHeight, 0f), new Vector2(0.45f, 0.45f));
            PlaygroundBuilder.Legs(chair, 0.19f, 0.19f, new Vector3(0.035f, SeatHeight - 0.04f, 0.035f), m.DarkWood);
            Cube(chair, "Seat", new Vector3(0f, SeatHeight - 0.02f, 0f), new Vector3(0.45f, 0.04f, 0.45f), accent);
            foreach (var (name, x) in new[] { ("West", -0.19f), ("East", 0.19f) })
            {
                Cube(chair, $"BackPost{name}", new Vector3(x, SeatHeight + 0.225f, 0.2f), new Vector3(0.035f, 0.45f, 0.035f), m.DarkWood);
            }

            Cube(chair, "BackRest", new Vector3(0f, SeatHeight + 0.3f, 0.2f), new Vector3(0.38f, 0.24f, 0.03f), accent);
            return at;
        }

        /// <summary>
        /// A built-in closet <paramref name="length"/> long, 0.6 m deep and 2.4 m high, its back against the wall at local +z: a wood
        /// case on a dark plinth with a head track, and sliding doors about 1.2 m wide on two tracks, each with an inset panel and a pull.
        /// </summary>
        private static void Closet(Transform root, string name, Vector3 at, float yaw, float length, Material accent, Palette m)
        {
            var piece = Furniture(
                root, name, FurnitureKind.KID_CLOSET, at, yaw, new Vector3(length, ClosetHeight, ClosetDepth),
                new Vector3(0f, ClosetHeight, 0f), new Vector2(length, ClosetDepth));
            var half = ClosetDepth / 2f;
            Cube(piece, "Back", new Vector3(0f, ClosetHeight / 2f, half - (ClosetBoard / 2f)), new Vector3(length, ClosetHeight, ClosetBoard), m.Wood);
            Cube(piece, "SideWest", new Vector3((-length / 2f) + (ClosetBoard / 2f), ClosetHeight / 2f, 0f), new Vector3(ClosetBoard, ClosetHeight, ClosetDepth), m.Wood);
            Cube(piece, "SideEast", new Vector3((length / 2f) - (ClosetBoard / 2f), ClosetHeight / 2f, 0f), new Vector3(ClosetBoard, ClosetHeight, ClosetDepth), m.Wood);
            Cube(piece, "Top", new Vector3(0f, ClosetHeight - (ClosetBoard / 2f), 0f), new Vector3(length, ClosetBoard, ClosetDepth), m.Wood);
            var inner = length - (2f * ClosetBoard);
            Cube(piece, "Plinth", new Vector3(0f, ClosetPlinth / 2f, 0.01f), new Vector3(inner, ClosetPlinth, ClosetDepth - 0.02f), m.Soot);
            const float track = 0.04f;
            var trackTop = ClosetHeight - ClosetBoard;
            Cube(piece, "HeadTrack", new Vector3(0f, trackTop - (track / 2f), -half + 0.05f), new Vector3(inner, track, 0.08f), m.DarkWood);
            Cube(piece, "Rod", new Vector3(0f, 1.9f, 0.05f), new Vector3(inner, 0.03f, 0.03f), m.Steel);

            var count = Mathf.Max(2, Mathf.RoundToInt(inner / ClosetDoorTarget));
            var each = inner / count;
            var doorBottom = ClosetPlinth + 0.005f;
            var doorHeight = trackTop - track - 0.005f - doorBottom;
            var doorY = doorBottom + (doorHeight / 2f);
            for (var i = 0; i < count; i++)
            {
                var x = (-inner / 2f) + (each * (i + 0.5f));
                var trackZ = -half + (i % 2 == 0 ? 0.03f : 0.065f);
                var front = trackZ - 0.0125f;
                Cube(piece, $"Door{i + 1}", new Vector3(x, doorY, trackZ), new Vector3(each + 0.02f, doorHeight, 0.025f), m.Frame);
                Cube(piece, $"Door{i + 1}Panel", new Vector3(x, doorY, front - 0.002f), new Vector3(each - 0.16f, doorHeight - 0.4f, 0.004f), accent);
                var edge = i % 2 == 0 ? 1f : -1f;
                Cube(piece, $"Door{i + 1}Pull", new Vector3(x + (edge * ((each / 2f) - 0.05f)), 1.05f, front - 0.01f), new Vector3(0.02f, 0.3f, 0.016f), m.Steel);
            }
        }

        /// <summary>A collider-less rug: a carpet slab with an inset panel in <paramref name="accent"/> inside a border.</summary>
        private static void Rug(Transform root, string name, string roomId, Vector3 center, Vector2 size, Material accent, Palette m)
        {
            var rug = Decor(root, name, DecorKind.CARPET, roomId, center, Quaternion.identity);
            Cast(Cube(rug, "Rug", new Vector3(0f, RugThickness / 2f, 0f), new Vector3(size.x, RugThickness, size.y), m.Carpet));
            Cast(Cube(rug, "Panel", new Vector3(0f, RugThickness + 0.002f, 0f), new Vector3(size.x - (2f * RugBorder), 0.004f, size.y - (2f * RugBorder)), accent));
        }

        /// <summary>A framed poster placeholder hung as rule 3.14.9's pictures; returns its piece.</summary>
        private static Transform Poster(Transform root, string name, string roomId, RoomPlan plan, WallSide side, float along, float y, float width, float height, Material face, Palette m)
        {
            var (point, inward) = WallPoint(plan, side, along, y);
            HouseDecor.Framed(root, name, DecorKind.PICTURE, roomId, point, inward, width, height, HouseDecor.PictureDepth, HouseDecor.PictureBorder, face, m.Frame);
            return root.Find(name);
        }

        /// <summary>A hero emblem on a poster's face: a gold ring, a core disc, a white bolt and a gold title bar.</summary>
        private static void HeroEmblem(Transform poster, float width, float height, Material core, Palette m)
        {
            var size = Mathf.Min(width, height);
            var z = HouseDecor.PictureDepth + 0.004f;
            Disc(poster, "EmblemRing", new Vector3(0f, height * 0.05f, z), Vector2.one * (size * 0.55f), 0.006f, m.HeroGold);
            Disc(poster, "EmblemCore", new Vector3(0f, height * 0.05f, z + 0.004f), Vector2.one * (size * 0.38f), 0.006f, core);
            Turn(Cube(poster, "EmblemBolt", new Vector3(0f, height * 0.05f, z + 0.008f), new Vector3(size * 0.08f, size * 0.42f, 0.006f), m.Frame), new Vector3(0f, 0f, 25f));
            Cube(poster, "TitleBar", new Vector3(0f, -height * 0.33f, z), new Vector3(width * 0.7f, height * 0.08f, 0.006f), m.HeroGold);
        }

        /// <summary>Colour splashes on a poster's face: five oval discs in the splash colours, layered so none share a plane.</summary>
        private static void Splashes(Transform poster, float width, float height, int offset, Palette m)
        {
            var spots = new[] { (-0.15f, 0.15f, 0.36f), (0.15f, 0.05f, 0.32f), (-0.05f, -0.18f, 0.28f), (0.2f, -0.22f, 0.18f), (-0.22f, -0.02f, 0.2f) };
            var z = HouseDecor.PictureDepth + 0.004f;
            for (var i = 0; i < spots.Length; i++)
            {
                var (fx, fy, fs) = spots[i];
                Disc(poster, $"Splash{i + 1}", new Vector3(fx * width, fy * height, z + (0.002f * i)), new Vector2(fs * width, fs * height * 0.8f), 0.004f, m.Splash[(i + offset) % m.Splash.Length]);
            }
        }

        /// <summary>
        /// Rule 3.30.2: a round shield 0.6 m across on a wall mount, its face toward local +z: four concentric rings, red, steel, red and
        /// blue, each standing proud of the last, and a white five-pointed star at the center.
        /// </summary>
        private static void HeroShield(Transform piece, Palette m)
        {
            Cube(piece, "Mount", new Vector3(0f, 0f, 0.015f), new Vector3(0.12f, 0.12f, 0.03f), m.DarkWood);
            var rings = new[] { (0.6f, m.HeroRed), (0.47f, m.Steel), (0.35f, m.HeroRed), (0.23f, m.HeroBlue) };
            for (var i = 0; i < rings.Length; i++)
            {
                Disc(piece, $"Ring{i + 1}", new Vector3(0f, 0f, 0.04f + (0.01f * i)), Vector2.one * rings[i].Item1, 0.02f, rings[i].Item2);
            }

            const float starZ = 0.084f;
            for (var k = 0; k < 5; k++)
            {
                var angle = 72f * k;
                var radians = angle * Mathf.Deg2Rad;
                Turn(Cube(piece, $"StarPoint{k + 1}", new Vector3(Mathf.Sin(radians) * 0.045f, Mathf.Cos(radians) * 0.045f, starZ), new Vector3(0.036f, 0.09f, 0.008f), m.Frame), new Vector3(0f, 0f, -angle));
            }

            Disc(piece, "StarCenter", new Vector3(0f, 0f, starZ + 0.001f), Vector2.one * 0.06f, 0.008f, m.Frame);
        }

        /// <summary>The wall shelf the helmet sits on: a board 0.9 by 0.28 m, its top at the piece's origin, on two brackets.</summary>
        private static void HeroShelf(Transform piece, Palette m)
        {
            Cube(piece, "Board", new Vector3(0f, -ShelfThickness / 2f, ShelfDepth / 2f), new Vector3(ShelfLength, ShelfThickness, ShelfDepth), m.Wood);
            foreach (var (name, x) in new[] { ("West", -0.33f), ("East", 0.33f) })
            {
                Cube(piece, $"Bracket{name}", new Vector3(x, -ShelfThickness - 0.08f, ShelfDepth * 0.4f), new Vector3(0.03f, 0.16f, ShelfDepth * 0.8f), m.DarkWood);
            }
        }

        /// <summary>
        /// Rule 3.30.2: an armored helmet facing local +z: a red dome with a gold crest, a gold face plate with two dark eye slits,
        /// red cheek guards, a red jaw and a gold chin.
        /// </summary>
        private static void HeroHelmet(Transform piece, Palette m)
        {
            Sphere(piece, "Dome", new Vector3(0f, 0.17f, 0f), new Vector3(0.24f, 0.26f, 0.27f), m.HeroRed);
            Cube(piece, "Crest", new Vector3(0f, 0.29f, -0.01f), new Vector3(0.03f, 0.04f, 0.24f), m.HeroGold);
            Cube(piece, "FacePlate", new Vector3(0f, 0.14f, 0.12f), new Vector3(0.2f, 0.15f, 0.03f), m.HeroGold);
            foreach (var (side, x) in new[] { ("Left", -0.045f), ("Right", 0.045f) })
            {
                Cube(piece, $"EyeSlit{side}", new Vector3(x, 0.165f, 0.137f), new Vector3(0.06f, 0.014f, 0.01f), m.Soot);
                Cube(piece, $"CheekGuard{side}", new Vector3(x * 2.4f, 0.09f, 0.03f), new Vector3(0.03f, 0.12f, 0.16f), m.HeroRed);
            }

            Cube(piece, "Jaw", new Vector3(0f, 0.035f, 0.05f), new Vector3(0.19f, 0.07f, 0.14f), m.HeroRed);
            Cube(piece, "Chin", new Vector3(0f, 0.035f, 0.125f), new Vector3(0.1f, 0.05f, 0.03f), m.HeroGold);
        }

        /// <summary>The hammer's pedestal: a dark plinth, a blue column and a gold cap, its top at 0.9 m.</summary>
        private static void Pedestal(Transform piece, Palette m)
        {
            Cube(piece, "Plinth", new Vector3(0f, 0.03f, 0f), new Vector3(PedestalSide, 0.06f, PedestalSide), m.DarkWood);
            Cube(piece, "Column", new Vector3(0f, 0.45f, 0f), new Vector3(0.36f, 0.78f, 0.36f), m.HeroBlue);
            Cube(piece, "Cap", new Vector3(0f, PedestalHeight - 0.03f, 0f), new Vector3(PedestalSide, 0.06f, PedestalSide), m.HeroGold);
        }

        /// <summary>
        /// Rule 3.30.2: the dev tool's hammer (<see cref="MjolnirModel"/>) at 1.5 times its size, turned head down so it rests on its head
        /// on the pedestal with its grip and wrist strap upright. Its parts cast shadows and carry no colliders.
        /// </summary>
        private static void HeroHammer(Transform piece, Palette m)
        {
            var scale = new GameObject("HammerScale") { layer = piece.gameObject.layer }.transform;
            scale.SetParent(piece, false);
            scale.localScale = Vector3.one * HammerScale;
            var renderers = new List<Renderer>();
            var model = MjolnirModel.Build(scale, m.Steel, m.Leather, m.Bronze, renderers, out _);
            model.name = HammerModelName;
            model.localPosition = new Vector3(0f, HammerHeadRest, 0f);
            model.localRotation = Quaternion.Euler(180f, 0f, 0f);
            foreach (var renderer in renderers)
            {
                renderer.shadowCastingMode = ShadowCastingMode.On;
            }
        }

        /// <summary>A display stand: a round dark base and a post <paramref name="post"/> high.</summary>
        private static void Stand(Transform piece, float post, Palette m)
        {
            Cylinder(piece, "StandBase", new Vector3(0f, 0.01f, 0f), 0.14f, 0.02f, m.DarkWood);
            Cylinder(piece, "StandPost", new Vector3(0f, 0.02f + (post / 2f), 0f), 0.03f, post, m.DarkWood);
        }

        /// <summary>A hero prop: a gold gauntlet upright on a stand, its back toward local +z set with a large red gem and four knuckle gems.</summary>
        private static void HeroGauntlet(Transform piece, Palette m)
        {
            Stand(piece, 0.12f, m);
            Cylinder(piece, "Cuff", new Vector3(0f, 0.155f, 0f), 0.125f, 0.03f, m.HeroGold);
            Cylinder(piece, "Forearm", new Vector3(0f, 0.25f, 0f), 0.11f, 0.2f, m.HeroGold);
            Cube(piece, "Hand", new Vector3(0f, 0.405f, 0f), new Vector3(0.1f, 0.11f, 0.05f), m.HeroGold);
            for (var i = 0; i < 4; i++)
            {
                var x = -0.036f + (0.024f * i);
                Cube(piece, $"Finger{i + 1}", new Vector3(x, 0.5f, 0f), new Vector3(0.02f, 0.08f, 0.035f), m.HeroGold);
                Sphere(piece, $"KnuckleGem{i + 1}", new Vector3(x, 0.455f, 0.026f), Vector3.one * 0.016f, i % 2 == 0 ? m.HeroBlue : m.HeroRed);
            }

            Turn(Cube(piece, "Thumb", new Vector3(0.06f, 0.42f, 0f), new Vector3(0.02f, 0.06f, 0.03f), m.HeroGold), new Vector3(0f, 0f, -30f));
            Sphere(piece, "Gem", new Vector3(0f, 0.405f, 0.028f), Vector3.one * 0.04f, m.HeroRed);
        }

        /// <summary>A hero prop: a red mask on a stand, facing local +z, with two dark eye holes and a gold forehead emblem.</summary>
        private static void HeroMask(Transform piece, Palette m)
        {
            Stand(piece, 0.2f, m);
            Sphere(piece, "Mask", new Vector3(0f, 0.33f, 0.02f), new Vector3(0.17f, 0.22f, 0.06f), m.HeroRed);
            foreach (var (side, x, tilt) in new[] { ("Left", -0.04f, 15f), ("Right", 0.04f, -15f) })
            {
                Turn(Sphere(piece, $"Eye{side}", new Vector3(x, 0.36f, 0.045f), new Vector3(0.05f, 0.025f, 0.02f), m.Soot), new Vector3(0f, 0f, tilt));
            }

            Disc(piece, "Emblem", new Vector3(0f, 0.41f, 0.045f), Vector2.one * 0.035f, 0.006f, m.HeroGold);
        }

        /// <summary>A hero prop: a steel winged helmet on a stand, facing local +z, with a gold band, a nose guard and two tiers of gold wings.</summary>
        private static void HeroWingedHelmet(Transform piece, Palette m)
        {
            Stand(piece, 0.14f, m);
            Sphere(piece, "Dome", new Vector3(0f, 0.24f, 0f), new Vector3(0.22f, 0.2f, 0.24f), m.Steel);
            Cylinder(piece, "Band", new Vector3(0f, 0.2f, 0f), 0.225f, 0.03f, m.HeroGold);
            Cube(piece, "NoseGuard", new Vector3(0f, 0.19f, 0.12f), new Vector3(0.025f, 0.08f, 0.02f), m.Steel);
            foreach (var (side, sign) in new[] { ("Left", -1f), ("Right", 1f) })
            {
                Turn(Cube(piece, $"Wing{side}", new Vector3(sign * 0.12f, 0.3f, -0.02f), new Vector3(0.02f, 0.14f, 0.16f), m.HeroGold), new Vector3(0f, 0f, -sign * 25f));
                Turn(Cube(piece, $"WingTip{side}", new Vector3(sign * 0.14f, 0.36f, -0.05f), new Vector3(0.02f, 0.1f, 0.12f), m.HeroGold), new Vector3(0f, 0f, -sign * 35f));
            }
        }

        /// <summary>
        /// Rule 3.30.3: a studio easel, its canvas toward local -z: two front legs leaning in, a back leg, a mast, a ledge holding a
        /// canvas 0.6 by 0.75 m with colour patches, and a top clamp.
        /// </summary>
        private static void Easel(Transform piece, int index, Palette m)
        {
            foreach (var (side, sign) in new[] { ("West", -1f), ("East", 1f) })
            {
                Turn(Cube(piece, $"Leg{side}", new Vector3(sign * 0.2f, 0.9f, -0.05f), new Vector3(0.04f, 1.8f, 0.04f), m.Wood), new Vector3(0f, 0f, sign * 8f));
            }

            Turn(Cube(piece, "BackLeg", new Vector3(0f, 0.85f, 0.08f), new Vector3(0.04f, 1.75f, 0.04f), m.Wood), new Vector3(-15f, 0f, 0f));
            Cube(piece, "Mast", new Vector3(0f, EaselHeight / 2f, -0.04f), new Vector3(0.04f, EaselHeight, 0.03f), m.Wood);
            Cube(piece, "Ledge", new Vector3(0f, 0.75f, -0.09f), new Vector3(EaselWidth - 0.02f, 0.03f, 0.08f), m.Wood);
            Cube(piece, "Canvas", new Vector3(0f, 1.14f, -0.075f), new Vector3(0.6f, 0.75f, 0.025f), m.Canvas);
            Cube(piece, "Clamp", new Vector3(0f, 1.53f, -0.07f), new Vector3(0.08f, 0.04f, 0.06f), m.Wood);
            var patches = new[] { (-0.12f, 1.25f, 0.22f), (0.1f, 1.08f, 0.26f), (-0.05f, 0.95f, 0.16f) };
            for (var i = 0; i < patches.Length; i++)
            {
                var (x, y, size) = patches[i];
                Disc(piece, $"Paint{i + 1}", new Vector3(x, y, -0.09f - (0.002f * i)), new Vector2(size, size * 0.8f), 0.004f, m.Splash[(i + (2 * index)) % m.Splash.Length]);
            }
        }

        /// <summary>Rule 3.30.3: the craft table, a wood top 1.8 by 0.9 m at 0.74 m on four teal legs.</summary>
        private static void CraftTable(Transform piece, Palette m)
        {
            Cube(piece, "Top", new Vector3(0f, CraftTableHeight - (CaseTop / 2f), 0f), new Vector3(CraftTableLength, CaseTop, CraftTableDepth), m.Wood);
            PlaygroundBuilder.Legs(piece, (CraftTableLength / 2f) - 0.06f, (CraftTableDepth / 2f) - 0.06f, new Vector3(0.06f, CraftTableHeight - CaseTop, 0.06f), m.SplashTeal);
        }

        /// <summary>Rule 3.30.3: the craft table's supplies: three paper stacks, three jars of pencils, a pair of scissors and a glue bottle.</summary>
        private static void CraftSupplies(Transform piece, Palette m)
        {
            var papers = new[] { (-0.6f, -0.15f, 10f, m.Frame), (-0.25f, 0.18f, -8f, m.SplashPink), (0.15f, -0.2f, 4f, m.SplashYellow) };
            for (var i = 0; i < papers.Length; i++)
            {
                var (x, z, yaw, paper) = papers[i];
                Turn(Cube(piece, $"PaperStack{i + 1}", new Vector3(x, 0.015f + (0.005f * i), z), new Vector3(0.3f, 0.03f, 0.21f), paper), new Vector3(0f, yaw, 0f));
            }

            for (var i = 0; i < 3; i++)
            {
                var x = 0.45f + (0.12f * i);
                Cylinder(piece, $"Jar{i + 1}", new Vector3(x, 0.06f, 0.25f), 0.08f, 0.12f, m.Glass);
                for (var k = 0; k < 3; k++)
                {
                    var tilt = (k - 1) * 8f;
                    Turn(Cylinder(piece, $"Pencil{i + 1}_{k + 1}", new Vector3(x + ((k - 1) * 0.015f), 0.13f, 0.25f), 0.01f, 0.18f, m.Splash[(i + k) % m.Splash.Length]), new Vector3(0f, 0f, tilt));
                }
            }

            foreach (var (blade, yaw) in new[] { ("BladeA", 12f), ("BladeB", -12f) })
            {
                Turn(Cube(piece, $"Scissors{blade}", new Vector3(0.55f, 0.004f, -0.2f), new Vector3(0.012f, 0.004f, 0.14f), m.Steel), new Vector3(0f, yaw, 0f));
            }

            Cylinder(piece, "ScissorsHandleA", new Vector3(0.535f, 0.004f, -0.29f), 0.04f, 0.006f, m.HeroRed);
            Cylinder(piece, "ScissorsHandleB", new Vector3(0.565f, 0.004f, -0.29f), 0.04f, 0.006f, m.HeroRed);
            Cylinder(piece, "GlueBottle", new Vector3(0.75f, 0.06f, -0.1f), 0.05f, 0.12f, m.Frame);
            Cylinder(piece, "GlueCap", new Vector3(0.75f, 0.135f, -0.1f), 0.025f, 0.03f, m.SplashOrange);
        }

        /// <summary>
        /// Rule 3.30.3: the painting station, a tall table 1.2 by 0.6 m at 0.95 m with a lower shelf: six paint jars, two cups of brushes
        /// and a palette on the top, a paper stack on the shelf.
        /// </summary>
        private static void PaintingStation(Transform piece, Palette m)
        {
            Cube(piece, "Top", new Vector3(0f, StationHeight - (CaseTop / 2f), 0f), new Vector3(StationLength, CaseTop, StationDepth), m.Wood);
            PlaygroundBuilder.Legs(piece, (StationLength / 2f) - 0.04f, (StationDepth / 2f) - 0.04f, new Vector3(0.05f, StationHeight - CaseTop, 0.05f), m.DarkWood);
            Cube(piece, "LowerShelf", new Vector3(0f, 0.3f, 0f), new Vector3(StationLength - 0.1f, 0.03f, StationDepth - 0.1f), m.Wood);
            Cube(piece, "PaperStack", new Vector3(0.2f, 0.33f, 0f), new Vector3(0.42f, 0.03f, 0.3f), m.Frame);
            for (var i = 0; i < 6; i++)
            {
                var x = -0.5f + (0.09f * i);
                Cylinder(piece, $"PaintJar{i + 1}", new Vector3(x, StationHeight + 0.045f, 0.12f), 0.07f, 0.09f, m.Glass);
                Cylinder(piece, $"Paint{i + 1}", new Vector3(x, StationHeight + 0.035f, 0.12f), 0.06f, 0.06f, m.Splash[i % m.Splash.Length]);
            }

            for (var c = 0; c < 2; c++)
            {
                var x = 0.25f + (0.2f * c);
                Cylinder(piece, $"BrushCup{c + 1}", new Vector3(x, StationHeight + 0.06f, 0.1f), 0.09f, 0.12f, m.Steel);
                for (var b = 0; b < 4; b++)
                {
                    var tilt = (b - 1.5f) * 7f;
                    var bx = x + ((b - 1.5f) * 0.015f);
                    Turn(Cylinder(piece, $"Brush{c + 1}_{b + 1}", new Vector3(bx, StationHeight + 0.15f, 0.1f), 0.01f, 0.25f, m.Wood), new Vector3(0f, 0f, tilt));
                    Cube(piece, $"BrushTip{c + 1}_{b + 1}", new Vector3(bx - (Mathf.Sin(tilt * Mathf.Deg2Rad) * 0.125f), StationHeight + 0.28f, 0.1f), new Vector3(0.014f, 0.03f, 0.014f), m.Splash[(b + c) % m.Splash.Length]);
                }
            }

            Cylinder(piece, "Palette", new Vector3(-0.2f, StationHeight + 0.005f, -0.12f), 0.3f, 0.01f, m.Wood);
            for (var i = 0; i < 4; i++)
            {
                var angle = 90f * i * Mathf.Deg2Rad;
                Cylinder(piece, $"PaletteDab{i + 1}", new Vector3(-0.2f + (Mathf.Cos(angle) * 0.09f), StationHeight + 0.012f, -0.12f + (Mathf.Sin(angle) * 0.09f)), 0.05f, 0.004f, m.Splash[(i + 2) % m.Splash.Length]);
            }
        }

        /// <summary>
        /// Rule 3.30.3: a floor-to-ceiling supply shelf, a white case 1.75 by 3.45 by 0.4 m with a shelf every 0.49 m; its levels hold in
        /// turn coloured bins, jars of buttons and pom-poms, and paper stacks with upright paper rolls.
        /// </summary>
        private static void SupplyShelf(Transform piece, int index, Palette m)
        {
            var half = ShelfUnitLength / 2f;
            Cube(piece, "Back", new Vector3(0f, ShelfUnitHeight / 2f, (ShelfUnitDepth / 2f) - 0.01f), new Vector3(ShelfUnitLength, ShelfUnitHeight, 0.02f), m.Frame);
            Cube(piece, "SideWest", new Vector3(-half + 0.015f, ShelfUnitHeight / 2f, 0f), new Vector3(0.03f, ShelfUnitHeight, ShelfUnitDepth), m.Frame);
            Cube(piece, "SideEast", new Vector3(half - 0.015f, ShelfUnitHeight / 2f, 0f), new Vector3(0.03f, ShelfUnitHeight, ShelfUnitDepth), m.Frame);
            Cube(piece, "Top", new Vector3(0f, ShelfUnitHeight - 0.015f, 0f), new Vector3(ShelfUnitLength, 0.03f, ShelfUnitDepth), m.Frame);
            var inner = ShelfUnitLength - 0.06f;
            var levels = Mathf.FloorToInt((ShelfUnitHeight - 0.03f) / ShelfPitch) + 1;
            for (var level = 0; level < levels; level++)
            {
                var y = ShelfPitch * level;
                var label = level + 1;
                Cube(piece, $"Shelf{label}", new Vector3(0f, y + 0.015f, 0f), new Vector3(inner, 0.03f, ShelfUnitDepth - 0.02f), m.Frame);
                var floor = y + 0.03f;
                var colour = level + (3 * index);
                switch ((level + index) % 3)
                {
                    case 0:
                        const int bins = 3;
                        var pitch = inner / bins;
                        for (var b = 0; b < bins; b++)
                        {
                            var x = (-inner / 2f) + (pitch * (b + 0.5f));
                            Cube(piece, $"Bin{label}_{b + 1}", new Vector3(x, floor + 0.15f, -0.01f), new Vector3(pitch - 0.08f, 0.3f, 0.34f), m.Splash[(colour + b) % m.Splash.Length]);
                            Cube(piece, $"BinLabel{label}_{b + 1}", new Vector3(x, floor + 0.2f, -0.182f), new Vector3(0.14f, 0.07f, 0.004f), m.Frame);
                        }

                        break;
                    case 1:
                        const int jars = 8;
                        for (var j = 0; j < jars; j++)
                        {
                            var x = (-inner / 2f) + (inner * (j + 0.5f) / jars);
                            Cylinder(piece, $"Jar{label}_{j + 1}", new Vector3(x, floor + 0.09f, -0.02f), 0.13f, 0.18f, m.Glass);
                            Cylinder(piece, $"JarFill{label}_{j + 1}", new Vector3(x, floor + 0.065f, -0.02f), 0.115f, 0.12f, m.Splash[(colour + j) % m.Splash.Length]);
                            Cylinder(piece, $"JarLid{label}_{j + 1}", new Vector3(x, floor + 0.19f, -0.02f), 0.135f, 0.02f, m.Steel);
                        }

                        break;
                    default:
                        for (var s = 0; s < 4; s++)
                        {
                            var x = (-inner / 2f) + 0.2f + (0.24f * s);
                            Cube(piece, $"Paper{label}_{s + 1}", new Vector3(x, floor + 0.03f + (0.01f * s), -0.02f), new Vector3(0.22f, 0.06f + (0.02f * s), 0.3f), m.Splash[(colour + s) % m.Splash.Length]);
                        }

                        for (var r = 0; r < 4; r++)
                        {
                            var x = (inner / 2f) - 0.08f - (0.12f * r);
                            Cylinder(piece, $"PaperRoll{label}_{r + 1}", new Vector3(x, floor + 0.19f, 0.02f), 0.08f, 0.38f, r % 2 == 0 ? m.Frame : m.Splash[(colour + r + 2) % m.Splash.Length]);
                        }

                        break;
                }
            }
        }

        /// <summary>
        /// Rule 3.30.3: a run of studio desk <paramref name="length"/> long along its local x, its back against the wall at local +z: a
        /// wood top 0.76 m high with a teal front edge, a white modesty panel, and white drawer pedestals about 2.2 m apart, each with
        /// three drawers in the splash colours. One collider spans the run.
        /// </summary>
        private static void StudioDesk(Transform root, string name, Vector3 at, float yaw, float length, Palette m)
        {
            var piece = Furniture(
                root, name, FurnitureKind.KID_DESK, at, yaw, new Vector3(length, StudioDeskHeight, StudioDeskDepth),
                new Vector3(0f, StudioDeskHeight, 0f), new Vector2(length, StudioDeskDepth));
            var under = StudioDeskHeight - CaseTop;
            var front = -StudioDeskDepth / 2f;
            Cube(piece, "Top", new Vector3(0f, under + (CaseTop / 2f), 0f), new Vector3(length, CaseTop, StudioDeskDepth), m.Wood);
            Cube(piece, "Edge", new Vector3(0f, under - 0.03f, front + 0.01f), new Vector3(length, 0.06f, 0.02f), m.SplashTeal);
            Cube(piece, "ModestyPanel", new Vector3(0f, (under + 0.1f) / 2f, (StudioDeskDepth / 2f) - (PedestalBack / 2f)), new Vector3(length, under - 0.1f, PedestalBack), m.Frame);
            var offsets = PedestalOffsets(length);
            const int drawers = 3;
            var drawer = (under - 0.16f) / drawers;
            for (var i = 0; i < offsets.Length; i++)
            {
                var x = offsets[i];
                Cube(piece, $"Pedestal{i + 1}", new Vector3(x, (under - 0.06f) / 2f, FrontThickness / 2f), new Vector3(PedestalWidth, under - 0.06f, StudioDeskDepth - FrontThickness), m.Frame);
                for (var d = 0; d < drawers; d++)
                {
                    var y = 0.06f + (drawer * (d + 0.5f));
                    Cube(piece, $"Drawer{i + 1}_{d + 1}", new Vector3(x, y, front + (FrontThickness / 2f)), new Vector3(PedestalWidth - 0.04f, drawer - 0.03f, FrontThickness), m.Splash[(i + d) % m.Splash.Length]);
                    Cube(piece, $"DrawerPull{i + 1}_{d + 1}", new Vector3(x, y, front - 0.01f), new Vector3(0.14f, 0.02f, 0.02f), m.Steel);
                }
            }
        }

        /// <summary>The pedestals' centers along a desk run <paramref name="length"/> long: one at each end and the rest evenly about 2.2 m apart.</summary>
        private static float[] PedestalOffsets(float length)
        {
            var count = Mathf.Max(2, Mathf.RoundToInt(length / PedestalSpacing) + 1);
            var first = (-length / 2f) + (PedestalWidth / 2f) + 0.02f;
            var step = -2f * first / (count - 1);
            return Enumerable.Range(0, count).Select(i => first + (step * i)).ToArray();
        }

        /// <summary>A studio stool 0.62 m high: four steel legs, four foot rails and a round seat in <paramref name="seat"/>.</summary>
        private static void Stool(Transform piece, Material seat, Palette m)
        {
            const float leg = 0.14f;
            PlaygroundBuilder.Legs(piece, leg, leg, new Vector3(0.03f, StoolHeight - 0.05f, 0.03f), m.Steel);
            foreach (var (name, x, z, alongX) in new[] { ("RailSouth", 0f, -leg, true), ("RailNorth", 0f, leg, true), ("RailWest", -leg, 0f, false), ("RailEast", leg, 0f, false) })
            {
                var size = alongX ? new Vector3(2f * leg, 0.02f, 0.02f) : new Vector3(0.02f, 0.02f, 2f * leg);
                Cube(piece, name, new Vector3(x, 0.25f, z), size, m.Steel);
            }

            Cylinder(piece, "Seat", new Vector3(0f, StoolHeight - 0.025f, 0f), StoolDiameter, 0.05f, seat);
        }

        /// <summary>
        /// A collider-less studio rug <paramref name="size"/> across: a border slab in <paramref name="border"/>, a field in
        /// <paramref name="field"/>, and bold stripes across its long side in the other splash colours, each layer standing proud of the last.
        /// </summary>
        private static void StudioRug(Transform piece, Vector2 size, int offset, Material field, Material border, Palette m)
        {
            Cast(Cube(piece, "Rug", new Vector3(0f, RugThickness / 2f, 0f), new Vector3(size.x, RugThickness, size.y), border));
            var inner = new Vector2(size.x - (2f * RugBorder), size.y - (2f * RugBorder));
            Cube(piece, "Field", new Vector3(0f, RugThickness + 0.002f, 0f), new Vector3(inner.x, 0.004f, inner.y), field);
            var alongX = size.x >= size.y;
            var length = alongX ? inner.x : inner.y;
            var width = alongX ? inner.y : inner.x;
            const float pitch = 0.85f;
            var stripes = Mathf.FloorToInt(length / pitch);
            for (var i = 0; i < stripes; i++)
            {
                var along = (-length / 2f) + (pitch * (i + 0.5f));
                var center = alongX ? new Vector3(along, RugThickness + 0.006f, 0f) : new Vector3(0f, RugThickness + 0.006f, along);
                var stripe = alongX ? new Vector3(0.22f, 0.004f, width - 0.2f) : new Vector3(width - 0.2f, 0.004f, 0.22f);
                Cube(piece, $"Stripe{i + 1}", center, stripe, m.Splash[(i + offset + 2) % m.Splash.Length]);
            }
        }

        /// <summary>
        /// Rule 3.30.3: one supply cluster about 1.5 by 0.6 m on the desk run, its origin on the desk top, local +z toward the wall. The
        /// clusters cycle through five kinds: paint, drawing, clay, drying canvases and fabric.
        /// </summary>
        private static void DeskSupplies(Transform piece, int variant, Palette m)
        {
            switch (variant % 5)
            {
                case 0:
                    PaintSupplies(piece, variant, m);
                    break;
                case 1:
                    DrawingSupplies(piece, variant, m);
                    break;
                case 2:
                    ClaySupplies(piece, variant, m);
                    break;
                case 3:
                    DryingCanvases(piece, variant, m);
                    break;
                default:
                    FabricSupplies(piece, variant, m);
                    break;
            }
        }

        /// <summary>Twelve paint jars with coloured lids in two rows, three cups of brushes, a palette with dabs, a water jar and a stack of watercolour paper.</summary>
        private static void PaintSupplies(Transform piece, int offset, Palette m)
        {
            for (var row = 0; row < 2; row++)
            {
                for (var i = 0; i < 6; i++)
                {
                    var index = (row * 6) + i + 1;
                    var x = -0.68f + (0.09f * i);
                    var z = 0.18f - (0.1f * row);
                    var colour = m.Splash[(i + (3 * row) + offset) % m.Splash.Length];
                    Cylinder(piece, $"PaintJar{index}", new Vector3(x, 0.045f, z), 0.075f, 0.09f, m.Glass);
                    Cylinder(piece, $"Paint{index}", new Vector3(x, 0.035f, z), 0.065f, 0.065f, colour);
                    Cylinder(piece, $"PaintLid{index}", new Vector3(x, 0.095f, z), 0.078f, 0.01f, colour);
                }
            }

            for (var c = 0; c < 3; c++)
            {
                var x = -0.08f + (0.15f * c);
                Cylinder(piece, $"BrushCup{c + 1}", new Vector3(x, 0.06f, 0.18f), 0.09f, 0.12f, m.Steel);
                for (var b = 0; b < 5; b++)
                {
                    var tilt = (b - 2f) * 7f;
                    var bx = x + ((b - 2f) * 0.012f);
                    Turn(Cylinder(piece, $"Brush{c + 1}_{b + 1}", new Vector3(bx, 0.15f, 0.18f), 0.01f, 0.25f, m.Wood), new Vector3(0f, 0f, tilt));
                    Cube(piece, $"BrushTip{c + 1}_{b + 1}", new Vector3(bx - (Mathf.Sin(tilt * Mathf.Deg2Rad) * 0.125f), 0.28f, 0.18f), new Vector3(0.014f, 0.03f, 0.014f), m.Splash[(b + c + offset) % m.Splash.Length]);
                }
            }

            Cylinder(piece, "Palette", new Vector3(0.05f, 0.005f, -0.14f), 0.32f, 0.01f, m.Wood);
            for (var i = 0; i < 5; i++)
            {
                var angle = 72f * i * Mathf.Deg2Rad;
                Cylinder(piece, $"PaletteDab{i + 1}", new Vector3(0.05f + (Mathf.Cos(angle) * 0.09f), 0.012f, -0.14f + (Mathf.Sin(angle) * 0.09f)), 0.05f, 0.004f, m.Splash[(i + offset) % m.Splash.Length]);
            }

            Cylinder(piece, "WaterJar", new Vector3(0.45f, 0.07f, 0.15f), 0.11f, 0.14f, m.Glass);
            for (var i = 0; i < 3; i++)
            {
                Turn(Cube(piece, $"WatercolourPaper{i + 1}", new Vector3(0.5f, 0.004f + (0.005f * i), -0.14f), new Vector3(0.36f, 0.004f, 0.26f), m.Frame), new Vector3(0f, (i - 1) * 6f, 0f));
            }
        }

        /// <summary>Four stacked sketchbooks, two marker sets in trays, three jars of pencils and two paper stacks.</summary>
        private static void DrawingSupplies(Transform piece, int offset, Palette m)
        {
            for (var i = 0; i < 4; i++)
            {
                var y = 0.012f + (0.024f * i);
                Turn(Cube(piece, $"Sketchbook{i + 1}", new Vector3(-0.5f, y, 0.02f), new Vector3(0.32f, 0.022f, 0.24f), m.Splash[(i + offset) % m.Splash.Length]), new Vector3(0f, (i % 2 == 0 ? 1f : -1f) * 5f * i, 0f));
            }

            Cube(piece, "SketchbookOpen", new Vector3(-0.5f, 0.006f, -0.2f), new Vector3(0.5f, 0.012f, 0.18f), m.Frame);
            Cube(piece, "Sketch", new Vector3(-0.58f, 0.0135f, -0.2f), new Vector3(0.14f, 0.002f, 0.1f), m.Splash[(offset + 3) % m.Splash.Length]);

            for (var set = 0; set < 2; set++)
            {
                var x = -0.12f + (0.3f * set);
                Cube(piece, $"MarkerTray{set + 1}", new Vector3(x, 0.015f, 0.16f), new Vector3(0.26f, 0.03f, 0.12f), m.Frame);
                for (var k = 0; k < 10; k++)
                {
                    var mx = x - 0.1f + (0.05f * (k % 5));
                    var mz = 0.13f + (0.06f * (k / 5));
                    Cylinder(piece, $"Marker{set + 1}_{k + 1}", new Vector3(mx, 0.08f, mz), 0.018f, 0.13f, m.Splash[(k + set + offset) % m.Splash.Length]);
                }
            }

            for (var j = 0; j < 3; j++)
            {
                var x = 0.45f + (0.12f * j);
                Cylinder(piece, $"PencilJar{j + 1}", new Vector3(x, 0.06f, 0.18f), 0.08f, 0.12f, m.Glass);
                for (var k = 0; k < 5; k++)
                {
                    var tilt = (k - 2f) * 7f;
                    Turn(Cylinder(piece, $"Pencil{j + 1}_{k + 1}", new Vector3(x + ((k - 2f) * 0.01f), 0.13f, 0.18f), 0.01f, 0.18f, m.Splash[(j + k + offset) % m.Splash.Length]), new Vector3(0f, 0f, tilt));
                }
            }

            Cube(piece, "PaperStack1", new Vector3(0.2f, 0.02f, -0.15f), new Vector3(0.3f, 0.04f, 0.21f), m.Frame);
            Turn(Cube(piece, "PaperStack2", new Vector3(0.55f, 0.015f, -0.15f), new Vector3(0.3f, 0.03f, 0.21f), m.Splash[(offset + 1) % m.Splash.Length]), new Vector3(0f, 8f, 0f));
        }

        /// <summary>A cutting mat with a ruler and a craft knife, five clay blocks, clay pieces on the mat, a rolling pin and a cup of clay tools.</summary>
        private static void ClaySupplies(Transform piece, int offset, Palette m)
        {
            Cube(piece, "CuttingMat", new Vector3(-0.2f, 0.002f, -0.02f), new Vector3(0.6f, 0.004f, 0.45f), m.SplashGreen);
            Cube(piece, "Ruler", new Vector3(-0.2f, 0.006f, 0.17f), new Vector3(0.45f, 0.004f, 0.03f), m.Steel);
            Turn(Cube(piece, "CraftKnife", new Vector3(-0.4f, 0.01f, -0.15f), new Vector3(0.14f, 0.012f, 0.014f), m.SplashOrange), new Vector3(0f, 20f, 0f));
            for (var i = 0; i < 5; i++)
            {
                Cube(piece, $"ClayBlock{i + 1}", new Vector3(0.25f + (0.11f * i), 0.025f, 0.17f), new Vector3(0.09f, 0.05f, 0.06f), m.Splash[(i + offset) % m.Splash.Length]);
            }

            Sphere(piece, "ClayBall1", new Vector3(-0.3f, 0.034f, -0.05f), Vector3.one * 0.06f, m.Splash[(offset + 1) % m.Splash.Length]);
            Sphere(piece, "ClayBall2", new Vector3(-0.2f, 0.029f, 0.05f), Vector3.one * 0.05f, m.Splash[(offset + 3) % m.Splash.Length]);
            Cylinder(piece, "ClayPot", new Vector3(-0.08f, 0.04f, -0.06f), 0.09f, 0.07f, m.SplashOrange);
            Sphere(piece, "ClayFigureBody", new Vector3(-0.1f, 0.044f, 0.08f), new Vector3(0.07f, 0.08f, 0.07f), m.Splash[(offset + 4) % m.Splash.Length]);
            Sphere(piece, "ClayFigureHead", new Vector3(-0.1f, 0.105f, 0.08f), Vector3.one * 0.05f, m.Splash[(offset + 4) % m.Splash.Length]);
            Turn(Cylinder(piece, "RollingPin", new Vector3(0.4f, 0.025f, -0.12f), 0.05f, 0.32f, m.Wood), new Vector3(0f, 0f, 90f));
            Cylinder(piece, "ToolCup", new Vector3(0.65f, 0.06f, 0.0f), 0.08f, 0.12f, m.SplashPurple);
            for (var k = 0; k < 4; k++)
            {
                Turn(Cylinder(piece, $"ClayTool{k + 1}", new Vector3(0.65f + ((k - 1.5f) * 0.012f), 0.14f, 0f), 0.012f, 0.2f, m.Wood), new Vector3(0f, 0f, (k - 1.5f) * 8f));
            }
        }

        /// <summary>A drying rack of five small painted canvases standing in slots, two canvases leaning against the wall, and six paint tubes.</summary>
        private static void DryingCanvases(Transform piece, int offset, Palette m)
        {
            Cube(piece, "DryingRackBase", new Vector3(-0.35f, 0.01f, 0.02f), new Vector3(0.62f, 0.02f, 0.26f), m.Wood);
            for (var i = 0; i < 6; i++)
            {
                Cube(piece, $"DryingRackPeg{i + 1}", new Vector3(-0.65f + (0.12f * i), 0.06f, 0.02f), new Vector3(0.01f, 0.08f, 0.24f), m.DarkWood);
            }

            for (var i = 0; i < 5; i++)
            {
                var x = -0.59f + (0.12f * i);
                Cube(piece, $"DryingCanvas{i + 1}", new Vector3(x, 0.14f, 0.02f), new Vector3(0.02f, 0.24f, 0.22f), m.Canvas);
                Cube(piece, $"DryingPaint{i + 1}", new Vector3(x - 0.012f, 0.15f, 0.02f), new Vector3(0.004f, 0.14f, 0.14f), m.Splash[(i + offset) % m.Splash.Length]);
            }

            for (var i = 0; i < 2; i++)
            {
                var lean = new GameObject($"LeaningCanvas{i + 1}") { layer = piece.gameObject.layer }.transform;
                lean.SetParent(piece, false);
                lean.localPosition = new Vector3(0.15f + (0.35f * i), 0f, 0.26f);
                lean.localRotation = Quaternion.Euler(12f, 0f, 0f);
                var height = 0.42f - (0.08f * i);
                Cube(lean, "Canvas", new Vector3(0f, height / 2f, 0f), new Vector3(0.32f, height, 0.025f), m.Canvas);
                Cube(lean, "PaintA", new Vector3(-0.05f, height * 0.6f, -0.015f), new Vector3(0.16f, height * 0.4f, 0.004f), m.Splash[(i + offset + 2) % m.Splash.Length]);
                Cube(lean, "PaintB", new Vector3(0.06f, height * 0.35f, -0.018f), new Vector3(0.12f, height * 0.3f, 0.004f), m.Splash[(i + offset + 4) % m.Splash.Length]);
            }

            for (var i = 0; i < 6; i++)
            {
                Turn(Cylinder(piece, $"PaintTube{i + 1}", new Vector3(-0.1f + (0.05f * i), 0.015f, -0.2f), 0.03f, 0.14f, m.Splash[(i + offset) % m.Splash.Length]), new Vector3(90f, 0f, 0f));
            }
        }

        /// <summary>Three fabric bolts lying along the desk, a rack of thread spools, a pin cushion, scissors and a stack of folded fabric squares.</summary>
        private static void FabricSupplies(Transform piece, int offset, Palette m)
        {
            var bolts = new[] { (0.2f, 0.07f), (0.05f, 0.07f), (0.125f, 0.19f) };
            for (var i = 0; i < bolts.Length; i++)
            {
                var (z, y) = bolts[i];
                Turn(Cylinder(piece, $"FabricBolt{i + 1}", new Vector3(-0.35f, y, z), 0.14f, 0.7f, m.Splash[(i + offset) % m.Splash.Length]), new Vector3(0f, 0f, 90f));
            }

            Cube(piece, "SpoolRack", new Vector3(0.42f, 0.01f, 0.18f), new Vector3(0.36f, 0.02f, 0.1f), m.Wood);
            for (var i = 0; i < 6; i++)
            {
                Cylinder(piece, $"Spool{i + 1}", new Vector3(0.27f + (0.06f * i), 0.045f, 0.18f), 0.04f, 0.05f, m.Splash[(i + offset + 1) % m.Splash.Length]);
            }

            Sphere(piece, "PinCushion", new Vector3(0.62f, 0.03f, -0.05f), new Vector3(0.09f, 0.06f, 0.09f), m.HeroRed);
            foreach (var (blade, yaw) in new[] { ("BladeA", 12f), ("BladeB", -12f) })
            {
                Turn(Cube(piece, $"Scissors{blade}", new Vector3(0.3f, 0.004f, -0.15f), new Vector3(0.012f, 0.004f, 0.14f), m.Steel), new Vector3(0f, yaw, 0f));
            }

            for (var i = 0; i < 4; i++)
            {
                Turn(Cube(piece, $"FabricSquare{i + 1}", new Vector3(-0.3f, 0.008f + (0.016f * i), -0.19f), new Vector3(0.3f, 0.016f, 0.2f), m.Splash[(i + offset + 3) % m.Splash.Length]), new Vector3(0f, (i - 1.5f) * 5f, 0f));
            }
        }

        /// <summary>Rule 3.30.3: a round bin 0.5 m across of seven fabric bolts standing on end, leaning a little outward.</summary>
        private static void FabricBolts(Transform piece, Palette m)
        {
            Cylinder(piece, "Bin", new Vector3(0f, BoltBinHeight / 2f, 0f), BoltBinDiameter, BoltBinHeight, m.Wood);
            Cylinder(piece, "Rim", new Vector3(0f, BoltBinHeight - 0.015f, 0f), BoltBinDiameter + 0.02f, 0.03f, m.DarkWood);
            for (var i = 0; i < 7; i++)
            {
                var angle = 60f * i * Mathf.Deg2Rad;
                var radius = i == 6 ? 0f : 0.14f;
                var x = Mathf.Cos(angle) * radius;
                var z = Mathf.Sin(angle) * radius;
                var height = 0.95f + (0.05f * (i % 4));
                Turn(Cylinder(piece, $"Bolt{i + 1}", new Vector3(x, 0.05f + (height / 2f), z), 0.11f, height, m.Splash[i % m.Splash.Length]), new Vector3(z * 30f, 0f, -x * 30f));
            }
        }

        /// <summary>Rule 3.30.3: a round wicker basket 0.42 m across holding four yarn balls, one trailing a strand.</summary>
        private static void YarnBasket(Transform piece, int index, Palette m)
        {
            Cylinder(piece, "Basket", new Vector3(0f, BasketHeight / 2f, 0f), BasketDiameter, BasketHeight, m.Wood);
            Cylinder(piece, "Rim", new Vector3(0f, BasketHeight - 0.015f, 0f), BasketDiameter + 0.02f, 0.03f, m.DarkWood);
            var balls = new[] { (-0.08f, -0.06f), (0.08f, -0.05f), (0f, 0.08f), (0.01f, 0f) };
            for (var i = 0; i < balls.Length; i++)
            {
                var y = i == balls.Length - 1 ? BasketHeight + 0.06f : BasketHeight - 0.01f;
                Sphere(piece, $"YarnBall{i + 1}", new Vector3(balls[i].Item1, y, balls[i].Item2), Vector3.one * 0.14f, m.Splash[(i + index) % m.Splash.Length]);
            }

            Turn(Cube(piece, "Strand", new Vector3(0.16f, BasketHeight * 0.6f, -0.17f), new Vector3(0.008f, BasketHeight * 0.8f, 0.008f), m.Splash[index % m.Splash.Length]), new Vector3(20f, 0f, -10f));
        }

        /// <summary>
        /// Rule 3.30.4: the full-size tub, 1.8 by 0.85 m, in the corner of the south and east walls: a white body with a tiled basin, a spout and a shower head on
        /// the east wall, an L-shaped curtain rod at 2.0 m along its open side and back to the south wall, and a curtain gathered at the
        /// east end. One collider encloses it.
        /// </summary>
        private static void Tub(Transform piece, Palette m)
        {
            var halfLength = TubLength / 2f;
            var halfWidth = TubWidth / 2f;
            Cube(piece, "TubBody", new Vector3(0f, TubHeight / 2f, 0f), new Vector3(TubLength, TubHeight, TubWidth), m.Frame);
            Cube(piece, "TubBasin", new Vector3(0f, TubHeight + 0.002f, 0f), new Vector3(TubLength - 0.2f, 0.004f, TubWidth - 0.2f), m.Tile);
            Cube(piece, "TubSpout", new Vector3(halfLength - 0.09f, TubHeight + 0.2f, 0f), new Vector3(0.18f, 0.04f, 0.05f), m.Steel);
            Cube(piece, "ShowerArm", new Vector3(halfLength - 0.15f, 1.95f, 0f), new Vector3(0.3f, 0.025f, 0.025f), m.Steel);
            Cylinder(piece, "ShowerHead", new Vector3(halfLength - 0.3f, 1.93f, 0f), 0.18f, 0.02f, m.Steel);
            Cube(piece, "ValvePlate", new Vector3(halfLength - 0.005f, 1.1f, 0f), new Vector3(0.01f, 0.16f, 0.16f), m.Steel);

            var rodZ = halfWidth - 0.02f;
            var rod = Cylinder(piece, "CurtainRod", new Vector3(0f, CurtainRodY, rodZ), 0.025f, TubLength, m.Steel);
            rod.transform.localRotation = Quaternion.Euler(0f, 0f, 90f);
            var returnLength = rodZ + halfWidth;
            var back = Cylinder(piece, "CurtainRodReturn", new Vector3(-halfLength + 0.0125f, CurtainRodY, rodZ - (returnLength / 2f)), 0.025f, returnLength, m.Steel);
            back.transform.localRotation = Quaternion.Euler(90f, 0f, 0f);

            const float curtainBottom = 0.7f;
            var curtainTop = CurtainRodY - 0.03f;
            for (var i = 0; i < 3; i++)
            {
                var z = rodZ + (i % 2 == 0 ? 0f : -0.02f);
                Cube(piece, $"Curtain{i + 1}", new Vector3(halfLength - 0.15f - (0.18f * i), (curtainBottom + curtainTop) / 2f, z), new Vector3(0.2f, curtainTop - curtainBottom, 0.03f), m.Linen);
            }

            Enclose(piece);
        }

        /// <summary>The double vanity, its origin on the wall at the floor and local +z into the room: a cabinet with doors, a stone counter, two basins and faucets.</summary>
        private static void Vanity(Transform piece, Palette m)
        {
            var body = VanityDepth - FrontThickness;
            Cube(piece, "Cabinet", new Vector3(0f, VanityCabinet / 2f, body / 2f), new Vector3(VanityWidth, VanityCabinet, body), m.DarkWood);
            Cube(piece, "Countertop", new Vector3(0f, VanityCabinet + (VanityCounter / 2f), VanityDepth / 2f), new Vector3(VanityWidth, VanityCounter, VanityDepth), m.Stone);
            var top = VanityCabinet + VanityCounter;
            var bay = VanityWidth / 2f;
            for (var i = 0; i < 2; i++)
            {
                var x = (-VanityWidth / 2f) + (bay * (i + 0.5f));
                var label = $"Sink{i + 1}";
                PlaygroundBuilder.Part(PrimitiveType.Cylinder, label + "Basin", piece, new Vector3(x, top + 0.001f, (VanityDepth / 2f) + 0.03f), new Vector3(0.42f, 0.001f, 0.34f), m.Frame);
                Cylinder(piece, label + "Faucet", new Vector3(x, top + 0.08f, 0.08f), 0.03f, 0.16f, m.Steel);
                Cube(piece, label + "Spout", new Vector3(x, top + 0.15f, 0.14f), new Vector3(0.025f, 0.025f, 0.14f), m.Steel);
                foreach (var (side, offset) in new[] { ("Left", -bay / 4f), ("Right", bay / 4f) })
                {
                    Cube(piece, label + "Door" + side, new Vector3(x + offset, (VanityCabinet / 2f) + 0.03f, VanityDepth - (FrontThickness / 2f)), new Vector3((bay / 2f) - 0.02f, VanityCabinet - 0.14f, FrontThickness), m.Wood);
                }
            }
        }

        /// <summary>The toilet against the wall, its origin on the wall and local +z into the room: a tank with a lid, a round bowl and a seat.</summary>
        private static void Toilet(Transform piece, Palette m)
        {
            Cube(piece, "Tank", new Vector3(0f, 0.6f, 0.1f), new Vector3(0.48f, 0.38f, 0.2f), m.Frame);
            Cube(piece, "TankLid", new Vector3(0f, 0.805f, 0.11f), new Vector3(0.5f, 0.03f, 0.22f), m.Frame);
            PlaygroundBuilder.Part(PrimitiveType.Cylinder, "Bowl", piece, new Vector3(0f, 0.2f, 0.44f), new Vector3(0.38f, 0.2f, 0.5f), m.Frame);
            PlaygroundBuilder.Part(PrimitiveType.Cylinder, "Seat", piece, new Vector3(0f, 0.41f, 0.44f), new Vector3(0.4f, 0.01f, 0.52f), m.Frame);
        }

        /// <summary>A collider-less towel bar on two posts with a towel over it; its origin on the wall at the bar's height.</summary>
        private static void TowelBar(Transform piece, Palette m)
        {
            var postX = (TowelBarLength / 2f) - 0.03f;
            Cube(piece, "PostLeft", new Vector3(-postX, 0f, TowelBarStandoff / 2f), new Vector3(0.03f, 0.03f, TowelBarStandoff), m.Steel);
            Cube(piece, "PostRight", new Vector3(postX, 0f, TowelBarStandoff / 2f), new Vector3(0.03f, 0.03f, TowelBarStandoff), m.Steel);
            var bar = Cylinder(piece, "Bar", new Vector3(0f, 0f, TowelBarStandoff - 0.01f), 0.02f, TowelBarLength, m.Steel);
            bar.transform.localRotation = Quaternion.Euler(0f, 0f, 90f);
            Cube(piece, "Towel", new Vector3(0f, -0.29f, TowelBarStandoff - 0.01f), new Vector3(0.5f, 0.6f, 0.02f), m.Fabric);
        }

        /// <summary>
        /// Rule 3.30.4: the glass shower, 1.2 m square in the north-east corner, its origin at the floor center: a tiled tray with a
        /// drain, tile cladding on the east and north walls, a fixed glass panel on the south side and on the west side's north half, a
        /// glass door on the west side's south half with a pull, steel corner posts and rails, a rain head on an arm from the east wall,
        /// a valve, and a corner shelf of bottles. One collider encloses it.
        /// </summary>
        private static void Shower(Transform piece, Palette m)
        {
            var half = ShowerSide / 2f;
            var glassY = ShowerTray + (ShowerGlassHeight / 2f);
            var cladHeight = ShowerGlassHeight + 0.1f;
            Cube(piece, "Tray", new Vector3(0f, ShowerTray / 2f, 0f), new Vector3(ShowerSide, ShowerTray, ShowerSide), m.Tile);
            PlaygroundBuilder.Part(PrimitiveType.Cylinder, "Drain", piece, new Vector3(0f, ShowerTray + 0.001f, 0f), new Vector3(0.1f, 0.001f, 0.1f), m.Steel);
            Cube(piece, "CladdingEast", new Vector3(half - (ShowerCladding / 2f), ShowerTray + (cladHeight / 2f), 0f), new Vector3(ShowerCladding, cladHeight, ShowerSide), m.Tile);
            Cube(piece, "CladdingNorth", new Vector3(-ShowerCladding / 2f, ShowerTray + (cladHeight / 2f), half - (ShowerCladding / 2f)), new Vector3(ShowerSide - ShowerCladding, cladHeight, ShowerCladding), m.Tile);

            Glass(Cube(piece, "GlassSouth", new Vector3(0f, glassY, -half + (ShowerGlass / 2f)), new Vector3(ShowerSide, ShowerGlassHeight, ShowerGlass), m.Glass));
            var fixedLength = ShowerSide - ShowerDoorWidth;
            Glass(Cube(piece, "GlassWest", new Vector3(-half + (ShowerGlass / 2f), glassY, half - (fixedLength / 2f)), new Vector3(ShowerGlass, ShowerGlassHeight, fixedLength), m.Glass));
            var doorX = -half + (ShowerGlass * 2.5f);
            var doorZ = -half + (ShowerDoorWidth / 2f);
            Glass(Cube(piece, "GlassDoor", new Vector3(doorX, glassY, doorZ), new Vector3(ShowerGlass, ShowerGlassHeight - 0.02f, ShowerDoorWidth - 0.02f), m.Glass));
            Cube(piece, "DoorPull", new Vector3(-half + 0.005f, 1.05f, doorZ + (ShowerDoorWidth / 2f) - 0.08f), new Vector3(0.02f, 0.3f, 0.02f), m.Steel);

            var railY = ShowerTray + ShowerGlassHeight + 0.01f;
            Cube(piece, "PostSouthWest", new Vector3(-half + 0.01f, glassY, -half + 0.01f), new Vector3(0.02f, ShowerGlassHeight, 0.02f), m.Steel);
            Cube(piece, "RailSouth", new Vector3(0f, railY, -half + 0.01f), new Vector3(ShowerSide, 0.02f, 0.02f), m.Steel);
            Cube(piece, "RailWest", new Vector3(-half + 0.01f, railY, 0f), new Vector3(0.02f, 0.02f, ShowerSide), m.Steel);

            const float arm = 0.4f;
            const float rainY = 2.2f;
            Cube(piece, "RainArm", new Vector3(half - (arm / 2f), rainY, 0f), new Vector3(arm, 0.02f, 0.02f), m.Steel);
            PlaygroundBuilder.Part(PrimitiveType.Cylinder, "RainHead", piece, new Vector3(half - arm, rainY - 0.02f, 0f), new Vector3(0.3f, 0.01f, 0.3f), m.Steel);
            Cube(piece, "ValvePlate", new Vector3(half - ShowerCladding - 0.005f, 1.1f, -0.2f), new Vector3(0.01f, 0.16f, 0.16f), m.Steel);
            Cube(piece, "ValveHandle", new Vector3(half - ShowerCladding - 0.04f, 1.1f, -0.2f), new Vector3(0.06f, 0.025f, 0.12f), m.Steel);

            const float shelfSide = 0.25f;
            var corner = half - ShowerCladding - (shelfSide / 2f);
            Cube(piece, "CornerShelf", new Vector3(corner, 1.3f, corner), new Vector3(shelfSide, 0.02f, shelfSide), m.Stone);
            for (var i = 0; i < 3; i++)
            {
                Cylinder(piece, $"Bottle{i + 1}", new Vector3(corner - 0.07f + (0.07f * i), 1.31f + 0.09f, corner + 0.04f - (0.04f * i)), 0.055f, 0.18f, m.Splash[(i * 2) % m.Splash.Length]);
            }
        }

        /// <summary>A collider-less glass part: casting no shadow.</summary>
        private static void Glass(Renderer part) => part.shadowCastingMode = ShadowCastingMode.Off;

        /// <summary>A collider-less vanity mirror 0.95 by 1.0 m on the wall, its origin on the wall face at its center, local +z into the room: a white frame and the glass.</summary>
        private static void BathMirror(Transform piece, Palette m)
        {
            Cube(piece, "Frame", new Vector3(0f, 0f, 0.005f), new Vector3(MirrorWidth + 0.06f, MirrorHeight + 0.06f, 0.01f), m.Frame);
            Cube(piece, "Glass", new Vector3(0f, 0f, 0.015f), new Vector3(MirrorWidth, MirrorHeight, 0.01f), m.Mirror);
        }

        /// <summary>
        /// Rule 3.30.4: the linen cabinet, 0.9 by 2.2 by 0.45 m, its back against the wall at local +z: a white case on a dark plinth,
        /// two doors with pulls below 1.0 m, and open shelves above holding stacks of folded towels.
        /// </summary>
        private static void LinenCabinet(Transform piece, Palette m)
        {
            var half = LinenWidth / 2f;
            Cube(piece, "Back", new Vector3(0f, LinenHeight / 2f, (LinenDepth / 2f) - 0.01f), new Vector3(LinenWidth, LinenHeight, 0.02f), m.Frame);
            Cube(piece, "SideWest", new Vector3(-half + 0.015f, LinenHeight / 2f, 0f), new Vector3(0.03f, LinenHeight, LinenDepth), m.Frame);
            Cube(piece, "SideEast", new Vector3(half - 0.015f, LinenHeight / 2f, 0f), new Vector3(0.03f, LinenHeight, LinenDepth), m.Frame);
            Cube(piece, "Top", new Vector3(0f, LinenHeight - 0.015f, 0f), new Vector3(LinenWidth, 0.03f, LinenDepth), m.Frame);
            var inner = LinenWidth - 0.06f;
            Cube(piece, "Plinth", new Vector3(0f, 0.04f, 0.01f), new Vector3(inner, 0.08f, LinenDepth - 0.02f), m.DarkWood);
            var doorHeight = LinenDoorHeight - 0.1f;
            foreach (var (side, sign) in new[] { ("West", -1f), ("East", 1f) })
            {
                var x = sign * inner / 4f;
                Cube(piece, $"Door{side}", new Vector3(x, 0.09f + (doorHeight / 2f), (-LinenDepth / 2f) + 0.01f), new Vector3((inner / 2f) - 0.01f, doorHeight, 0.02f), m.Frame);
                Cube(piece, $"DoorPull{side}", new Vector3(sign * 0.04f, 0.09f + (doorHeight * 0.75f), (-LinenDepth / 2f) - 0.01f), new Vector3(0.02f, 0.2f, 0.02f), m.Steel);
            }

            var shelves = new[] { LinenDoorHeight, 1.4f, 1.8f };
            for (var s = 0; s < shelves.Length; s++)
            {
                var y = shelves[s];
                Cube(piece, $"Shelf{s + 1}", new Vector3(0f, y, 0f), new Vector3(inner, 0.03f, LinenDepth - 0.02f), m.Frame);
                for (var stack = 0; stack < 2; stack++)
                {
                    var x = (stack == 0 ? -1f : 1f) * inner / 4f;
                    for (var t = 0; t < 3; t++)
                    {
                        var towel = (s + stack + t) % 3 == 0 ? m.Linen : (t == 1 ? m.Fabric : m.Splash[(s + stack) % m.Splash.Length]);
                        Cube(piece, $"Towel{s + 1}_{stack + 1}_{t + 1}", new Vector3(x, y + 0.015f + 0.04f + (0.08f * t), -0.02f), new Vector3((inner / 2f) - 0.06f, 0.08f, LinenDepth - 0.1f), towel);
                    }
                }
            }
        }

        /// <summary>A furniture piece's root on layer Environment: one BoxCollider from the floor up to <paramref name="size"/> and <c>FurnitureAuthoring</c> labelled with its name.</summary>
        private static Transform Furniture(Transform root, string name, FurnitureKind kind, Vector3 position, float yaw, Vector3 size, Vector3 topCenter, Vector2 topSize)
        {
            var piece = new GameObject(name) { layer = PlaygroundBuilder.EnvironmentLayer };
            piece.transform.SetParent(root, false);
            piece.transform.SetPositionAndRotation(position, Quaternion.Euler(0f, yaw, 0f));
            var box = piece.AddComponent<BoxCollider>();
            box.center = new Vector3(0f, size.y / 2f, 0f);
            box.size = size;
            piece.AddComponent<FurnitureAuthoring>().Configure(kind, name, topCenter, topSize);
            return piece.transform;
        }

        /// <summary>A collider-less dressing piece's root holding <see cref="DecorAuthoring"/> of its kind and room.</summary>
        private static Transform Decor(Transform root, string name, DecorKind kind, string roomId, Vector3 position, Quaternion rotation)
        {
            var piece = new GameObject(name) { layer = PlaygroundBuilder.EnvironmentLayer };
            piece.transform.SetParent(root, false);
            piece.transform.SetPositionAndRotation(position, rotation);
            piece.AddComponent<DecorAuthoring>().Configure(kind, roomId);
            return piece.transform;
        }

        /// <summary>Adds one <c>BoxCollider</c> to <paramref name="piece"/>, in its local space, around every part's mesh.</summary>
        private static void Enclose(Transform piece)
        {
            var bounds = new Bounds();
            var first = true;
            foreach (var filter in piece.GetComponentsInChildren<MeshFilter>())
            {
                var mesh = filter.sharedMesh.bounds;
                for (var i = 0; i < 8; i++)
                {
                    var sign = new Vector3((i & 1) == 0 ? -1f : 1f, (i & 2) == 0 ? -1f : 1f, (i & 4) == 0 ? -1f : 1f);
                    var corner = piece.InverseTransformPoint(filter.transform.TransformPoint(mesh.center + Vector3.Scale(mesh.extents, sign)));
                    if (first)
                    {
                        bounds = new Bounds(corner, Vector3.zero);
                        first = false;
                    }
                    else
                    {
                        bounds.Encapsulate(corner);
                    }
                }
            }

            var collider = piece.gameObject.AddComponent<BoxCollider>();
            collider.center = bounds.center;
            collider.size = bounds.size;
        }

        private static Renderer Cube(Transform parent, string name, Vector3 center, Vector3 size, Material material) =>
            PlaygroundBuilder.Part(PrimitiveType.Cube, name, parent, center, size, material);

        /// <summary>A cylinder of <paramref name="diameter"/> and <paramref name="height"/>; the primitive is 2 units tall, so its y scale is half the height.</summary>
        private static Renderer Cylinder(Transform parent, string name, Vector3 center, float diameter, float height, Material material) =>
            PlaygroundBuilder.Part(PrimitiveType.Cylinder, name, parent, center, new Vector3(diameter, height / 2f, diameter), material);

        private static Renderer Sphere(Transform parent, string name, Vector3 center, Vector3 size, Material material) =>
            PlaygroundBuilder.Part(PrimitiveType.Sphere, name, parent, center, size, material);

        /// <summary>A flat oval disc <paramref name="size"/> across facing local +z, <paramref name="thickness"/> thick.</summary>
        private static Renderer Disc(Transform parent, string name, Vector3 center, Vector2 size, float thickness, Material material)
        {
            var disc = PlaygroundBuilder.Part(PrimitiveType.Cylinder, name, parent, center, new Vector3(size.x, thickness / 2f, size.y), material);
            disc.transform.localRotation = Quaternion.Euler(90f, 0f, 0f);
            return disc;
        }

        private static Renderer Turn(Renderer part, Vector3 euler)
        {
            part.transform.localRotation = Quaternion.Euler(euler);
            return part;
        }

        /// <summary>Tilts a pillow's top <paramref name="degrees"/> back toward the headboard at local +z.</summary>
        private static void Lean(Renderer part, float degrees) => part.transform.localRotation = Quaternion.Euler(degrees, 0f, 0f);

        private static void Cast(Renderer renderer) => renderer.shadowCastingMode = ShadowCastingMode.On;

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

        /// <summary>A new room transform under <paramref name="house"/> at the origin, so local positions are world positions.</summary>
        private static Transform Room(Transform house, string name)
        {
            var room = new GameObject(name).transform;
            room.SetParent(house, false);
            return room;
        }

        private static Transform NewRoot(Scene scene, string name)
        {
            var root = new GameObject(name) { layer = PlaygroundBuilder.EnvironmentLayer };
            SceneManager.MoveGameObjectToScene(root, scene);
            return root.transform;
        }

        private static void MarkStatic(Transform root)
        {
            foreach (var t in root.GetComponentsInChildren<Transform>(true))
            {
                t.gameObject.isStatic = true;
            }
        }

        /// <summary>The scene's root named <paramref name="name"/>; throws when the house builder has not made it.</summary>
        private static GameObject Root(Scene scene, string name)
        {
            var root = scene.GetRootGameObjects().FirstOrDefault(go => go.name == name);
            if (root == null)
            {
                throw new System.InvalidOperationException($"The house has no root {name}; HouseBuilder.Rebuild builds it before the kids' rooms.");
            }

            return root;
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

        /// <summary>
        /// The material at <c>Assets/Art/Placeholder/&lt;name&gt;.mat</c>, loaded as it is, or created in <paramref name="rgb"/> when it is
        /// missing, metallic by <paramref name="metallic"/>.
        /// </summary>
        private static Material Ensure(string name, int rgb, float metallic)
        {
            var existing = AssetDatabase.LoadAssetAtPath<Material>($"{PlaygroundBuilder.ArtFolder}/{name}.mat");
            if (existing != null)
            {
                return existing;
            }

            var material = PlaygroundBuilder.LitMaterial(name, PlaygroundBuilder.Hex(rgb));
            if (metallic > 0f)
            {
                material.SetFloat("_Metallic", metallic);
                material.SetFloat("_Smoothness", 0.5f);
                EditorUtility.SetDirty(material);
            }

            return material;
        }

        /// <summary>The kids' rooms' materials, loaded once per build; the bold hero and splash colours are created only when missing.</summary>
        private sealed class Palette
        {
            internal Palette()
            {
                Grid = Placeholder("Grid");
                Wall = Placeholder("Wall");
                Glass = Placeholder("Glass");
                Frame = Placeholder("Frame");
                Wood = Placeholder("Wood");
                DarkWood = Placeholder("DarkWood");
                Fabric = Placeholder("Fabric");
                Linen = Placeholder("CurtainFabric");
                Shade = Placeholder("LampShade");
                Canvas = Placeholder("Canvas");
                Carpet = Placeholder("Carpet");
                Steel = Placeholder("Steel");
                Leather = Placeholder("Leather");
                Bronze = Placeholder("Bronze");
                Soot = Placeholder("Soot");
                Stone = Placeholder("Stone");
                Tile = Placeholder("Tile");
                Mirror = Placeholder("Mirror");
                Trim = Placeholder(HouseLighting.EmissiveName);
                HeroRed = Ensure("HeroRed", 0xC8102E, 0f);
                HeroBlue = Ensure("HeroBlue", 0x1F4FB5, 0f);
                HeroGold = Ensure("HeroGold", 0xE0B020, 0.6f);
                SplashPink = Ensure("SplashPink", 0xFF4F9A, 0f);
                SplashTeal = Ensure("SplashTeal", 0x1EC8C8, 0f);
                SplashYellow = Ensure("SplashYellow", 0xFFD23F, 0f);
                SplashPurple = Ensure("SplashPurple", 0x8E44DD, 0f);
                SplashGreen = Ensure("SplashGreen", 0x44C25B, 0f);
                SplashOrange = Ensure("SplashOrange", 0xFF8A2A, 0f);
                Splash = new[] { SplashPink, SplashTeal, SplashYellow, SplashPurple, SplashGreen, SplashOrange, HeroBlue };
            }

            internal Material Grid { get; }

            internal Material Wall { get; }

            internal Material Glass { get; }

            internal Material Frame { get; }

            internal Material Wood { get; }

            internal Material DarkWood { get; }

            internal Material Fabric { get; }

            /// <summary><c>CurtainFabric.mat</c>'s warm off-white, for the sheets, the pillows and the shower curtain.</summary>
            internal Material Linen { get; }

            internal Material Shade { get; }

            internal Material Canvas { get; }

            internal Material Carpet { get; }

            internal Material Steel { get; }

            internal Material Leather { get; }

            internal Material Bronze { get; }

            internal Material Soot { get; }

            internal Material Stone { get; }

            internal Material Tile { get; }

            internal Material Mirror { get; }

            /// <summary><c>HouseEmissive.mat</c>, for the downlights' trims.</summary>
            internal Material Trim { get; }

            internal Material HeroRed { get; }

            internal Material HeroBlue { get; }

            internal Material HeroGold { get; }

            internal Material SplashPink { get; }

            internal Material SplashTeal { get; }

            internal Material SplashYellow { get; }

            internal Material SplashPurple { get; }

            internal Material SplashGreen { get; }

            internal Material SplashOrange { get; }

            /// <summary>The bright mixed colours of the girl's room, in a fixed order.</summary>
            internal Material[] Splash { get; }
        }
    }
}
