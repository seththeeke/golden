using System.IO;
using System.Linq;
using Golden.Presentation.House;
using Golden.Runtime.Furniture;
using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.SceneManagement;

namespace Golden.Editor
{
    /// <summary>
    /// Builds the indoor pool room north of the pool hall (docs/specs/23-house-graybox.md rule 3.26): its shell under <c>House/Pool</c>
    /// with floor-to-ceiling windows on every exterior wall, the garden door's opening, the deck around the sunken basin, the
    /// <see cref="PoolWater"/> surface and the invisible stop over it; its furniture (a diving board, a slide, loungers, chairs, side
    /// tables, storage bins and the corner bar with backlit bottle shelves) under the root <c>PoolFurniture</c> from prefabs in
    /// <c>Assets/Prefabs/House</c>; and its recessed lights under <c>Lighting/Pool</c>.
    /// </summary>
    /// <remarks>
    /// Runs after the house root and <see cref="HouseLighting.Build"/>. The pool hall owns the south wall's x -23.4 to -21.0 with the
    /// pool door (rule 3.23.3), so this builder leaves that span and the door's threshold to <c>HouseHalls</c>.
    /// </remarks>
    internal static class HousePool
    {
        /// <summary>The pool room's id (rule 3.23.2).</summary>
        internal const string Room = "house-pool";

        /// <summary>The root that holds every pool room piece.</summary>
        internal const string FurnitureRootName = "PoolFurniture";

        private const string HouseName = "House";
        private const string ShellName = "Pool";
        private const string LightingGroupName = "Pool";
        private const string PrefabFolder = "Assets/Prefabs/House";

        private const string WaterMaterialName = "PoolWater";

        // Rule 3.12.2 of docs/specs/30-room-hair.md: the floating hair's clumps, strands per clump, seed and material.
        private const int FloatingClumps = 14;
        private const int FloatingStrands = 40;
        private const int FloatingSeed = 2030;
        private const string FloatingHairMaterialName = "FloatingHair";
        private const int FloatingHairColor = 0x6B4420;
        private const float FloatingHairSmoothness = 0.75f;
        private const int WaterColor = 0x2FA6B4;
        private const float WaterAlpha = 0.55f;
        private const float WaterSmoothness = 0.95f;
        private const string SlideMaterialName = "PoolSlide";
        private const int SlideColor = 0x2B8CC4;
        private const float GlossySmoothness = 0.75f;

        private const float Wall = 0.2f;

        // Rule 3.23.2: the interior bounds and the 12 ft ceiling.
        private const float West = -35.0f;
        private const float East = -19.0f;
        private const float South = 13.8f;
        private const float North = 29.7f;
        private const float Height = 3.6576f;

        // Rule 3.23.5: the pool door (x -22.2 in the south wall, built by the pool hall) and the garden door (z 24.0 in the west wall).
        private const float PoolDoorX = -22.2f;
        private const float GardenDoorZ = 24.0f;
        private const float CasingDepth = 0.02f;

        // Rule 3.23.3: the pool hall's span of the south wall.
        private const float HallWest = -23.4f;
        private const float HallEast = -21.0f;

        // Rule 3.26.1 and rule 3.22.4: floor-to-ceiling windows from 0.15 to 3.45 m, framed like the kitchen's (rule 3.4.4).
        private const float WindowSill = 0.15f;
        private const float WindowHead = 3.45f;
        private const float TransomHeight = 2.6f;
        private const float MullionPitch = 0.9f;
        private const float FrameBar = 0.06f;
        private const float FrameDepth = 0.1f;
        private const float GlassThickness = 0.02f;

        // Rule 3.26.2: the 8 by 4.5 m pool centered at (-27.0, 21.75) with 4 m or more of deck on every side, its surface 0.15 m below
        // the deck, 2.7 m deep at the west end and 1.2 m at the east end.
        internal const float PoolWest = -31.0f;
        internal const float PoolEast = -23.0f;
        internal const float PoolSouth = 19.5f;
        internal const float PoolNorth = 24.0f;

        /// <summary>The basin's plan, x <see cref="PoolWest"/> to <see cref="PoolEast"/> and z <see cref="PoolSouth"/> to <see cref="PoolNorth"/>; the exterior ground leaves it open.</summary>
        internal static (float MinX, float MaxX, float MinZ, float MaxZ) Basin => (PoolWest, PoolEast, PoolSouth, PoolNorth);
        private const float SurfaceY = -0.15f;
        private const float DeepDepth = 2.7f;
        private const float ShallowDepth = 1.2f;
        private const float DeepEndEast = -29.0f;
        private const float ShallowEndWest = -26.0f;
        private const float BasinWall = 0.2f;
        private const float BasinFloorThickness = 0.2f;
        private const float BasinBottom = SurfaceY - DeepDepth - BasinFloorThickness;
        private const float CopingWidth = 0.35f;
        private const float CopingOverhang = 0.05f;
        private const float CopingThickness = 0.05f;

        /// <summary>Rule 3.26.2: the invisible stop over the water reaches 2.5 m above the deck.</summary>
        private const float StopTop = 2.5f;

        // Rule 3.26.2: the water grid (at most 96 by 64 points) and its visual tuning.
        private const int WaterColumns = 96;
        private const int WaterRows = 54;
        private const float WaveSpeed = 0.9f;
        private const float WaveDamping = 0.5f;
        private const float DripsPerSecond = 1.2f;

        // The diving board on the west deck at the deep end, reaching east over the water.
        private const float BoardX = -32.0f;
        private const float BoardZ = (PoolSouth + PoolNorth) / 2f;

        // The slide on the deck north-east of the shallow end: its root under the platform's center, the ladder on the platform's north
        // side, and the chute one constant-radius quarter circle from the platform's south edge, heading south and turning west, falling
        // at a constant grade to just above the shallow end's water.
        private const float SlideRootX = -22.4f;
        private const float SlideRootZ = 25.6f;
        private const float SlideTop = 1.8f;
        private const float SlideExitY = 0.15f;
        private const float ChuteWidth = 0.6f;
        private const float ChuteRadius = 2.6f;
        private const float ChuteStartZ = 25.3f;
        private const int ChuteSegments = 24;

        /// <summary>A lounger's back rises this many degrees from the deck.</summary>
        private const float BackAngle = 50f;

        // Rule 3.26.3: the bar in the north-east corner, its back shelves on the east wall's north pier (z 26.4 to 29.7).
        private const float BarCounterX = -20.4f;
        private const float BarCounterZ = 28.0f;
        private const float BarStoolX = -21.05f;
        private const float BarShelvesX = East - 0.02f - (ShelvesDepth / 2f);
        private const float BarShelvesZ = 28.15f;
        private const float ShelvesWidth = 2.8f;
        private const float ShelvesDepth = 0.35f;
        private const float ShelvesHeight = 2.76f;
        private const int BottlesPerRow = 8;
        private const float BottlePitch = 0.35f;

        // The storage bins on the east wall's south pier (z 13.8 to 16.2).
        private const float BinDepth = 0.66f;
        private const float BinX = East - 0.02f - (BinDepth / 2f);

        /// <summary>Rule 3.18.5: recessed lights 0.02 m below the ceiling.</summary>
        private const float RecessDepth = 0.02f;

        /// <summary>
        /// Rules 3.23.2 and 3.23.5: the pool room's plan. Its south wall holds the pool door from the pool hall (built by the hall) and its
        /// west wall the garden door.
        /// </summary>
        [Unity.Scripting.LifecycleManagement.NoAutoStaticsCleanup]
        internal static readonly RoomPlan Plan = new RoomPlan(
            Room,
            "Pool Room",
            ShellName,
            West,
            East,
            South,
            North,
            doors: new[]
            {
                new RoomDoorGap(WallSide.SOUTH, PoolDoorX, HouseSideWalls.CasingHalfWidth),
                new RoomDoorGap(WallSide.WEST, GardenDoorZ, HouseSideWalls.CasingHalfWidth),
            });

