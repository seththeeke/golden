using System.IO;
using System.Linq;
using Golden.Runtime.Architecture;
using Golden.Runtime.Furniture;
using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.SceneManagement;

namespace Golden.Editor
{
    /// <summary>
    /// Builds the master suite of docs/specs/23-house-graybox.md rule 3.19: the shells of the bedroom, the bathroom and the walk-in
    /// closet under <c>House</c>, the bedroom's two front windows, the bedroom's furniture and pictures under the root
    /// <c>MasterFurniture</c>, and the three rooms' downlights under <c>Lighting</c>. The bath and closet interiors are built elsewhere.
    /// The door openings in the bedroom's east wall are left empty for the working doors of rule 3.20.
    /// </summary>
    /// <remarks>Runs after <c>House</c> holds the Great Room and after <see cref="HouseLighting.Build"/> has made <c>HouseEmissive.mat</c>.</remarks>
    internal static class HouseMasterSuite
    {
        /// <summary>The root that holds the bedroom's furniture and pictures.</summary>
        internal const string FurnitureRootName = "MasterFurniture";

        /// <summary>Rule 3.19.1: the bedroom's room id.</summary>
        internal const string BedroomRoom = "house-master-bedroom";

        private const string HouseName = "House";
        private const string BedroomName = "MasterBedroom";
        private const string BathName = "MasterBath";
        private const string ClosetName = "MasterCloset";
        private const string PrefabFolder = "Assets/Prefabs/House";

        private const float Wall = 0.2f;

        /// <summary>Rules 3.19.1 and 3.19.2: every room of the suite has a 12 ft ceiling.</summary>
        private const float Height = 3.6576f;

        // Rule 3.19.1: the bedroom's interior; its west wall is the Great Room's east wall (x 10.668 to 10.868).
        private const float BedWestX = 10.868f;
        private const float BedEastX = 23.0f;
        private const float BedSouthZ = -9.144f;
        private const float BedNorthZ = -1.8288f;

        // Rule 3.19.2: the bathroom's and the closet's interiors, east of the bedroom's east wall (x 23.0 to 23.2).
        private const float SuiteWestX = 23.2f;
        private const float SuiteEastX = 32.3f;
        private const float BathSouthZ = -4.4f;
        private const float BathNorthZ = 0.7f;
        private const float ClosetSouthZ = -9.144f;
        private const float ClosetNorthZ = -5.2f;

        /// <summary>The plane between the bath's and the closet's walls, which together fill z -5.2 to -4.4.</summary>
        private const float DividerZ = -4.8f;

        // Rules 3.19.7 and 3.11.2: the bath and closet doorways in the bedroom's east wall, 3 by 8 ft, with 0.08 m casing bars 0.02 m proud.
        private const float BathDoorZ = -2.6f;
        private const float ClosetDoorZ = -7.0f;
        private const float OpeningHalfWidth = HouseSideWalls.OpeningHalfWidth;
        private const float OpeningHeight = HouseSideWalls.OpeningHeight;
        private const float CasingWidth = HouseSideWalls.CasingWidth;
        private const float CasingDepth = 0.02f;

        // Rule 3.19.3: two 8 ft windows from 3 to 8 ft in the bedroom's south wall.
        private const float WindowSill = 0.9144f;
        private const float WindowHead = 2.4384f;
        private const float WindowHalfWidth = 1.2192f;
        private const float WindowWestX = 14.0f;
        private const float WindowEastX = 19.9f;
        private const int Mullions = 3;

        // Rule 3.4.4: the frame bars and the glass.
        private const float FrameBar = 0.06f;
        private const float FrameDepth = 0.1f;
        private const float GlassThickness = 0.02f;

        // Rule 3.18.5: downlights 0.02 m below the ceiling on a grid of 4 m along x by 2 m along z, at least 0.6 m from every wall.
        private const float RecessDepth = 0.02f;
        private const float ColumnSpacing = 4f;
        private const float RowSpacing = 2f;
        private const float WallClearance = 0.6f;

        /// <summary>The gap left between a piece's back and the wall it stands against.</summary>
        private const float WallGap = 0.01f;

        // Rule 3.19.4: the king bed, centered on x 16.9 against the north wall.
        private const float BedX = 16.9f;
        private const float MattressWidth = 1.9304f;
        private const float MattressLength = 2.1336f;
        private const float MattressTop = 0.6f;
        private const float MattressThickness = 0.25f;
        private const float HeadboardHeight = 1.4f;
        private const float HeadboardDepth = 0.08f;
        private const float BedRail = 0.05f;
        private const float PillowWidth = 0.7f;
        private const float PillowHeight = 0.12f;
        private const float PillowDepth = 0.4f;

