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
        private const float BathEast = 37.7f;
        private const float BathSouth = 9.6f;
        private const float BathNorth = 17.0f;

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

        // The bath's small high window in its east wall.
        private const float BathWindowZ = 15.6f;
        private const float BathWindowHalfWidth = 0.5f;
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

        // The girl's room: the bed, nightstands, desk and dresser on the south wall, the closet on the east wall.
        private const float GirlBedX = 28.0f;
        private const float GirlDresserX = 31.0f;
        private const float GirlDeskX = 24.8f;
        private const float GirlClosetZ = 19.1f;
        private const float GirlClosetLength = 3.4f;
        private const float GirlRugZ = 16.6f;

        // Rule 3.30.3: the studio corner in the room's west end.
        private const float ShelfUnitX = 20.4f;
        private const float ShelfUnitLength = 2.4f;
        private const float ShelfUnitHeight = 1.8f;
        private const float ShelfUnitDepth = 0.4f;
        private const float CraftTableX = 19.0f;
        private const float CraftTableZ = 17.0f;
        private const float CraftTableLength = 1.8f;
        private const float CraftTableHeight = 0.74f;
        private const float CraftTableDepth = 0.9f;
        private const float EaselZ = 20.2f;
        private const float EaselWidth = 0.7f;
        private const float EaselHeight = 1.85f;
        private const float EaselDepth = 0.65f;
        private const float EaselTurn = 15f;
        private const float StationZ = 20.1f;
        private const float StationLength = 1.2f;
        private const float StationHeight = 0.95f;
        private const float StationDepth = 0.6f;
        private const float BasketDiameter = 0.42f;
        private const float BasketHeight = 0.3f;

        // Rule 3.30.4: the bath's fixtures.
        private const float TubLength = 1.7f;
        private const float TubWidth = 0.8f;
        private const float TubHeight = 0.55f;
        private const float CurtainRodY = 2.0f;
        private const float VanityZ = 13.3f;
        private const float VanityWidth = 1.8f;
        private const float VanityDepth = 0.56f;
        private const float VanityCabinet = 0.82f;
        private const float VanityCounter = 0.04f;
        private const float MirrorY = 1.6f;
        private const float ToiletX = 36.4f;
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

        /// <summary>Rule 3.30.3: the colour-splash posters, as <see cref="BoyPosters"/>; the north wall's hang between its windows.</summary>
        [Unity.Scripting.LifecycleManagement.NoAutoStaticsCleanup]
        private static readonly (WallSide Side, float Along, float Y, float Width, float Height)[] GirlPosters =
        {
            (WallSide.SOUTH, 16.2f, 1.9f, 0.7f, 1.0f),
            (WallSide.SOUTH, 22.25f, 1.95f, 0.8f, 1.1f),
            (WallSide.NORTH, 21.4f, 2.45f, 0.8f, 0.9f),
            (WallSide.NORTH, 27.2f, 1.9f, 1.0f, 1.4f),
            (WallSide.SOUTH, GirlDeskX, 1.75f, 1.0f, 0.8f),
        };

        /// <summary>Rule 3.30.3: the yarn baskets' floor centers (x, z).</summary>
        [Unity.Scripting.LifecycleManagement.NoAutoStaticsCleanup]
        private static readonly Vector2[] Baskets = { new Vector2(22.2f, 14.0f), new Vector2(22.7f, 14.0f), new Vector2(20.5f, 17.6f) };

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
        /// The girl's shell: the floor and ceiling, the west and north walls around their floor-to-ceiling windows, the east wall north
        /// of the bath, and the short piece of the south wall between the north hall and the boy's room.
        /// </summary>
        private static void GirlShell(Transform room, Palette m)
        {
            var p = Girl;
            Slab(room, "Floor", p.MinX - Wall, p.MaxX, -Wall, 0f, p.MinZ, p.MaxZ + Wall, m.Grid, false);
            Slab(room, "Ceiling", p.MinX - Wall, p.MaxX + Wall, Height, Height + Wall, p.MinZ, p.MaxZ + Wall, m.Wall, true);
            WallRun(room, "WallWest", false, p.MinZ, p.MaxZ, p.MinX - Wall, p.MinX, new[] { WindowGap(GirlWestWindowZ) }, m.Wall);
            WallRun(room, "WallNorth", true, p.MinX - Wall, p.MaxX + Wall, p.MaxZ, p.MaxZ + Wall, GirlNorthWindowX.Select(WindowGap).ToArray(), m.Wall);
            Slab(room, "WallEast", p.MaxX, p.MaxX + Wall, 0f, Height, Bath.MaxZ + Wall, p.MaxZ, m.Wall, true);
            Slab(room, "WallSouth", HallNorthEast, Boy.MinX - Wall, 0f, Height, p.MinZ - Wall, p.MinZ, m.Wall, true);

            Window(room, "GirlWindowWest", new Vector3(p.MinX - (Wall / 2f), 0f, GirlWestWindowZ), false, 2f * WindowHalfWidth, Sill, Head, WindowMullions, true, m);
            for (var i = 0; i < GirlNorthWindowX.Length; i++)
            {
                Window(room, $"GirlWindowNorth{i + 1}", new Vector3(GirlNorthWindowX[i], 0f, p.MaxZ + (Wall / 2f)), true, 2f * WindowHalfWidth, Sill, Head, WindowMullions, true, m);
            }
        }

        /// <summary>
        /// The bath's shell: the floor and ceiling, the whole west wall with both empty door openings and their casings on both faces,
        /// the south and north walls, and the east wall around the small high window.
        /// </summary>
        private static void BathShell(Transform room, Palette m)
        {
            var p = Bath;
            Slab(room, "Floor", p.MinX - Wall, p.MaxX + Wall, -Wall, 0f, p.MinZ - Wall, p.MaxZ + Wall, m.Grid, false);
            Slab(room, "Ceiling", p.MinX - Wall, p.MaxX + Wall, Height, Height + Wall, p.MinZ - Wall, p.MaxZ + Wall, m.Wall, true);
            WallRun(room, "WallWest", false, p.MinZ - Wall, p.MaxZ + Wall, p.MinX - Wall, p.MinX, new[] { DoorGap(BathBoyDoorZ), DoorGap(BathGirlDoorZ) }, m.Wall);
            Slab(room, "WallSouth", p.MinX, p.MaxX + Wall, 0f, Height, p.MinZ - Wall, p.MinZ, m.Wall, true);
            Slab(room, "WallNorth", p.MinX, p.MaxX + Wall, 0f, Height, p.MaxZ, p.MaxZ + Wall, m.Wall, true);
            WallRun(room, "WallEast", false, p.MinZ, p.MaxZ, p.MaxX, p.MaxX + Wall, new[] { (Center: BathWindowZ, HalfWidth: BathWindowHalfWidth, Bottom: BathWindowSill, Top: BathWindowHead) }, m.Wall);
            Window(room, "KidsBathWindowEast", new Vector3(p.MaxX + (Wall / 2f), 0f, BathWindowZ), false, 2f * BathWindowHalfWidth, BathWindowSill, BathWindowHead, 1, false, m);

            var x = p.MinX - (Wall / 2f);
            Casing(room, "OpeningBathBoy", x, BathBoyDoorZ, m.Frame);
            Casing(room, "OpeningBathGirl", x, BathGirlDoorZ, m.Frame);
        }

        private static (float Center, float HalfWidth, float Bottom, float Top) WindowGap(float center) => (center, WindowHalfWidth, Sill, Head);

        private static (float Center, float HalfWidth, float Bottom, float Top) DoorGap(float center) => (center, OpeningHalfWidth, 0f, OpeningHeight);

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
        /// Rules 3.30.1 and 3.30.3: the girl's bed, nightstands and lamps, dresser, desk and chair on the south wall, the closet on the
        /// east wall and the rug; the studio corner's supply shelf, two easels, craft table and supplies, painting station and yarn
        /// baskets; and the colour-splash posters.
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
            var (closetAt, closetYaw) = Against(p, WallSide.EAST, GirlClosetZ, ClosetDepth);
            Closet(root, "GirlCloset", closetAt, closetYaw, GirlClosetLength, m.SplashPurple, m);
            Rug(root, "GirlRug", GirlRoom, new Vector3(GirlBedX, 0f, GirlRugZ), new Vector2(3.0f, 2.4f), m.SplashPink, m);

            var (shelfAt, shelfYaw) = Against(p, WallSide.SOUTH, ShelfUnitX, ShelfUnitDepth);
            SupplyShelf(Furniture(
                root, "SupplyShelf", FurnitureKind.KID_SUPPLY_SHELF, shelfAt, shelfYaw,
                new Vector3(ShelfUnitLength, ShelfUnitHeight, ShelfUnitDepth), new Vector3(0f, ShelfUnitHeight, 0f), new Vector2(ShelfUnitLength, ShelfUnitDepth)), m);

            var table = new Vector3(CraftTableX, 0f, CraftTableZ);
            CraftTable(Furniture(
                root, "CraftTable", FurnitureKind.KID_CRAFT_TABLE, table, 0f,
                new Vector3(CraftTableLength, CraftTableHeight, CraftTableDepth), new Vector3(0f, CraftTableHeight, 0f), new Vector2(CraftTableLength, CraftTableDepth)), m);
            CraftSupplies(Decor(root, "CraftSupplies", DecorKind.KID_ART_SUPPLY, GirlRoom, table + (Vector3.up * CraftTableHeight), Quaternion.identity), m);

            // The easels face south into the room, each turned a little toward the craft table.
            var easels = new[] { (17.4f, EaselTurn), (21.4f, -EaselTurn) };
            for (var i = 0; i < easels.Length; i++)
            {
                var (x, turn) = easels[i];
                Easel(Furniture(
                    root, $"StudioEasel{i + 1}", FurnitureKind.KID_EASEL, new Vector3(x, 0f, EaselZ), turn,
                    new Vector3(EaselWidth, EaselHeight, EaselDepth), new Vector3(0f, 0.765f, -0.09f), new Vector2(EaselWidth, 0.08f)), i, m);
            }

            var (stationAt, stationYaw) = Against(p, WallSide.WEST, StationZ, StationDepth);
            PaintingStation(Furniture(
                root, "PaintingStation", FurnitureKind.KID_PAINTING_STATION, stationAt, stationYaw,
                new Vector3(StationLength, StationHeight, StationDepth), new Vector3(0f, StationHeight, 0f), new Vector2(StationLength, StationDepth)), m);

            for (var i = 0; i < Baskets.Length; i++)
            {
                YarnBasket(Decor(root, $"YarnBasket{i + 1}", DecorKind.KID_YARN_BASKET, GirlRoom, new Vector3(Baskets[i].x, 0f, Baskets[i].y), Quaternion.Euler(0f, 40f * i, 0f)), i, m);
            }

            for (var i = 0; i < GirlPosters.Length; i++)
            {
                var poster = GirlPosters[i];
                var piece = Poster(root, $"SplashPoster{i + 1}", GirlRoom, p, poster.Side, poster.Along, poster.Y, poster.Width, poster.Height, m.Canvas, m);
                Splashes(piece, poster.Width, poster.Height, i, m);
            }
        }

        /// <summary>
        /// Rule 3.30.4: the plain shared bath: an alcove tub in the south-east corner with an L-shaped shower curtain rod and a curtain,
        /// a double vanity and its mirror on the east wall, a toilet on the north wall, three towel bars and a bath mat. The fixtures
        /// carry one collider each; the mirror, the towel bars and the mat carry none.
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
            var mirror = Decor(root, "KidsBathMirror", DecorKind.BATH_MIRROR, BathRoom, new Vector3(p.MaxX, MirrorY, VanityZ), Look(Vector3.left));
            Cube(mirror, "Glass", new Vector3(0f, 0f, 0.01f), new Vector3(VanityWidth - 0.2f, 1.0f, 0.02f), m.Mirror);

            var toilet = Decor(root, "KidsBathToilet", DecorKind.BATH_TOILET, BathRoom, new Vector3(ToiletX, 0f, p.MaxZ - WallGap), Look(Vector3.back));
            Toilet(toilet, m);
            Enclose(toilet);

            var bars = new[]
            {
                (WallSide.WEST, 13.4f),
                (WallSide.NORTH, 35.0f),
                (WallSide.SOUTH, 35.0f),
            };
            for (var i = 0; i < bars.Length; i++)
            {
                var (point, inward) = WallPoint(p, bars[i].Item1, bars[i].Item2, TowelBarY);
                TowelBar(Decor(root, $"KidsBathTowelBar{i + 1}", DecorKind.BATH_TOWEL_BAR, BathRoom, point, Look(inward)), m);
            }

            var mat = Decor(root, "KidsBathMat", DecorKind.CARPET, BathRoom, new Vector3(tubCenter.x, 0f, tubSouth + TubWidth + 0.325f), Quaternion.identity);
            Cast(Cube(mat, "Mat", new Vector3(0f, 0.006f, 0f), new Vector3(0.9f, 0.012f, 0.55f), m.Fabric));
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

        /// <summary>Rule 3.30.3: the supply shelf, a white case 2.4 by 1.8 by 0.4 m with three shelves and four coloured bins on each level.</summary>
        private static void SupplyShelf(Transform piece, Palette m)
        {
            var half = ShelfUnitLength / 2f;
            Cube(piece, "Back", new Vector3(0f, ShelfUnitHeight / 2f, (ShelfUnitDepth / 2f) - 0.01f), new Vector3(ShelfUnitLength, ShelfUnitHeight, 0.02f), m.Frame);
            Cube(piece, "SideWest", new Vector3(-half + 0.015f, ShelfUnitHeight / 2f, 0f), new Vector3(0.03f, ShelfUnitHeight, ShelfUnitDepth), m.Frame);
            Cube(piece, "SideEast", new Vector3(half - 0.015f, ShelfUnitHeight / 2f, 0f), new Vector3(0.03f, ShelfUnitHeight, ShelfUnitDepth), m.Frame);
            Cube(piece, "Top", new Vector3(0f, ShelfUnitHeight - 0.015f, 0f), new Vector3(ShelfUnitLength, 0.03f, ShelfUnitDepth), m.Frame);
            var levels = new[] { 0f, 0.45f, 0.9f, 1.35f };
            var inner = ShelfUnitLength - 0.06f;
            const int bins = 4;
            var pitch = inner / bins;
            for (var level = 0; level < levels.Length; level++)
            {
                var y = levels[level];
                Cube(piece, $"Shelf{level + 1}", new Vector3(0f, y + 0.015f, 0f), new Vector3(inner, 0.03f, ShelfUnitDepth - 0.02f), m.Frame);
                for (var b = 0; b < bins; b++)
                {
                    var x = (-inner / 2f) + (pitch * (b + 0.5f));
                    Cube(piece, $"Bin{level + 1}_{b + 1}", new Vector3(x, y + 0.03f + 0.15f, -0.01f), new Vector3(pitch - 0.08f, 0.3f, 0.34f), m.Splash[(level + b) % m.Splash.Length]);
                }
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
        /// Rule 3.30.4: the alcove tub against the south and east walls: a white body with a tiled basin, a spout and a shower head on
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