        /// <summary>
        /// Rule 3.26.1: the north wall along x, west to east, covering both corners: four windows between solid piers, the last ending
        /// at the pier of the bar's corner.
        /// </summary>
        [Unity.Scripting.LifecycleManagement.NoAutoStaticsCleanup]
        private static readonly (float From, float To, SpanKind Kind)[] NorthSpans =
        {
            (West - Wall, -34.6f, SpanKind.SOLID),
            (-34.6f, -31.0f, SpanKind.WINDOW),
            (-31.0f, -30.6f, SpanKind.SOLID),
            (-30.6f, -27.0f, SpanKind.WINDOW),
            (-27.0f, -26.6f, SpanKind.SOLID),
            (-26.6f, -23.0f, SpanKind.WINDOW),
            (-23.0f, -22.6f, SpanKind.SOLID),
            (-22.6f, -19.6f, SpanKind.WINDOW),
            (-19.6f, East + Wall, SpanKind.SOLID),
        };

        /// <summary>
        /// Rule 3.26.1: the south wall along x outside the pool hall's span: three windows west of the hall, and the solid piece east of
        /// it, which backs onto the game room's north wall.
        /// </summary>
        [Unity.Scripting.LifecycleManagement.NoAutoStaticsCleanup]
        private static readonly (float From, float To, SpanKind Kind)[] SouthSpans =
        {
            (West - Wall, -34.6f, SpanKind.SOLID),
            (-34.6f, -31.2f, SpanKind.WINDOW),
            (-31.2f, -30.8f, SpanKind.SOLID),
            (-30.8f, -27.4f, SpanKind.WINDOW),
            (-27.4f, -27.0f, SpanKind.SOLID),
            (-27.0f, -23.9f, SpanKind.WINDOW),
            (-23.9f, HallWest, SpanKind.SOLID),
            (HallEast, East + Wall, SpanKind.SOLID),
        };

        /// <summary>
        /// Rule 3.26.1: the west wall along z, between the north and south walls: windows beside the garden door, the door's opening, and
        /// the solid pier north of it (to z 25.5) that its panel slides into.
        /// </summary>
        [Unity.Scripting.LifecycleManagement.NoAutoStaticsCleanup]
        private static readonly (float From, float To, SpanKind Kind)[] WestSpans =
        {
            (South, 14.2f, SpanKind.SOLID),
            (14.2f, 17.6f, SpanKind.WINDOW),
            (17.6f, 18.0f, SpanKind.SOLID),
            (18.0f, 21.4f, SpanKind.WINDOW),
            (21.4f, 21.8f, SpanKind.SOLID),
            (21.8f, 23.0f, SpanKind.WINDOW),
            (23.0f, GardenDoorZ - HouseSideWalls.OpeningHalfWidth, SpanKind.SOLID),
            (GardenDoorZ - HouseSideWalls.OpeningHalfWidth, GardenDoorZ + HouseSideWalls.OpeningHalfWidth, SpanKind.DOOR),
            (GardenDoorZ + HouseSideWalls.OpeningHalfWidth, 25.5f, SpanKind.SOLID),
            (25.5f, 29.3f, SpanKind.WINDOW),
            (29.3f, North, SpanKind.SOLID),
        };

        /// <summary>
        /// Rule 3.26.1: the east wall along z, all of it outdoors: the bins' pier in the south-east corner, three windows, and the bar's
        /// pier in the north-east corner.
        /// </summary>
        [Unity.Scripting.LifecycleManagement.NoAutoStaticsCleanup]
        private static readonly (float From, float To, SpanKind Kind)[] EastSpans =
        {
            (South, 16.2f, SpanKind.SOLID),
            (16.2f, 19.8f, SpanKind.WINDOW),
            (19.8f, 20.2f, SpanKind.SOLID),
            (20.2f, 23.8f, SpanKind.WINDOW),
            (23.8f, 24.2f, SpanKind.SOLID),
            (24.2f, 26.4f, SpanKind.WINDOW),
            (26.4f, North, SpanKind.SOLID),
        };

        /// <summary>The four loungers' x on the south deck, west first, their feet toward the pool.</summary>
        [Unity.Scripting.LifecycleManagement.NoAutoStaticsCleanup]
        private static readonly float[] LoungerX = { -32.0f, -30.0f, -28.0f, -26.0f };

        /// <summary>The loungers' z on the south deck: 2.5 m clear of the basin and 1.2 m clear of the south wall.</summary>
        private const float LoungerZ = 16.0f;

        /// <summary>The four chairs' x on the north deck, west first, facing the pool, west of the slide.</summary>
        [Unity.Scripting.LifecycleManagement.NoAutoStaticsCleanup]
        private static readonly float[] ChairX = { -31.5f, -30.1f, -29.0f, -27.6f };

        /// <summary>The two side tables' x, each between a pair of chairs.</summary>
        [Unity.Scripting.LifecycleManagement.NoAutoStaticsCleanup]
        private static readonly float[] SideTableX = { -30.8f, -28.3f };

        /// <summary>The chairs' and side tables' z on the north deck: 2 m clear of the basin and 2.5 m clear of the north wall.</summary>
        private const float ChairZ = 26.6f;

        /// <summary>The three storage bins' z on the east wall's south pier, south first.</summary>
        [Unity.Scripting.LifecycleManagement.NoAutoStaticsCleanup]
        private static readonly float[] BinZ = { 14.4f, 15.0f, 15.6f };

        /// <summary>The three bar stools' z along the counter's west side, south first.</summary>
        [Unity.Scripting.LifecycleManagement.NoAutoStaticsCleanup]
        private static readonly float[] StoolZ = { 27.35f, 28.0f, 28.65f };

        /// <summary>The bottle rows' standing heights on the back shelves, from the cabinet top up.</summary>
        [Unity.Scripting.LifecycleManagement.NoAutoStaticsCleanup]
        private static readonly float[] BottleRows = { 0.93f, 1.39f, 1.84f, 2.29f };

        /// <summary>The bottles' glass colors, created as materials only when missing.</summary>
        [Unity.Scripting.LifecycleManagement.NoAutoStaticsCleanup]
        private static readonly (string Name, int Color)[] BottleColors =
        {
            ("BottleAmber", 0xB8691E),
            ("BottleGreen", 0x2E7D32),
            ("BottleBlue", 0x1E5AA8),
            ("BottleRed", 0x9E1B32),
            ("BottleClear", 0xD8E4E8),
            ("BottlePurple", 0x6A3D9A),
        };

        /// <summary>Rule 3.18.5: the downlights' columns on a 4 m pitch, west first, centered and 2 m from the side walls.</summary>
        [Unity.Scripting.LifecycleManagement.NoAutoStaticsCleanup]
        private static readonly float[] LightColumns = { -33.0f, -29.0f, -25.0f, -21.0f };

        /// <summary>Rule 3.18.5: the downlights' rows on a 2 m pitch, south first, centered and 0.95 m from the north and south walls.</summary>
        [Unity.Scripting.LifecycleManagement.NoAutoStaticsCleanup]
        private static readonly float[] LightRows = { 14.75f, 16.75f, 18.75f, 20.75f, 22.75f, 24.75f, 26.75f, 28.75f };

        /// <summary>What fills one span of a wall.</summary>
        private enum SpanKind
        {
            /// <summary>Wall from floor to ceiling.</summary>
            SOLID,

            /// <summary>A floor-to-ceiling window, with wall below its sill and above its head.</summary>
            WINDOW,

            /// <summary>An empty door opening, with a header above it.</summary>
            DOOR,
        }