        // The nightstands and the bedside lamps on them.
        private const float NightstandWidth = 0.6f;
        private const float NightstandHeight = 0.6f;
        private const float NightstandDepth = 0.45f;
        private const float NightstandGap = 0.1f;
        private const float DrawerFrontDepth = 0.02f;
        private const float BedsideLampSide = 0.3f;
        private const float BedsideLampHeight = 0.55f;
        private const float BedsideLampBaseSide = 0.2f;
        private const float BedsideLampBaseHeight = 0.04f;
        private const float BedsideLampStemSide = 0.03f;
        private const float BedsideLampShadeHeight = 0.25f;

        // Rule 3.19.4: the long dressers, 1.8 by 0.9 by 0.5 m, three rows of two drawers.
        private const float DresserLength = 1.8f;
        private const float DresserHeight = 0.9f;
        private const float DresserDepth = 0.5f;
        private const int DresserRows = 3;
        private const float DresserWestZ = -6.8f;
        private const float DresserEastZ = -4.8f;

        // The seating area at the foot of the bed.
        private const float SeatHeight = 0.45f;
        private const float SeatBackHeight = 0.85f;
        private const float SeatBackDepth = 0.2f;
        private const float SeatArmWidth = 0.15f;
        private const float SeatArmY = 0.55f;
        private const float SeatArmHeight = 0.2f;
        private const float LoveseatLength = 1.6f;
        private const float ArmchairLength = 0.85f;
        private const float SeatDepth = 0.85f;
        private const float SideTableSide = 0.6f;
        private const float SideTableHeight = 0.55f;
        private const float SideTableTop = 0.04f;
        private const float SideTablePedestal = 0.08f;
        private const float SideTableFootSide = 0.35f;
        private const float SideTableFoot = 0.03f;
        private const float SeatingZ = -6.4f;
        private const float LoveseatZ = -7.4f;
        private const float ArmchairOffset = 1.15f;

        // Board sizes shared by the case pieces.
        private const float CaseTop = 0.04f;

        /// <summary>Every prefab's front faces local -z, so yaw 180 faces it north.</summary>
        private const float FacingNorth = 180f;

        /// <summary>Yaw that faces a prefab's local -z front east.</summary>
        private const float FacingEast = -90f;

        /// <summary>Yaw that faces a prefab's local -z front west.</summary>
        private const float FacingWest = 90f;

        /// <summary>
        /// Rule 3.19.4 with rule 3.14.9: each bedroom picture's name, wall, center along that wall (x on the north wall, z on the west
        /// wall), width and height. The north wall's two hang either side of the bed and its nightstands; the west wall's one hangs
        /// above the west dresser, clear of the Great Room door's opening (z -4.3672 to -3.4528) and the wall ends.
        /// </summary>
        [Unity.Scripting.LifecycleManagement.NoAutoStaticsCleanup]
        private static readonly (string Name, string Wall, float Along, float Width, float Height)[] Pictures =
        {
            ("PictureNorth1", "North", 12.9f, 2.4f, 1.5f),
            ("PictureNorth2", "North", 20.9f, 2.4f, 1.5f),
            ("PictureWest1", "West", DresserWestZ, 2.0f, 1.4f),
        };

        /// <summary>Replaces the suite's three rooms under <c>House</c>, the root <c>MasterFurniture</c> and the suite's downlights.</summary>
        internal static void Build(Scene scene)
        {
            var house = Root(scene, HouseName);
            foreach (var name in new[] { BedroomName, BathName, ClosetName })
            {
                var old = house.transform.Find(name);
                if (old != null)
                {
                    Object.DestroyImmediate(old.gameObject);
                }
            }

            var grid = Placeholder("Grid");
            var wall = Placeholder("Wall");
            BuildBedroom(Room(house.transform, BedroomName), grid, wall);
            BuildBath(Room(house.transform, BathName), grid, wall);
            BuildCloset(Room(house.transform, ClosetName), grid, wall);
            BuildFurniture(scene);
            BuildLights(Root(scene, PlaygroundBuilder.LightingName).transform);
        }