        /// <summary>Replaces <c>House/Pool</c>, the root <c>PoolFurniture</c> and <c>Lighting/Pool</c> with rule 3.26's.</summary>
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

            var oldShell = house.transform.Find(ShellName);
            if (oldShell != null)
            {
                Object.DestroyImmediate(oldShell.gameObject);
            }

            foreach (var old in scene.GetRootGameObjects().Where(go => go.name == FurnitureRootName))
            {
                Object.DestroyImmediate(old);
            }

            var oldLights = lighting.transform.Find(LightingGroupName);
            if (oldLights != null)
            {
                Object.DestroyImmediate(oldLights.gameObject);
            }

            var m = new Palette();
            BuildShell(house.transform, m);
            BuildPool(house.transform.Find(ShellName), m);
            BuildFurniture(scene, m);
            BuildLights(lighting.transform, m);
        }

        /// <summary>Rule 3.26.1: the deck around the pool, the ceiling, the four walls with their windows and the garden door's opening.</summary>
        private static void BuildShell(Transform house, Palette m)
        {
            var room = new GameObject(ShellName).transform;
            room.SetParent(house, false);
            var outerWest = West - Wall;
            var outerEast = East + Wall;
            var outerSouth = South - Wall;
            var outerNorth = North + Wall;
            var basinWest = PoolWest - BasinWall;
            var basinEast = PoolEast + BasinWall;
            var basinSouth = PoolSouth - BasinWall;
            var basinNorth = PoolNorth + BasinWall;

            // The deck: four slabs around the basin's outer edge, and two strips under this room's own south wall pieces.
            Slab(room, "Floor", outerWest, outerEast, -Wall, 0f, South, basinSouth, m.Grid, false);
            Slab(room, "Floor", outerWest, outerEast, -Wall, 0f, basinNorth, outerNorth, m.Grid, false);
            Slab(room, "Floor", outerWest, basinWest, -Wall, 0f, basinSouth, basinNorth, m.Grid, false);
            Slab(room, "Floor", basinEast, outerEast, -Wall, 0f, basinSouth, basinNorth, m.Grid, false);
            Slab(room, "Floor", outerWest, HallWest, -Wall, 0f, outerSouth, South, m.Grid, false);
            Slab(room, "Floor", HallEast, outerEast, -Wall, 0f, outerSouth, South, m.Grid, false);
            Slab(room, "Ceiling", outerWest, outerEast, Height, Height + Wall, outerSouth, outerNorth, m.Wall, true);

            BuildWall(room, WallSide.NORTH, NorthSpans, m);
            BuildWall(room, WallSide.SOUTH, SouthSpans, m);
            BuildWall(room, WallSide.WEST, WestSpans, m);
            BuildWall(room, WallSide.EAST, EastSpans, m);
        }

        /// <summary>
        /// Rule 3.26.2: the tiled basin (walls, a deep floor, a slope and a shallow floor), the stone coping, the water surface and the
        /// invisible stop over the water.
        /// </summary>
        private static void BuildPool(Transform room, Palette m)
        {
            var basinWest = PoolWest - BasinWall;
            var basinEast = PoolEast + BasinWall;
            var basinSouth = PoolSouth - BasinWall;
            var basinNorth = PoolNorth + BasinWall;
            Slab(room, "BasinSouth", basinWest, basinEast, BasinBottom, 0f, basinSouth, PoolSouth, m.Tile, true);
            Slab(room, "BasinNorth", basinWest, basinEast, BasinBottom, 0f, PoolNorth, basinNorth, m.Tile, true);
            Slab(room, "BasinWest", basinWest, PoolWest, BasinBottom, 0f, PoolSouth, PoolNorth, m.Tile, true);
            Slab(room, "BasinEast", PoolEast, basinEast, BasinBottom, 0f, PoolSouth, PoolNorth, m.Tile, true);

            var deepTop = SurfaceY - DeepDepth;
            var shallowTop = SurfaceY - ShallowDepth;
            Slab(room, "BasinFloorDeep", PoolWest, DeepEndEast, deepTop - BasinFloorThickness, deepTop, PoolSouth, PoolNorth, m.Tile, false);
            Slab(room, "BasinFloorShallow", ShallowEndWest, PoolEast, shallowTop - BasinFloorThickness, shallowTop, PoolSouth, PoolNorth, m.Tile, false);

            // The slope from the deep floor's east edge up to the shallow floor's west edge: a slab whose top face spans exactly that line,
            // so neither end stands proud of the floors it meets.
            var run = ShallowEndWest - DeepEndEast;
            var rise = shallowTop - deepTop;
            var angle = Mathf.Atan2(rise, run);
            var normal = new Vector3(-Mathf.Sin(angle), Mathf.Cos(angle), 0f);
            var top = new Vector3((DeepEndEast + ShallowEndWest) / 2f, (deepTop + shallowTop) / 2f, (PoolSouth + PoolNorth) / 2f);
            var length = Mathf.Sqrt((run * run) + (rise * rise));
            var slope = PlaygroundBuilder.Box(room, "BasinFloorSlope", top - (normal * (BasinFloorThickness / 2f)), new Vector3(length, BasinFloorThickness, PoolNorth - PoolSouth), m.Tile);
            slope.transform.localRotation = Quaternion.Euler(0f, 0f, angle * Mathf.Rad2Deg);

            // The coping: stone strips on the deck around the edge, overhanging the water a little; collider-less like the trim.
            var y = CopingThickness / 2f;
            var inner = CopingOverhang;
            var outer = CopingWidth - CopingOverhang;
            var spanX = (PoolEast - PoolWest) + (2f * outer);
            var spanZ = (PoolNorth - PoolSouth) - (2f * inner);
            var midX = (PoolWest + PoolEast) / 2f;
            var midZ = (PoolSouth + PoolNorth) / 2f;
            Cube(room, "CopingSouth", new Vector3(midX, y, PoolSouth + ((inner - outer) / 2f)), new Vector3(spanX, CopingThickness, CopingWidth), m.Stone);
            Cube(room, "CopingNorth", new Vector3(midX, y, PoolNorth - ((inner - outer) / 2f)), new Vector3(spanX, CopingThickness, CopingWidth), m.Stone);
            Cube(room, "CopingWest", new Vector3(PoolWest + ((inner - outer) / 2f), y, midZ), new Vector3(CopingWidth, CopingThickness, spanZ), m.Stone);
            Cube(room, "CopingEast", new Vector3(PoolEast - ((inner - outer) / 2f), y, midZ), new Vector3(CopingWidth, CopingThickness, spanZ), m.Stone);

            // The water: a PoolWater grid over the whole pool, 0.15 m below the deck, with no collider and no shadow.
            var water = new GameObject("PoolWater");
            water.transform.SetParent(room, false);
            water.transform.localPosition = new Vector3(midX, SurfaceY, midZ);
            water.AddComponent<MeshFilter>();
            var renderer = water.AddComponent<MeshRenderer>();
            renderer.sharedMaterial = m.Water;
            renderer.shadowCastingMode = ShadowCastingMode.Off;
            water.AddComponent<PoolWater>().Configure(
                new Vector2(PoolEast - PoolWest, PoolNorth - PoolSouth), WaterColumns, WaterRows, WaveSpeed, WaveDamping, DripsPerSecond);

            // docs/specs/30-room-hair.md rule 3.12.2: clumps of hair float on the water.
            water.AddComponent<PoolFloatingHair>().Configure(FloatingClumps, FloatingStrands, FloatingSeed, FloatingHairMaterial());

            // The stop: an Environment box from the surface to 2.5 m over the water, with no renderer, so the player stops at the edge.
            var stop = new GameObject("WaterStop") { layer = PlaygroundBuilder.EnvironmentLayer };
            stop.transform.SetParent(room, false);
            stop.transform.localPosition = new Vector3(midX, (SurfaceY + StopTop) / 2f, midZ);
            stop.AddComponent<BoxCollider>().size = new Vector3(PoolEast - PoolWest, StopTop - SurfaceY, PoolNorth - PoolSouth);
        }

        /// <summary>One wall of the room, span by span: solid pieces, windows with wall below and above them, and the door's header and casing.</summary>
        private static void BuildWall(Transform room, WallSide side, (float From, float To, SpanKind Kind)[] spans, Palette m)
        {
            var name = SideName(side);
            var piece = 1;
            var window = 1;
            foreach (var (from, to, kind) in spans)
            {
                switch (kind)
                {
                    case SpanKind.WINDOW:
                        WallSlab(room, $"Wall{name}Base{window}", side, from, to, 0f, WindowSill, m.Wall);
                        WallSlab(room, $"Wall{name}Top{window}", side, from, to, WindowHead, Height, m.Wall);
                        Window(room, $"PoolWindow{name}{window}", side, from, to, m);
                        window++;
                        break;
                    case SpanKind.DOOR:
                        WallSlab(room, $"Wall{name}Header", side, from, to, HouseSideWalls.OpeningHeight, Height, m.Wall);
                        Opening(room, side, (from + to) / 2f, m.Frame);
                        break;
                    default:
                        WallSlab(room, $"Wall{name}{piece++}", side, from, to, 0f, Height, m.Wall);
                        break;
                }
            }
        }

        private static string SideName(WallSide side) => side switch
        {
            WallSide.SOUTH => "South",
            WallSide.NORTH => "North",
            WallSide.WEST => "West",
            _ => "East",
        };

        /// <summary>The wall's room face and its outer face, on the axis across the wall.</summary>
        private static (float Inner, float Outer) Faces(WallSide side) => side switch
        {
            WallSide.SOUTH => (South, South - Wall),
            WallSide.NORTH => (North, North + Wall),
            WallSide.WEST => (West, West - Wall),
            _ => (East, East + Wall),
        };

        private static bool AlongX(WallSide side) => side is WallSide.SOUTH or WallSide.NORTH;

        /// <summary>A piece of <paramref name="side"/>'s wall from <paramref name="a0"/> to <paramref name="a1"/> along it and <paramref name="y0"/> to <paramref name="y1"/>.</summary>
        private static void WallSlab(Transform room, string name, WallSide side, float a0, float a1, float y0, float y1, Material material)
        {
            var (inner, outer) = Faces(side);
            var p0 = Mathf.Min(inner, outer);
            var p1 = Mathf.Max(inner, outer);
            if (AlongX(side))
            {
                Slab(room, name, a0, a1, y0, y1, p0, p1, material, true);
            }
            else
            {
                Slab(room, name, p0, p1, y0, y1, a0, a1, material, true);
            }
        }

        /// <summary>
        /// A window from <paramref name="a0"/> to <paramref name="a1"/> along <paramref name="side"/>'s wall, from the sill to the head, in
        /// the wall's center plane, its local x along the wall: a glass pane with no collider or shadow, the solid <c>Opening</c> stop, and a
        /// frame of sill, head, two jambs, a transom and mullions about 0.9 m apart, casting shadows with no collider (rule 3.4.4).
        /// </summary>
        private static void Window(Transform room, string name, WallSide side, float a0, float a1, Palette m)
        {
            var (inner, outer) = Faces(side);
            var plane = (inner + outer) / 2f;
            var along = (a0 + a1) / 2f;
            var middle = (WindowSill + WindowHead) / 2f;
            var window = new GameObject(name) { layer = PlaygroundBuilder.EnvironmentLayer };
            window.transform.SetParent(room, false);
            window.transform.localPosition = AlongX(side) ? new Vector3(along, middle, plane) : new Vector3(plane, middle, along);
            window.transform.localRotation = Quaternion.Euler(0f, AlongX(side) ? 0f : 90f, 0f);
            var width = a1 - a0;
            var height = WindowHead - WindowSill;
            var glass = PlaygroundBuilder.Part(PrimitiveType.Cube, "Glass", window.transform, Vector3.zero, new Vector3(width, height, GlassThickness), m.Glass);
            PlaygroundBuilder.WindowStop(window.transform, width, height);
            glass.shadowCastingMode = ShadowCastingMode.Off;

            var half = FrameBar / 2f;
            Cube(window.transform, "Sill", new Vector3(0f, (-height / 2f) + half, 0f), new Vector3(width, FrameBar, FrameDepth), m.Frame);
            Cube(window.transform, "Head", new Vector3(0f, (height / 2f) - half, 0f), new Vector3(width, FrameBar, FrameDepth), m.Frame);
            Cube(window.transform, "JambWest", new Vector3((-width / 2f) + half, 0f, 0f), new Vector3(FrameBar, height, FrameDepth), m.Frame);
            Cube(window.transform, "JambEast", new Vector3((width / 2f) - half, 0f, 0f), new Vector3(FrameBar, height, FrameDepth), m.Frame);
            Cube(window.transform, "Transom", new Vector3(0f, TransomHeight - middle, 0f), new Vector3(width, FrameBar, FrameDepth), m.Frame);
            var mullions = Mathf.Max(0, Mathf.RoundToInt(width / MullionPitch) - 1);
            for (var i = 1; i <= mullions; i++)
            {
                Cube(window.transform, $"Mullion{i}", new Vector3((-width / 2f) + (width * i / (mullions + 1)), 0f, 0f), new Vector3(FrameBar, height, FrameDepth), m.Frame);
            }
        }

        /// <summary>
        /// Rule 3.23.5: the garden door's empty opening, <c>OpeningPoolGarden</c> at the west wall's center plane, with the three casing bars
        /// on the pool's face and <c>Far</c> bars on the garden's face, like <see cref="HouseSideWalls"/>'s working-door openings. The
        /// integrator's door builder places the sliding <c>DoorStation</c> in it.
        /// </summary>
        private static void Opening(Transform room, WallSide side, float center, Material frame)
        {
            var (inner, outer) = Faces(side);
            var root = new GameObject("OpeningPoolGarden") { layer = PlaygroundBuilder.EnvironmentLayer };
            root.transform.SetParent(room, false);
            root.transform.localPosition = new Vector3((inner + outer) / 2f, 0f, center);

            // The pool lies toward +x of the west wall.
            Casing(root.transform, string.Empty, 1f, frame);
            Casing(root.transform, "Far", -1f, frame);
        }

        /// <summary>Three collider-less casing bars, <c>{prefix}CasingSouth</c>, <c>North</c> and <c>Head</c>, 0.02 m proud of the face toward <paramref name="facing"/>.</summary>
        private static void Casing(Transform root, string prefix, float facing, Material frame)
        {
            var halfWidth = HouseSideWalls.OpeningHalfWidth;
            var height = HouseSideWalls.OpeningHeight;
            var casing = HouseSideWalls.CasingWidth;
            var casingX = facing * ((Wall / 2f) + (CasingDepth / 2f));
            var sideZ = halfWidth + (casing / 2f);
            var sideSize = new Vector3(CasingDepth, height, casing);
            Cube(root, prefix + "CasingSouth", new Vector3(casingX, height / 2f, -sideZ), sideSize, frame);
            Cube(root, prefix + "CasingNorth", new Vector3(casingX, height / 2f, sideZ), sideSize, frame);
            Cube(root, prefix + "CasingHead", new Vector3(casingX, height + (casing / 2f), 0f), new Vector3(CasingDepth, casing, HouseSideWalls.CasingHalfWidth * 2f), frame);
        }