        /// <summary>
        /// Rules 3.19.1 and 3.19.3: the bedroom's floor and ceiling, its north wall, its east wall around the two empty doorways with
        /// their headers and casings, and its south wall around the two windows.
        /// </summary>
        private static void BuildBedroom(Transform room, Material grid, Material wall)
        {
            var outerSouth = BedSouthZ - Wall;
            var outerNorth = BedNorthZ + Wall;
            var eastOuter = BedEastX + Wall;
            Slab(room, "Floor", BedWestX, eastOuter, -Wall, 0f, outerSouth, outerNorth, grid, false);
            Slab(room, "Ceiling", BedWestX, eastOuter, Height, Height + Wall, outerSouth, outerNorth, wall, true);
            Slab(room, "WallNorth", BedWestX, BedEastX, 0f, Height, BedNorthZ, outerNorth, wall, true);

            // The east wall, south to north: below the closet doorway, between the doorways, north of the bath doorway; a header over each.
            var closetSouth = ClosetDoorZ - OpeningHalfWidth;
            var closetNorth = ClosetDoorZ + OpeningHalfWidth;
            var bathSouth = BathDoorZ - OpeningHalfWidth;
            var bathNorth = BathDoorZ + OpeningHalfWidth;
            Slab(room, "WallEast1", BedEastX, eastOuter, 0f, Height, outerSouth, closetSouth, wall, true);
            Slab(room, "WallEastHeader1", BedEastX, eastOuter, OpeningHeight, Height, closetSouth, closetNorth, wall, true);
            Slab(room, "WallEast2", BedEastX, eastOuter, 0f, Height, closetNorth, bathSouth, wall, true);
            Slab(room, "WallEastHeader2", BedEastX, eastOuter, OpeningHeight, Height, bathSouth, bathNorth, wall, true);
            Slab(room, "WallEast3", BedEastX, eastOuter, 0f, Height, bathNorth, outerNorth, wall, true);
            var frame = Placeholder("Frame");
            Casing(room, "OpeningCloset", ClosetDoorZ, frame);
            Casing(room, "OpeningBath", BathDoorZ, frame);

            // Rule 3.19.3: the south wall on the house's front, solid below the sills, above the heads and between the windows.
            var west0 = WindowWestX - WindowHalfWidth;
            var west1 = WindowWestX + WindowHalfWidth;
            var east0 = WindowEastX - WindowHalfWidth;
            var east1 = WindowEastX + WindowHalfWidth;
            Slab(room, "WallSouthBase", BedWestX, BedEastX, 0f, WindowSill, outerSouth, BedSouthZ, wall, true);
            Slab(room, "WallSouthTop", BedWestX, BedEastX, WindowHead, Height, outerSouth, BedSouthZ, wall, true);
            Slab(room, "WallSouthWest", BedWestX, west0, WindowSill, WindowHead, outerSouth, BedSouthZ, wall, true);
            Slab(room, "WallSouthMiddle", west1, east0, WindowSill, WindowHead, outerSouth, BedSouthZ, wall, true);
            Slab(room, "WallSouthEast", east1, BedEastX, WindowSill, WindowHead, outerSouth, BedSouthZ, wall, true);
            var plane = BedSouthZ - (Wall / 2f);
            Window(room, "MasterWindow1", west0, west1, WindowSill, WindowHead, plane, frame);
            Window(room, "MasterWindow2", east0, east1, WindowSill, WindowHead, plane, frame);
        }

        /// <summary>
        /// Rule 3.19.2: the bathroom's floor and ceiling and its west, north, east and south walls. Its west wall runs from the
        /// bedroom's north wall line to the north wall and spans floor slab to ceiling slab; south of it the bedroom's east wall serves.
        /// Its south wall fills half the solid between the bath and the closet.
        /// </summary>
        private static void BuildBath(Transform room, Material grid, Material wall)
        {
            var outerNorth = BathNorthZ + Wall;
            var outerEast = SuiteEastX + Wall;
            var westFrom = BedNorthZ + Wall;
            Slab(room, "Floor", SuiteWestX, outerEast, -Wall, 0f, DividerZ, outerNorth, grid, false);
            Slab(room, "Ceiling", SuiteWestX, outerEast, Height, Height + Wall, DividerZ, outerNorth, wall, true);
            Slab(room, "WallWest", BedEastX, SuiteWestX, -Wall, Height + Wall, westFrom, outerNorth, wall, true);
            Slab(room, "WallNorth", SuiteWestX, outerEast, 0f, Height, BathNorthZ, outerNorth, wall, true);
            Slab(room, "WallEast", SuiteEastX, outerEast, 0f, Height, DividerZ, BathNorthZ, wall, true);
            Slab(room, "WallSouth", SuiteWestX, SuiteEastX, 0f, Height, DividerZ, BathSouthZ, wall, true);
        }

        /// <summary>
        /// Rule 3.19.2: the closet's floor and ceiling, its north wall (the other half of the solid between the bath and the closet),
        /// its east wall and its south wall on the house's front; the bedroom's east wall is its west wall.
        /// </summary>
        private static void BuildCloset(Transform room, Material grid, Material wall)
        {
            var outerSouth = ClosetSouthZ - Wall;
            var outerEast = SuiteEastX + Wall;
            Slab(room, "Floor", SuiteWestX, outerEast, -Wall, 0f, outerSouth, DividerZ, grid, false);
            Slab(room, "Ceiling", SuiteWestX, outerEast, Height, Height + Wall, outerSouth, DividerZ, wall, true);
            Slab(room, "WallNorth", SuiteWestX, SuiteEastX, 0f, Height, ClosetNorthZ, DividerZ, wall, true);
            Slab(room, "WallEast", SuiteEastX, outerEast, 0f, Height, outerSouth, DividerZ, wall, true);
            Slab(room, "WallSouth", SuiteWestX, SuiteEastX, 0f, Height, outerSouth, ClosetSouthZ, wall, true);
        }