        /// <summary>Rule 3.26.3: writes every pool prefab and places the pieces under the root <c>PoolFurniture</c>, each clear of both doors by 1.2 m.</summary>
        private static void BuildFurniture(Scene scene, Palette m)
        {
            var root = new GameObject(FurnitureRootName);
            SceneManager.MoveGameObjectToScene(root, scene);
            var parent = root.transform;

            Place(DivingBoardPrefab(m), "PoolDivingBoard", parent, scene, new Vector3(BoardX, 0f, BoardZ), 0f);
            Place(SlidePrefab(m), "PoolSlide", parent, scene, new Vector3(SlideRootX, 0f, SlideRootZ), 0f);

            // The loungers' feet point north at the pool; the chairs' fronts (local -z) face south at it.
            var lounger = LoungerPrefab(m);
            for (var i = 0; i < LoungerX.Length; i++)
            {
                Place(lounger, $"PoolLounger{i + 1}", parent, scene, new Vector3(LoungerX[i], 0f, LoungerZ), 0f);
            }

            var chair = ChairPrefab(m);
            for (var i = 0; i < ChairX.Length; i++)
            {
                Place(chair, $"PoolChair{i + 1}", parent, scene, new Vector3(ChairX[i], 0f, ChairZ), 0f);
            }

            var table = SideTablePrefab(m);
            for (var i = 0; i < SideTableX.Length; i++)
            {
                Place(table, $"PoolSideTable{i + 1}", parent, scene, new Vector3(SideTableX[i], 0f, ChairZ), 0f);
            }

            // At yaw 90 a piece's front (local -z) faces west, into the room, and its width (local x) runs along the east wall.
            var bin = StorageBinPrefab(m);
            for (var i = 0; i < BinZ.Length; i++)
            {
                Place(bin, $"PoolStorageBin{i + 1}", parent, scene, new Vector3(BinX, 0f, BinZ[i]), 90f);
            }

            Place(BarCounterPrefab(m), "PoolBarCounter", parent, scene, new Vector3(BarCounterX, 0f, BarCounterZ), 90f);
            Place(BarShelvesPrefab(m), "PoolBarShelves", parent, scene, new Vector3(BarShelvesX, 0f, BarShelvesZ), 90f);
            var stool = BarStoolPrefab(m);
            for (var i = 0; i < StoolZ.Length; i++)
            {
                Place(stool, $"PoolBarStool{i + 1}", parent, scene, new Vector3(BarStoolX, 0f, StoolZ[i]), 90f);
            }
        }

        /// <summary>Rule 3.18.5: the downlights on a 4 by 2 m grid under <c>Lighting/Pool</c>, south row first and west first in each row.</summary>
        private static void BuildLights(Transform lighting, Palette m)
        {
            var group = new GameObject(LightingGroupName).transform;
            group.SetParent(lighting, false);
            var index = 1;
            foreach (var z in LightRows)
            {
                foreach (var x in LightColumns)
                {
                    HouseLighting.Downlight(group, $"PoolDownlight{index++:00}", new Vector3(x, Height - RecessDepth, z), m.Emissive);
                }
            }
        }

        /// <summary>
        /// The diving board, its local +x toward the water: a stone pedestal, a steel fulcrum stand, a 3.3 m board with a tread reaching
        /// 1.8 m past the edge, and a handrail on each side.
        /// </summary>
        private static GameObject DivingBoardPrefab(Palette m) =>
            FurnitureAsset("PoolDivingBoard", FurnitureKind.POOL_DIVING_BOARD, (new Vector3(1.15f, 0.56f, 0f), new Vector3(3.3f, 1.12f, 0.82f)), (new Vector3(1.15f, 0.55f, 0f), new Vector2(3.3f, 0.5f)), root =>
            {
                Cube(root, "Pedestal", new Vector3(0f, 0.225f, 0f), new Vector3(1.0f, 0.45f, 0.6f), m.Stone);
                Cube(root, "Fulcrum", new Vector3(0.9f, 0.245f, 0f), new Vector3(0.15f, 0.49f, 0.5f), m.Steel);
                Cube(root, "Board", new Vector3(1.15f, 0.52f, 0f), new Vector3(3.3f, 0.06f, 0.5f), m.Frame);
                Cube(root, "Tread", new Vector3(1.4f, 0.5525f, 0f), new Vector3(2.6f, 0.005f, 0.44f), m.Fabric);
                foreach (var z in new[] { -0.38f, 0.38f })
                {
                    var side = z < 0f ? "South" : "North";
                    Rod(root, $"RailPostWest{side}", new Vector3(-0.4f, 0f, z), new Vector3(-0.4f, 1.1f, z), 0.045f, m.Steel);
                    Rod(root, $"RailPostEast{side}", new Vector3(0.4f, 0f, z), new Vector3(0.4f, 1.1f, z), 0.045f, m.Steel);
                    Rod(root, $"Rail{side}", new Vector3(-0.42f, 1.1f, z), new Vector3(0.42f, 1.1f, z), 0.045f, m.Steel);
                }
            });

        /// <summary>
        /// The slide, built in room coordinates less its root (the platform's center on the deck): a steel ladder up to a 1.8 m platform
        /// with rails, and a blue chute on steel posts that leaves the platform heading south and turns west along one quarter circle of
        /// 2.6 m radius, falling at a constant grade to 0.3 m above the shallow end's water. Its 24 straight pieces each turn 3.75 degrees
        /// the same way, overlap their neighbours, and keep the bed level across its width.
        /// </summary>
        private static GameObject SlidePrefab(Palette m) =>
            FurnitureAsset("PoolSlide", FurnitureKind.POOL_SLIDE, (new Vector3(-1.15f, 1.2f, -1.425f), new Vector3(3.1f, 2.4f, 3.75f)), (new Vector3(0f, SlideTop, 0f), new Vector2(0.7f, 0.7f)), root =>
            {
                var origin = new Vector3(SlideRootX, 0f, SlideRootZ);
                Vector3 At(Vector3 room) => room - origin;
                const float ladderZ = SlideRootZ + 0.35f;
                const float platformZ = ChuteStartZ;
                foreach (var x in new[] { SlideRootX - 0.3f, SlideRootX + 0.3f })
                {
                    var side = x < SlideRootX ? "West" : "East";
                    Rod(root, $"LadderRail{side}", At(new Vector3(x, 0f, ladderZ)), At(new Vector3(x, 2.4f, ladderZ)), 0.045f, m.Steel);
                    Rod(root, $"PlatformLeg{side}", At(new Vector3(x, 0f, platformZ)), At(new Vector3(x, SlideTop - 0.04f, platformZ)), 0.045f, m.Steel);
                    Rod(root, $"PlatformPost{side}", At(new Vector3(x, SlideTop, platformZ + 0.05f)), At(new Vector3(x, 2.3f, platformZ + 0.05f)), 0.04f, m.Steel);
                    Rod(root, $"PlatformRail{side}", At(new Vector3(x, 2.3f, ladderZ)), At(new Vector3(x, 2.3f, platformZ + 0.05f)), 0.04f, m.Steel);
                }

                for (var i = 1; i <= 5; i++)
                {
                    var y = 0.3f * i;
                    Rod(root, $"Rung{i}", At(new Vector3(SlideRootX - 0.3f, y, ladderZ)), At(new Vector3(SlideRootX + 0.3f, y, ladderZ)), 0.035f, m.Steel);
                }

                Cube(root, "Platform", new Vector3(0f, SlideTop - 0.02f, 0f), new Vector3(0.7f, 0.04f, 0.7f), m.Frame);

                // The chute's center line: a quarter circle about (-25.0, 25.3) from its east point (heading south) to its south point
                // (heading west), its height falling by the same step at every one of its equal pieces.
                var points = new Vector3[ChuteSegments + 1];
                var centerX = SlideRootX - ChuteRadius;
                for (var i = 0; i <= ChuteSegments; i++)
                {
                    var t = (float)i / ChuteSegments;
                    var theta = 0.5f * Mathf.PI * t;
                    var y = SlideTop - ((SlideTop - SlideExitY) * t);
                    points[i] = new Vector3(centerX + (ChuteRadius * Mathf.Cos(theta)), y, ChuteStartZ - (ChuteRadius * Mathf.Sin(theta)));
                }

                for (var i = 1; i < points.Length; i++)
                {
                    ChuteSegment(root, i, At(points[i - 1]), At(points[i]), m.Slide);
                }

                // Posts under the chute where it stands over the deck, north-east of the coping.
                foreach (var i in new[] { 2, 4, 6 })
                {
                    var p = points[i];
                    Rod(root, $"ChutePost{i}", At(new Vector3(p.x, 0f, p.z)), At(new Vector3(p.x, p.y - 0.03f, p.z)), 0.06f, m.Steel);
                }
            });

        /// <summary>One straight piece of the chute from <paramref name="a"/> to <paramref name="b"/>: a bed and two low side walls.</summary>
        private static void ChuteSegment(Transform root, int index, Vector3 a, Vector3 b, Material slide)
        {
            var length = Vector3.Distance(a, b) + 0.04f;
            var rotation = Quaternion.LookRotation(b - a, Vector3.up);
            var mid = (a + b) / 2f;
            Turned(Cube(root, $"Chute{index}", mid, new Vector3(ChuteWidth, 0.03f, length), slide), rotation);
            var offset = (ChuteWidth / 2f) + 0.015f;
            Turned(Cube(root, $"ChuteSideWest{index}", mid + (rotation * new Vector3(-offset, 0.07f, 0f)), new Vector3(0.03f, 0.17f, length), slide), rotation);
            Turned(Cube(root, $"ChuteSideEast{index}", mid + (rotation * new Vector3(offset, 0.07f, 0f)), new Vector3(0.03f, 0.17f, length), slide), rotation);
        }

        /// <summary>A lounger, its feet toward local +z: a steel frame on four legs, a white deck and cushion, and a back raised 50 degrees.</summary>
        private static GameObject LoungerPrefab(Palette m) =>
            FurnitureAsset("PoolLounger", FurnitureKind.POOL_LOUNGER, (new Vector3(0f, 0.45f, 0f), new Vector3(0.75f, 0.9f, 2.0f)), (new Vector3(0f, 0.385f, 0.25f), new Vector2(0.68f, 1.48f)), root =>
            {
                foreach (var x in new[] { -0.33f, 0.33f })
                {
                    var side = x < 0f ? "West" : "East";
                    Cube(root, $"Rail{side}", new Vector3(x, 0.28f, 0f), new Vector3(0.04f, 0.04f, 2.0f), m.Steel);
                    Cube(root, $"LegHead{side}", new Vector3(x, 0.13f, -0.95f), new Vector3(0.04f, 0.26f, 0.04f), m.Steel);
                    Cube(root, $"LegFoot{side}", new Vector3(x, 0.13f, 0.95f), new Vector3(0.04f, 0.26f, 0.04f), m.Steel);
                }

                Cube(root, "Deck", new Vector3(0f, 0.31f, 0.25f), new Vector3(0.7f, 0.03f, 1.5f), m.Frame);
                Cube(root, "Cushion", new Vector3(0f, 0.355f, 0.25f), new Vector3(0.68f, 0.06f, 1.48f), m.Fabric);

                // The back rises from a hinge at z -0.5 toward the head end; its long axis lies along (0, sin, -cos) of the angle.
                var radians = BackAngle * Mathf.Deg2Rad;
                var up = new Vector3(0f, Mathf.Sin(radians), -Mathf.Cos(radians));
                var facing = new Vector3(0f, Mathf.Cos(radians), Mathf.Sin(radians));
                var hinge = new Vector3(0f, 0.33f, -0.5f);
                var back = hinge + (up * 0.33f);
                var tilt = Quaternion.Euler(BackAngle, 0f, 0f);
                Turned(Cube(root, "Back", back, new Vector3(0.7f, 0.03f, 0.66f), m.Frame), tilt);
                Turned(Cube(root, "BackCushion", back + (facing * 0.045f), new Vector3(0.68f, 0.06f, 0.64f), m.Fabric), tilt);
            });

        /// <summary>A poolside armchair, its front toward local -z: steel legs and arms, a white seat and back, and cushions.</summary>
        private static GameObject ChairPrefab(Palette m) =>
            FurnitureAsset("PoolChair", FurnitureKind.POOL_CHAIR, (new Vector3(0f, 0.47f, 0f), new Vector3(0.72f, 0.94f, 0.62f)), (new Vector3(0f, 0.485f, -0.02f), new Vector2(0.58f, 0.54f)), root =>
            {
                foreach (var x in new[] { -0.3f, 0.3f })
                {
                    var side = x < 0f ? "West" : "East";
                    Cube(root, $"LegFront{side}", new Vector3(x, 0.2f, -0.27f), new Vector3(0.04f, 0.4f, 0.04f), m.Steel);
                    Cube(root, $"LegBack{side}", new Vector3(x, 0.2f, 0.27f), new Vector3(0.04f, 0.4f, 0.04f), m.Steel);
                    var armX = x < 0f ? -0.33f : 0.33f;
                    Cube(root, $"Arm{side}", new Vector3(armX, 0.62f, 0f), new Vector3(0.05f, 0.03f, 0.58f), m.Steel);
                    Cube(root, $"ArmPost{side}", new Vector3(armX, 0.51f, -0.26f), new Vector3(0.03f, 0.2f, 0.03f), m.Steel);
                }

                Cube(root, "Seat", new Vector3(0f, 0.4f, 0f), new Vector3(0.62f, 0.04f, 0.6f), m.Frame);
                Cube(root, "SeatCushion", new Vector3(0f, 0.45f, -0.02f), new Vector3(0.58f, 0.07f, 0.54f), m.Fabric);
                Cube(root, "Back", new Vector3(0f, 0.68f, 0.28f), new Vector3(0.62f, 0.52f, 0.04f), m.Frame);
                Cube(root, "BackCushion", new Vector3(0f, 0.68f, 0.24f), new Vector3(0.56f, 0.44f, 0.05f), m.Fabric);
            });

        /// <summary>A round side table on a steel pedestal, with a drinking glass on it.</summary>
        private static GameObject SideTablePrefab(Palette m) =>
            FurnitureAsset("PoolSideTable", FurnitureKind.POOL_SIDE_TABLE, (new Vector3(0f, 0.265f, 0f), new Vector3(0.55f, 0.53f, 0.55f)), (new Vector3(0f, 0.53f, 0f), new Vector2(0.5f, 0.5f)), root =>
            {
                Cylinder(root, "Top", new Vector3(0f, 0.515f, 0f), 0.55f, 0.03f, m.Frame);
                Cylinder(root, "Pedestal", new Vector3(0f, 0.265f, 0f), 0.06f, 0.47f, m.Steel);
                Cylinder(root, "Base", new Vector3(0f, 0.015f, 0f), 0.36f, 0.03f, m.Steel);
                Cylinder(root, "DrinkGlass", new Vector3(0.1f, 0.59f, 0.05f), 0.07f, 0.12f, m.Glass);
            });

        /// <summary>A lidded storage bin, its front toward local -z: a white body, a blue lid and a steel pull.</summary>
        private static GameObject StorageBinPrefab(Palette m) =>
            FurnitureAsset("PoolStorageBin", FurnitureKind.POOL_STORAGE_BIN, (new Vector3(0f, 0.375f, 0f), new Vector3(0.57f, 0.75f, BinDepth)), (new Vector3(0f, 0.75f, 0f), new Vector2(0.57f, 0.62f)), root =>
            {
                Cube(root, "Body", new Vector3(0f, 0.35f, 0f), new Vector3(0.55f, 0.7f, 0.6f), m.Frame);
                Cube(root, "Lid", new Vector3(0f, 0.725f, 0f), new Vector3(0.57f, 0.05f, 0.62f), m.Slide);
                Cube(root, "Pull", new Vector3(0f, 0.55f, -0.315f), new Vector3(0.2f, 0.03f, 0.03f), m.Steel);
            });