        /// <summary>
        /// An empty doorway's casing on both faces of the bedroom's east wall (rule 3.11.2): on each face two side bars and a head bar,
        /// 0.08 m wide and 0.02 m proud, without colliders, under a root at the opening's floor center in the wall's center plane.
        /// </summary>
        private static void Casing(Transform room, string name, float z, Material frame)
        {
            var root = new GameObject(name) { layer = PlaygroundBuilder.EnvironmentLayer };
            root.transform.SetParent(room, false);
            root.transform.localPosition = new Vector3(BedEastX + (Wall / 2f), 0f, z);
            var sideZ = OpeningHalfWidth + (CasingWidth / 2f);
            var sideSize = new Vector3(CasingDepth, OpeningHeight, CasingWidth);
            var headSize = new Vector3(CasingDepth, CasingWidth, (OpeningHalfWidth + CasingWidth) * 2f);
            foreach (var (face, outward) in new[] { ("West", -1f), ("East", 1f) })
            {
                var x = outward * ((Wall / 2f) + (CasingDepth / 2f));
                PlaygroundBuilder.Part(PrimitiveType.Cube, $"Casing{face}South", root.transform, new Vector3(x, OpeningHeight / 2f, -sideZ), sideSize, frame);
                PlaygroundBuilder.Part(PrimitiveType.Cube, $"Casing{face}North", root.transform, new Vector3(x, OpeningHeight / 2f, sideZ), sideSize, frame);
                PlaygroundBuilder.Part(PrimitiveType.Cube, $"Casing{face}Head", root.transform, new Vector3(x, OpeningHeight + (CasingWidth / 2f), 0f), headSize, frame);
            }
        }

        /// <summary>
        /// A window from <paramref name="x0"/> to <paramref name="x1"/> and <paramref name="sill"/> to <paramref name="head"/> on the wall
        /// plane at <paramref name="z"/>, as <c>HouseSouthWall</c>'s (rule 3.4.4): a glass pane with no collider or shadow, and a frame of
        /// sill, head, two jambs and three mullions casting shadows with no collider.
        /// </summary>
        private static void Window(Transform parent, string name, float x0, float x1, float sill, float head, float z, Material frame)
        {
            var window = new GameObject(name) { layer = PlaygroundBuilder.EnvironmentLayer };
            window.transform.SetParent(parent, false);
            window.transform.localPosition = new Vector3((x0 + x1) / 2f, (sill + head) / 2f, z);
            var width = x1 - x0;
            var height = head - sill;
            var glass = PlaygroundBuilder.Part(PrimitiveType.Cube, "Glass", window.transform, Vector3.zero, new Vector3(width, height, GlassThickness), Placeholder("Glass"));
            PlaygroundBuilder.WindowStop(window.transform, width, height);
            glass.shadowCastingMode = ShadowCastingMode.Off;

            var half = FrameBar / 2f;
            Bar(window.transform, "Sill", new Vector3(0f, (-height / 2f) + half, 0f), new Vector3(width, FrameBar, FrameDepth), frame);
            Bar(window.transform, "Head", new Vector3(0f, (height / 2f) - half, 0f), new Vector3(width, FrameBar, FrameDepth), frame);
            Bar(window.transform, "JambWest", new Vector3((-width / 2f) + half, 0f, 0f), new Vector3(FrameBar, height, FrameDepth), frame);
            Bar(window.transform, "JambEast", new Vector3((width / 2f) - half, 0f, 0f), new Vector3(FrameBar, height, FrameDepth), frame);
            for (var i = 1; i <= Mullions; i++)
            {
                Bar(window.transform, $"Mullion{i}", new Vector3((-width / 2f) + (width * i / (Mullions + 1)), 0f, 0f), new Vector3(FrameBar, height, FrameDepth), frame);
            }
        }

        private static void Bar(Transform parent, string name, Vector3 center, Vector3 size, Material material) =>
            PlaygroundBuilder.Part(PrimitiveType.Cube, name, parent, center, size, material);