        /// <summary>
        /// The bar counter, 2.3 m long along local x, its customer side toward local -z: a dark wood body with three panels, a stone top
        /// overhanging the customer side, a steel foot rail, and a shaker and two glasses on the top.
        /// </summary>
        private static GameObject BarCounterPrefab(Palette m) =>
            FurnitureAsset("PoolBarCounter", FurnitureKind.POOL_BAR_COUNTER, (new Vector3(0f, 0.535f, 0f), new Vector3(2.3f, 1.07f, 0.7f)), (new Vector3(0f, 1.07f, 0f), new Vector2(2.3f, 0.7f)), root =>
            {
                Cube(root, "Body", new Vector3(0f, 0.51f, 0.05f), new Vector3(2.2f, 1.02f, 0.5f), m.DarkWood);
                for (var i = 0; i < 3; i++)
                {
                    Cube(root, $"Panel{i + 1}", new Vector3((i - 1) * 0.72f, 0.55f, -0.205f), new Vector3(0.6f, 0.7f, 0.01f), m.Wood);
                }

                Cube(root, "Top", new Vector3(0f, 1.045f, 0f), new Vector3(2.3f, 0.05f, 0.7f), m.Stone);
                Rod(root, "FootRail", new Vector3(-1.05f, 0.22f, -0.3f), new Vector3(1.05f, 0.22f, -0.3f), 0.04f, m.Steel);
                for (var i = 0; i < 3; i++)
                {
                    var x = (i - 1) * 0.9f;
                    Rod(root, $"FootRailBracket{i + 1}", new Vector3(x, 0.22f, -0.2f), new Vector3(x, 0.22f, -0.3f), 0.03f, m.Steel);
                }

                Cylinder(root, "Shaker", new Vector3(0.6f, 1.15f, 0.1f), 0.08f, 0.2f, m.Steel);
                Cylinder(root, "CocktailGlass1", new Vector3(-0.4f, 1.12f, -0.1f), 0.08f, 0.1f, m.Glass);
                Cylinder(root, "CocktailGlass2", new Vector3(-0.2f, 1.12f, -0.05f), 0.08f, 0.1f, m.Glass);
            });

        /// <summary>A bar-height stool: a leather seat at 0.79 m on a steel post with a foot ring and a round base.</summary>
        private static GameObject BarStoolPrefab(Palette m) =>
            FurnitureAsset("PoolBarStool", FurnitureKind.POOL_BAR_STOOL, (new Vector3(0f, 0.395f, 0f), new Vector3(0.46f, 0.79f, 0.46f)), (new Vector3(0f, 0.79f, 0f), new Vector2(0.42f, 0.42f)), root =>
            {
                Cylinder(root, "Seat", new Vector3(0f, 0.755f, 0f), 0.42f, 0.07f, m.Leather);
                Cylinder(root, "Post", new Vector3(0f, 0.38f, 0f), 0.05f, 0.68f, m.Steel);
                Cylinder(root, "FootRing", new Vector3(0f, 0.32f, 0f), 0.36f, 0.015f, m.Steel);
                Cylinder(root, "Base", new Vector3(0f, 0.015f, 0f), 0.46f, 0.03f, m.Steel);
            });

        /// <summary>
        /// The bar's back shelves, 2.8 m wide along local x, their front toward local -z: a dark wood case and lower cabinet, glass shelves,
        /// a glowing backlight strip behind each row, and four rows of eight cocktail bottles in four shapes and six colors.
        /// </summary>
        private static GameObject BarShelvesPrefab(Palette m) =>
            FurnitureAsset("PoolBarShelves", FurnitureKind.POOL_BAR_SHELVES, (new Vector3(0f, ShelvesHeight / 2f, 0f), new Vector3(ShelvesWidth, ShelvesHeight, ShelvesDepth)), (new Vector3(0f, ShelvesHeight, 0f), new Vector2(ShelvesWidth, ShelvesDepth)), root =>
            {
                Cube(root, "Back", new Vector3(0f, ShelvesHeight / 2f, 0.16f), new Vector3(ShelvesWidth, ShelvesHeight, 0.03f), m.DarkWood);
                Cube(root, "SideWest", new Vector3(-1.385f, ShelvesHeight / 2f, 0f), new Vector3(0.03f, ShelvesHeight, ShelvesDepth), m.DarkWood);
                Cube(root, "SideEast", new Vector3(1.385f, ShelvesHeight / 2f, 0f), new Vector3(0.03f, ShelvesHeight, ShelvesDepth), m.DarkWood);
                Cube(root, "Cabinet", new Vector3(0f, 0.45f, -0.01f), new Vector3(2.74f, 0.9f, 0.33f), m.DarkWood);
                Cube(root, "CabinetTop", new Vector3(0f, 0.915f, -0.01f), new Vector3(2.74f, 0.03f, 0.33f), m.Stone);
                Cube(root, "PullWest", new Vector3(-0.35f, 0.7f, -0.18f), new Vector3(0.2f, 0.02f, 0.02f), m.Steel);
                Cube(root, "PullEast", new Vector3(0.35f, 0.7f, -0.18f), new Vector3(0.2f, 0.02f, 0.02f), m.Steel);
                Cube(root, "Cap", new Vector3(0f, ShelvesHeight - 0.02f, 0f), new Vector3(ShelvesWidth, 0.04f, ShelvesDepth), m.DarkWood);

                var bottle = 1;
                for (var row = 0; row < BottleRows.Length; row++)
                {
                    var y = BottleRows[row];
                    if (row > 0)
                    {
                        Cube(root, $"Shelf{row}", new Vector3(0f, y - 0.01f, -0.01f), new Vector3(2.72f, 0.02f, 0.3f), m.Glass);
                    }

                    PlaygroundBuilder.Glow(Cube(root, $"Backlight{row + 1}", new Vector3(0f, y + 0.2f, 0.14f), new Vector3(2.7f, 0.04f, 0.01f), m.Emissive));
                    for (var col = 0; col < BottlesPerRow; col++)
                    {
                        var x = (col - ((BottlesPerRow - 1) / 2f)) * BottlePitch;
                        var shape = ((row * 3) + col) % 4;
                        var glass = m.Bottles[((row * 2) + col) % m.Bottles.Length];
                        Bottle(root, $"Bottle{bottle++}", new Vector3(x, y, -0.02f), shape, glass, shape % 2 == 0 ? m.DarkWood : m.Steel);
                    }
                }
            });

        /// <summary>
        /// One cocktail bottle standing at <paramref name="at"/>: shape 0 a round bottle, 1 a square one, 2 a squat one, 3 a tall slim
        /// liqueur bottle, each with a neck and a cap.
        /// </summary>
        private static void Bottle(Transform root, string name, Vector3 at, int shape, Material glass, Material cap)
        {
            var bottle = new GameObject(name) { layer = root.gameObject.layer };
            bottle.transform.SetParent(root, false);
            bottle.transform.localPosition = at;
            var t = bottle.transform;
            switch (shape)
            {
                case 0:
                    Cylinder(t, "Body", new Vector3(0f, 0.11f, 0f), 0.075f, 0.22f, glass);
                    Cylinder(t, "Neck", new Vector3(0f, 0.265f, 0f), 0.026f, 0.09f, glass);
                    Cylinder(t, "Cap", new Vector3(0f, 0.32f, 0f), 0.03f, 0.02f, cap);
                    break;
                case 1:
                    Cube(t, "Body", new Vector3(0f, 0.1f, 0f), new Vector3(0.08f, 0.2f, 0.08f), glass);
                    Cylinder(t, "Neck", new Vector3(0f, 0.225f, 0f), 0.03f, 0.05f, glass);
                    Cylinder(t, "Cap", new Vector3(0f, 0.2625f, 0f), 0.034f, 0.025f, cap);
                    break;
                case 2:
                    Cylinder(t, "Body", new Vector3(0f, 0.075f, 0f), 0.11f, 0.15f, glass);
                    Cylinder(t, "Neck", new Vector3(0f, 0.175f, 0f), 0.03f, 0.05f, glass);
                    Cylinder(t, "Cap", new Vector3(0f, 0.21f, 0f), 0.034f, 0.02f, cap);
                    break;
                default:
                    Cylinder(t, "Body", new Vector3(0f, 0.14f, 0f), 0.06f, 0.28f, glass);
                    Cylinder(t, "Neck", new Vector3(0f, 0.315f, 0f), 0.022f, 0.07f, glass);
                    Cylinder(t, "Cap", new Vector3(0f, 0.36f, 0f), 0.026f, 0.02f, cap);
                    break;
            }
        }

        /// <summary>Places an instance of <paramref name="prefab"/> named <paramref name="name"/>; its furniture label is set to the same text.</summary>
        private static void Place(GameObject prefab, string name, Transform root, Scene scene, Vector3 position, float yaw)
        {
            var piece = (GameObject)PrefabUtility.InstantiatePrefab(prefab, scene);
            piece.name = name;
            piece.transform.SetParent(root, false);
            piece.transform.SetPositionAndRotation(position, Quaternion.Euler(0f, yaw, 0f));
            var furniture = piece.GetComponent<FurnitureAuthoring>();
            if (furniture != null)
            {
                var authoring = new SerializedObject(furniture);
                authoring.FindProperty("label").stringValue = name;
                authoring.ApplyModifiedPropertiesWithoutUndo();
            }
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

        private static Renderer Cube(Transform root, string name, Vector3 center, Vector3 size, Material material) =>
            PlaygroundBuilder.Part(PrimitiveType.Cube, name, root, center, size, material);

        /// <summary>A cylinder of <paramref name="diameter"/> and <paramref name="height"/>; the primitive is 2 units tall, so its y scale is half the height.</summary>
        private static Renderer Cylinder(Transform root, string name, Vector3 center, float diameter, float height, Material material) =>
            PlaygroundBuilder.Part(PrimitiveType.Cylinder, name, root, center, new Vector3(diameter, height / 2f, diameter), material);

        /// <summary>A collider-less cylinder of <paramref name="diameter"/> from <paramref name="a"/> to <paramref name="b"/>.</summary>
        private static void Rod(Transform root, string name, Vector3 a, Vector3 b, float diameter, Material material)
        {
            var rod = Cylinder(root, name, (a + b) / 2f, diameter, Vector3.Distance(a, b), material);
            rod.transform.localRotation = Quaternion.FromToRotation(Vector3.up, b - a);
        }

        private static void Turned(Renderer renderer, Quaternion rotation) => renderer.transform.localRotation = rotation;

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

        /// <summary>A glossy URP Lit material from <c>Assets/Art/Placeholder</c>, created in <paramref name="rgb"/> only when its asset is missing.</summary>
        private static Material Glossy(string name, int rgb)
        {
            var existing = AssetDatabase.LoadAssetAtPath<Material>($"{PlaygroundBuilder.ArtFolder}/{name}.mat");
            if (existing != null)
            {
                return existing;
            }

            var material = PlaygroundBuilder.LitMaterial(name, PlaygroundBuilder.Hex(rgb));
            material.SetFloat("_Smoothness", GlossySmoothness);
            EditorUtility.SetDirty(material);
            return material;
        }

        /// <summary>
        /// <c>PoolWater.mat</c>, created only when missing: URP Lit, transparent blue-green at alpha 0.55, smoothness 0.95. The transparent
        /// setup is <c>PlaygroundBuilder.TransparentMaterial</c>'s, repeated here because that helper is private to the playground builder.
        /// </summary>
        private static Material WaterMaterial()
        {
            var existing = AssetDatabase.LoadAssetAtPath<Material>($"{PlaygroundBuilder.ArtFolder}/{WaterMaterialName}.mat");
            if (existing != null)
            {
                return existing;
            }

            var color = PlaygroundBuilder.Hex(WaterColor);
            color.a = WaterAlpha;
            var material = PlaygroundBuilder.LitMaterial(WaterMaterialName, color);
            material.SetFloat("_Surface", 1f);
            material.SetFloat("_Blend", 0f);
            material.SetFloat("_SrcBlend", (float)BlendMode.SrcAlpha);
            material.SetFloat("_DstBlend", (float)BlendMode.OneMinusSrcAlpha);
            material.SetFloat("_ZWrite", 0f);
            material.EnableKeyword("_SURFACE_TYPE_TRANSPARENT");
            material.renderQueue = (int)RenderQueue.Transparent;
            material.SetOverrideTag("RenderType", "Transparent");
            material.SetFloat("_Smoothness", WaterSmoothness);
            EditorUtility.SetDirty(material);
            return material;
        }

        /// <summary>
        /// <c>FloatingHair.mat</c>, created only when missing: URP Lit in the hair's root color, smoothness 0.75 for wet hair, drawn on
        /// both faces so a strand shows whichever way it curls (docs/specs/30-room-hair.md rule 3.12.2).
        /// </summary>
        private static Material FloatingHairMaterial()
        {
            var existing = AssetDatabase.LoadAssetAtPath<Material>($"{PlaygroundBuilder.ArtFolder}/{FloatingHairMaterialName}.mat");
            if (existing != null)
            {
                return existing;
            }

            var material = PlaygroundBuilder.LitMaterial(FloatingHairMaterialName, PlaygroundBuilder.Hex(FloatingHairColor));
            material.SetFloat("_Smoothness", FloatingHairSmoothness);
            material.SetFloat("_Cull", (float)CullMode.Off);
            material.doubleSidedGI = true;
            EditorUtility.SetDirty(material);
            return material;
        }

        /// <summary>The pool room's materials, loaded once per build.</summary>
        private sealed class Palette
        {
            internal Palette()
            {
                Grid = Placeholder("Grid");
                Wall = Placeholder("Wall");
                Frame = Placeholder("Frame");
                Glass = Placeholder("Glass");
                Tile = Placeholder("Tile");
                Stone = Placeholder("Stone");
                Steel = Placeholder("Steel");
                Fabric = Placeholder("Fabric");
                Leather = Placeholder("Leather");
                Wood = Placeholder("Wood");
                DarkWood = Placeholder("DarkWood");
                Emissive = Placeholder(HouseLighting.EmissiveName);
                Water = WaterMaterial();
                Slide = Glossy(SlideMaterialName, SlideColor);
                Bottles = BottleColors.Select(b => Glossy(b.Name, b.Color)).ToArray();
            }

            internal Material Grid { get; }

            internal Material Wall { get; }

            internal Material Frame { get; }

            internal Material Glass { get; }

            internal Material Tile { get; }

            internal Material Stone { get; }

            internal Material Steel { get; }

            internal Material Fabric { get; }

            internal Material Leather { get; }

            internal Material Wood { get; }

            internal Material DarkWood { get; }

            /// <summary><c>HouseEmissive.mat</c>, for the downlights' trims and the bar's backlight strips.</summary>
            internal Material Emissive { get; }

            /// <summary><c>PoolWater.mat</c>, the transparent water.</summary>
            internal Material Water { get; }

            /// <summary><c>PoolSlide.mat</c>, the glossy blue of the slide's chute and the bins' lids.</summary>
            internal Material Slide { get; }

            /// <summary>The bottles' glass colors.</summary>
            internal Material[] Bottles { get; }
        }
    }
}