        /// <summary>Rule 3.19.4: replaces the root <c>MasterFurniture</c> with the bedroom's pieces and pictures, rewriting the prefabs first.</summary>
        private static void BuildFurniture(Scene scene)
        {
            foreach (var old in scene.GetRootGameObjects().Where(go => go.name == FurnitureRootName))
            {
                Object.DestroyImmediate(old);
            }

            var wood = Placeholder("Wood");
            var darkWood = Placeholder("DarkWood");
            var fabric = Placeholder("Fabric");
            var frame = Placeholder("Frame");
            var shade = Placeholder("LampShade");
            var canvas = Placeholder("Canvas");

            var bed = KingBedPrefab(darkWood, fabric);
            var nightstand = NightstandPrefab(wood, darkWood);
            var lamp = BedsideLampPrefab(frame, shade);
            var dresser = LongDresserPrefab(wood, darkWood);
            var loveseat = SeatPrefab("Loveseat", FurnitureKind.LOVESEAT, LoveseatLength, fabric);
            var armchair = SeatPrefab("Armchair", FurnitureKind.ARMCHAIR, ArmchairLength, fabric);
            var sideTable = SideTablePrefab(wood);

            var root = new GameObject(FurnitureRootName) { layer = PlaygroundBuilder.EnvironmentLayer };
            SceneManager.MoveGameObjectToScene(root, scene);
            var parent = root.transform;

            // The bed's headboard stands against the north wall; its foot faces south (yaw 0 faces the local -z front south).
            var bedDepth = MattressLength + HeadboardDepth;
            Place(bed, "KingBed", parent, scene, new Vector3(BedX, 0f, BedNorthZ - WallGap - (bedDepth / 2f)), 0f);

            var standOffset = ((MattressWidth / 2f) + BedRail) + NightstandGap + (NightstandWidth / 2f);
            var standZ = BedNorthZ - WallGap - (NightstandDepth / 2f);
            foreach (var (side, sign) in new[] { ("West", -1f), ("East", 1f) })
            {
                var x = BedX + (sign * standOffset);
                Place(nightstand, $"Nightstand{side}", parent, scene, new Vector3(x, 0f, standZ), 0f);
                Place(lamp, $"BedsideLamp{side}", parent, scene, new Vector3(x, NightstandHeight, standZ), 0f);
            }

            // The dressers' backs stand against the west and east walls, clear of the doorways (rule 3.11.1 at z -3.91; rule 3.19.7).
            var dresserInset = WallGap + (DresserDepth / 2f);
            Place(dresser, "DresserWest", parent, scene, new Vector3(BedWestX + dresserInset, 0f, DresserWestZ), FacingEast);
            Place(dresser, "DresserEast", parent, scene, new Vector3(BedEastX - dresserInset, 0f, DresserEastZ), FacingWest);

            // The seating area at the foot of the bed: the loveseat faces north across the table, the armchairs face it from the sides.
            Place(sideTable, "SideTable", parent, scene, new Vector3(BedX, 0f, SeatingZ), 0f);
            Place(loveseat, "Loveseat", parent, scene, new Vector3(BedX, 0f, LoveseatZ), FacingNorth);
            Place(armchair, "ArmchairWest", parent, scene, new Vector3(BedX - ArmchairOffset, 0f, SeatingZ), FacingEast);
            Place(armchair, "ArmchairEast", parent, scene, new Vector3(BedX + ArmchairOffset, 0f, SeatingZ), FacingWest);

            foreach (var picture in Pictures)
            {
                var (point, inward) = picture.Wall == "North"
                    ? (new Vector3(picture.Along, HouseDecor.PictureHeightCenter, BedNorthZ), Vector3.back)
                    : (new Vector3(BedWestX, HouseDecor.PictureHeightCenter, picture.Along), Vector3.right);
                HouseDecor.Framed(
                    parent, picture.Name, DecorKind.PICTURE, BedroomRoom, point, inward,
                    picture.Width, picture.Height, HouseDecor.PictureDepth, HouseDecor.PictureBorder, canvas, frame);
            }
        }

        /// <summary>Rule 3.19.8: the downlights of each room under <c>Lighting/MasterBedroom</c>, <c>Lighting/MasterBath</c> and <c>Lighting/MasterCloset</c>.</summary>
        private static void BuildLights(Transform lighting)
        {
            var trimPath = $"{PlaygroundBuilder.ArtFolder}/{HouseLighting.EmissiveName}.mat";
            var trim = AssetDatabase.LoadAssetAtPath<Material>(trimPath);
            if (trim == null)
            {
                throw new System.InvalidOperationException($"{trimPath} is missing; HouseLighting.Build makes it.");
            }

            Downlights(lighting, BedroomName, BedWestX, BedEastX, BedSouthZ, BedNorthZ, trim);
            Downlights(lighting, BathName, SuiteWestX, SuiteEastX, BathSouthZ, BathNorthZ, trim);
            Downlights(lighting, ClosetName, SuiteWestX, SuiteEastX, ClosetSouthZ, ClosetNorthZ, trim);
        }

        /// <summary>
        /// Replaces <c>Lighting/&lt;name&gt;</c> with <c>&lt;name&gt;Downlight01..</c> on rule 3.18.5's grid, centered in the room's
        /// interior: as many 4 m columns and 2 m rows as fit with every light at least 0.6 m from each wall, south row first, west first.
        /// </summary>
        private static void Downlights(Transform lighting, string name, float x0, float x1, float z0, float z1, Material trim)
        {
            var old = lighting.Find(name);
            if (old != null)
            {
                Object.DestroyImmediate(old.gameObject);
            }

            var group = new GameObject(name).transform;
            group.SetParent(lighting, false);
            var y = Height - RecessDepth;
            var index = 1;
            foreach (var z in Line(z0, z1, RowSpacing))
            {
                foreach (var x in Line(x0, x1, ColumnSpacing))
                {
                    HouseLighting.Downlight(group, $"{name}Downlight{index++:00}", new Vector3(x, y, z), trim);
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
        /// King bed: a dark wood base, a mattress whose top is at 0.6 m, two pillows and a headboard 1.4 m high at local +z; the foot
        /// faces local -z. The hair lies on the mattress.
        /// </summary>
        private static GameObject KingBedPrefab(Material darkWood, Material fabric)
        {
            var width = MattressWidth + (2f * BedRail);
            var depth = MattressLength + HeadboardDepth;
            var mattressZ = (-depth / 2f) + (MattressLength / 2f);
            var baseHeight = MattressTop - MattressThickness;
            var headboardZ = (depth / 2f) - (HeadboardDepth / 2f);
            return Prefab("KingBed", FurnitureKind.KING_BED, new Vector3(width, HeadboardHeight, depth), new Vector3(0f, MattressTop, mattressZ), new Vector2(MattressWidth, MattressLength), root =>
            {
                PlaygroundBuilder.Part(PrimitiveType.Cube, "Base", root, new Vector3(0f, baseHeight / 2f, mattressZ), new Vector3(width, baseHeight, MattressLength), darkWood);
                PlaygroundBuilder.Part(PrimitiveType.Cube, "Mattress", root, new Vector3(0f, baseHeight + (MattressThickness / 2f), mattressZ), new Vector3(MattressWidth, MattressThickness, MattressLength), fabric);
                PlaygroundBuilder.Part(PrimitiveType.Cube, "Headboard", root, new Vector3(0f, HeadboardHeight / 2f, headboardZ), new Vector3(width, HeadboardHeight, HeadboardDepth), darkWood);
                var pillowZ = headboardZ - (HeadboardDepth / 2f) - (PillowDepth / 2f) - WallGap;
                var pillowX = MattressWidth / 4f;
                PlaygroundBuilder.Part(PrimitiveType.Cube, "PillowLeft", root, new Vector3(pillowX, MattressTop + (PillowHeight / 2f), pillowZ), new Vector3(PillowWidth, PillowHeight, PillowDepth), fabric);
                PlaygroundBuilder.Part(PrimitiveType.Cube, "PillowRight", root, new Vector3(-pillowX, MattressTop + (PillowHeight / 2f), pillowZ), new Vector3(PillowWidth, PillowHeight, PillowDepth), fabric);
            });
        }

        /// <summary>Nightstand: a body, a top and a drawer front on its local -z face; the hair lies on the top.</summary>
        private static GameObject NightstandPrefab(Material wood, Material darkWood) =>
            Prefab("Nightstand", FurnitureKind.NIGHTSTAND, new Vector3(NightstandWidth, NightstandHeight, NightstandDepth), new Vector3(0f, NightstandHeight, 0f), new Vector2(NightstandWidth, NightstandDepth), root =>
            {
                var bodyHeight = NightstandHeight - CaseTop;
                PlaygroundBuilder.Part(PrimitiveType.Cube, "Body", root, new Vector3(0f, bodyHeight / 2f, DrawerFrontDepth / 2f), new Vector3(NightstandWidth, bodyHeight, NightstandDepth - DrawerFrontDepth), wood);
                PlaygroundBuilder.Part(PrimitiveType.Cube, "Top", root, new Vector3(0f, NightstandHeight - (CaseTop / 2f), 0f), new Vector3(NightstandWidth, CaseTop, NightstandDepth), wood);
                var frontZ = (-NightstandDepth / 2f) + (DrawerFrontDepth / 2f);
                PlaygroundBuilder.Part(PrimitiveType.Cube, "Drawer", root, new Vector3(0f, bodyHeight * 0.7f, frontZ), new Vector3(NightstandWidth - 0.1f, bodyHeight * 0.35f, DrawerFrontDepth), darkWood);
            });

        /// <summary>Bedside lamp: a round base, a thin stem and a round shade; the hair lies on the shade. It holds no light. A cylinder primitive is 2 units tall at scale 1.</summary>
        private static GameObject BedsideLampPrefab(Material frame, Material shade)
        {
            var stemHeight = BedsideLampHeight - BedsideLampBaseHeight - BedsideLampShadeHeight;
            return Prefab("BedsideLamp", FurnitureKind.LAMP, new Vector3(BedsideLampSide, BedsideLampHeight, BedsideLampSide), new Vector3(0f, BedsideLampHeight, 0f), new Vector2(BedsideLampSide, BedsideLampSide), root =>
            {
                PlaygroundBuilder.Part(PrimitiveType.Cylinder, "Base", root, new Vector3(0f, BedsideLampBaseHeight / 2f, 0f), new Vector3(BedsideLampBaseSide, BedsideLampBaseHeight / 2f, BedsideLampBaseSide), frame);
                PlaygroundBuilder.Part(PrimitiveType.Cylinder, "Stem", root, new Vector3(0f, BedsideLampBaseHeight + (stemHeight / 2f), 0f), new Vector3(BedsideLampStemSide, stemHeight / 2f, BedsideLampStemSide), frame);
                PlaygroundBuilder.Part(PrimitiveType.Cylinder, "Shade", root, new Vector3(0f, BedsideLampHeight - (BedsideLampShadeHeight / 2f), 0f), new Vector3(BedsideLampSide, BedsideLampShadeHeight / 2f, BedsideLampSide), shade);
            });
        }

        /// <summary>Long dresser: a body, a top and three rows of two drawer fronts on its local -z face; local x runs along its length. The hair lies on the top.</summary>
        private static GameObject LongDresserPrefab(Material wood, Material darkWood) =>
            Prefab("LongDresser", FurnitureKind.LONG_DRESSER, new Vector3(DresserLength, DresserHeight, DresserDepth), new Vector3(0f, DresserHeight, 0f), new Vector2(DresserLength, DresserDepth), root =>
            {
                var bodyHeight = DresserHeight - CaseTop;
                PlaygroundBuilder.Part(PrimitiveType.Cube, "Body", root, new Vector3(0f, bodyHeight / 2f, DrawerFrontDepth / 2f), new Vector3(DresserLength, bodyHeight, DresserDepth - DrawerFrontDepth), wood);
                PlaygroundBuilder.Part(PrimitiveType.Cube, "Top", root, new Vector3(0f, DresserHeight - (CaseTop / 2f), 0f), new Vector3(DresserLength, CaseTop, DresserDepth), wood);
                var frontZ = (-DresserDepth / 2f) + (DrawerFrontDepth / 2f);
                var rowHeight = bodyHeight / DresserRows;
                var drawerSize = new Vector3((DresserLength / 2f) - 0.06f, rowHeight - 0.05f, DrawerFrontDepth);
                for (var row = 0; row < DresserRows; row++)
                {
                    var y = rowHeight * (row + 0.5f);
                    PlaygroundBuilder.Part(PrimitiveType.Cube, "Drawer", root, new Vector3(-DresserLength / 4f, y, frontZ), drawerSize, darkWood);
                    PlaygroundBuilder.Part(PrimitiveType.Cube, "Drawer", root, new Vector3(DresserLength / 4f, y, frontZ), drawerSize, darkWood);
                }
            });

        /// <summary>
        /// An upholstered seat <paramref name="length"/> wide: a seat block, a back at local +z and an arm at each end; its front faces
        /// local -z. The hair lies on the seat between the arms and in front of the back.
        /// </summary>
        private static GameObject SeatPrefab(string name, FurnitureKind kind, float length, Material fabric)
        {
            var upper = SeatBackHeight - SeatHeight;
            var backZ = (SeatDepth / 2f) - (SeatBackDepth / 2f);
            var armX = (length / 2f) - (SeatArmWidth / 2f);
            var hairZ = -SeatBackDepth / 2f;
            var hairSize = new Vector2(length - (2f * SeatArmWidth), SeatDepth - SeatBackDepth);
            return Prefab(name, kind, new Vector3(length, SeatBackHeight, SeatDepth), new Vector3(0f, SeatHeight, hairZ), hairSize, root =>
            {
                PlaygroundBuilder.Part(PrimitiveType.Cube, "Seat", root, new Vector3(0f, SeatHeight / 2f, 0f), new Vector3(length, SeatHeight, SeatDepth), fabric);
                PlaygroundBuilder.Part(PrimitiveType.Cube, "Back", root, new Vector3(0f, SeatHeight + (upper / 2f), backZ), new Vector3(length, upper, SeatBackDepth), fabric);

                // The front faces local -z, so a sitter's left hand is +x.
                PlaygroundBuilder.Part(PrimitiveType.Cube, "ArmLeft", root, new Vector3(armX, SeatArmY, 0f), new Vector3(SeatArmWidth, SeatArmHeight, SeatDepth), fabric);
                PlaygroundBuilder.Part(PrimitiveType.Cube, "ArmRight", root, new Vector3(-armX, SeatArmY, 0f), new Vector3(SeatArmWidth, SeatArmHeight, SeatDepth), fabric);
            });
        }

        /// <summary>Small round table: a round top on a pedestal and a round foot; the hair lies on the top. A cylinder primitive is 2 units tall at scale 1.</summary>
        private static GameObject SideTablePrefab(Material wood) =>
            Prefab("SideTable", FurnitureKind.SIDE_TABLE, new Vector3(SideTableSide, SideTableHeight, SideTableSide), new Vector3(0f, SideTableHeight, 0f), new Vector2(SideTableSide, SideTableSide), root =>
            {
                var pedestalHeight = SideTableHeight - SideTableTop - SideTableFoot;
                PlaygroundBuilder.Part(PrimitiveType.Cylinder, "Top", root, new Vector3(0f, SideTableHeight - (SideTableTop / 2f), 0f), new Vector3(SideTableSide, SideTableTop / 2f, SideTableSide), wood);
                PlaygroundBuilder.Part(PrimitiveType.Cylinder, "Pedestal", root, new Vector3(0f, SideTableFoot + (pedestalHeight / 2f), 0f), new Vector3(SideTablePedestal, pedestalHeight / 2f, SideTablePedestal), wood);
                PlaygroundBuilder.Part(PrimitiveType.Cylinder, "Foot", root, new Vector3(0f, SideTableFoot / 2f, 0f), new Vector3(SideTableFootSide, SideTableFoot / 2f, SideTableFootSide), wood);
            });

        /// <summary>
        /// Writes <c>Assets/Prefabs/House/&lt;name&gt;.prefab</c> as <c>PlaygroundBuilder.FurniturePrefab</c> writes the playground's: a
        /// static root on layer Environment with one BoxCollider from the floor up to <paramref name="colliderSize"/>,
        /// <c>FurnitureAuthoring</c>, and collider-less parts (docs/specs/14-furniture.md rule 3.1).
        /// </summary>
        private static GameObject Prefab(string name, FurnitureKind kind, Vector3 colliderSize, Vector3 topCenter, Vector2 topSize, System.Action<Transform> parts)
        {
            var root = new GameObject(name) { layer = PlaygroundBuilder.EnvironmentLayer };
            try
            {
                var box = root.AddComponent<BoxCollider>();
                box.center = new Vector3(0f, colliderSize.y / 2f, 0f);
                box.size = colliderSize;
                root.AddComponent<FurnitureAuthoring>().Configure(kind, name, topCenter, topSize);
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

        /// <summary>Places an instance of <paramref name="prefab"/> named <paramref name="name"/>, with its label overridden to the same text (docs/specs/14-furniture.md rule 3.1.3).</summary>
        private static void Place(GameObject prefab, string name, Transform root, Scene scene, Vector3 position, float yaw)
        {
            var piece = (GameObject)PrefabUtility.InstantiatePrefab(prefab, scene);
            piece.name = name;
            piece.transform.SetParent(root, false);
            piece.transform.SetPositionAndRotation(position, Quaternion.Euler(0f, yaw, 0f));
            var authoring = new SerializedObject(piece.GetComponent<FurnitureAuthoring>());
            authoring.FindProperty("label").stringValue = name;
            authoring.ApplyModifiedPropertiesWithoutUndo();
        }

        /// <summary>A new room transform under <paramref name="house"/> at the origin, so local positions are world positions.</summary>
        private static Transform Room(Transform house, string name)
        {
            var room = new GameObject(name).transform;
            room.SetParent(house, false);
            return room;
        }

        /// <summary>The scene's root named <paramref name="name"/>; throws when the house builder has not made it.</summary>
        private static GameObject Root(Scene scene, string name)
        {
            var root = scene.GetRootGameObjects().FirstOrDefault(go => go.name == name);
            if (root == null)
            {
                throw new System.InvalidOperationException($"The house has no root {name}; HouseBuilder.Rebuild builds it before the master suite.");
            }

            return root;
        }

        /// <summary>A box with a collider on layer <c>Environment</c> spanning the given local bounds; walls and ceilings cast shadows.</summary>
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

        /// <summary>A playground material from <c>Assets/Art/Placeholder</c>, loaded as it is; throws when it is missing.</summary>
        private static Material Placeholder(string name)
        {
            var path = $"{PlaygroundBuilder.ArtFolder}/{name}.mat";
            var material = AssetDatabase.LoadAssetAtPath<Material>(path);
            if (material == null)
            {
                throw new System.InvalidOperationException($"{path} is missing; rebuild the playground first.");
            }

            return material;
        }
    }
}
