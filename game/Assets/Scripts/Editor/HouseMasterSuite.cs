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
    /// closet under <c>House</c>, the bedroom's two floor-to-ceiling front windows and its <c>Curtains</c>, the bedroom's furniture,
    /// rug and pictures under the root <c>MasterFurniture</c>, and the three rooms' downlights under <c>Lighting</c>. The bath and closet
    /// interiors are built elsewhere. The door openings in the bedroom's east wall are left empty for the working doors of rule 3.20.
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

        // Rule 3.19.3: two 12 ft floor-to-ceiling windows from 0.15 m (above the baseboard) to 3.45 m (below the crown).
        private const float WindowSill = 0.15f;
        private const float WindowHead = 3.45f;
        private const float WindowHalfWidth = 1.8288f;
        private const float WindowWestX = 14.0f;
        private const float WindowEastX = 19.9f;
        private const int Mullions = 3;

        // Rule 3.4.4: the frame bars and the glass.
        private const float FrameBar = 0.06f;
        private const float FrameDepth = 0.1f;
        private const float GlassThickness = 0.02f;

        // Rule 3.19.3: the curtain rod at 3.5 m spanning the south wall, below the crown's lower edge at 3.5576 m.
        private const string CurtainsName = "Curtains";
        private const string CurtainFabricName = "CurtainFabric";
        private const int CurtainFabricRgb = 0xEFE6D8;
        private const float CurtainRodY = 3.5f;
        private const float CurtainRodDiameter = 0.035f;
        private const float FinialDiameter = 0.08f;
        private const float FinialInset = 0.06f;
        private const float BracketSide = 0.03f;
        private const float BracketHeight = 0.06f;
        private const float BracketInset = 0.3f;

        // Rule 3.19.3: each side's gathered stack, 1.4 m wide, from 0.02 m to the window head, its back and outer side 0.03 m off the
        // wall faces so it clears the 0.019 m baseboard (rule 3.9.2).
        private const float CurtainStackWidth = 1.75f;
        private const float CurtainSideGap = 0.03f;
        private const float CurtainWallGap = 0.03f;
        private const float CurtainBottom = 0.02f;
        private const int CurtainFolds = 7;
        private const float FoldWidth = 0.28f;
        private const float FoldDeep = 0.14f;
        private const float FoldShallow = 0.09f;
        private const float FoldSetback = 0.01f;
        private const float TieBackY = 1.0f;
        private const float TieBackHeight = 0.05f;
        private const float TieBackMargin = 0.01f;

        // Rule 3.18.5: downlights 0.02 m below the ceiling on a grid of 4 m along x by 2 m along z, at least 0.6 m from every wall.
        private const float RecessDepth = 0.02f;
        private const float ColumnSpacing = 4f;
        private const float RowSpacing = 2f;
        private const float WallClearance = 0.6f;

        /// <summary>The gap left between a piece's back and the wall it stands against.</summary>
        private const float WallGap = 0.01f;

        // Rule 3.19.4: the grand king bed, centered on x 16.9 against the north wall: a platform 2.4 by 2.5 m, the mattress top at
        // 0.7 m, a channel-tufted headboard 2.6 m wide and 1.9 m high.
        private const float BedX = 16.9f;
        private const float PlatformWidth = 2.4f;
        private const float PlatformLength = 2.5f;
        private const float PlatformTop = 0.4f;
        private const float PlinthHeight = 0.08f;
        private const float PlinthInset = 0.05f;
        private const float MattressWidth = 2.2f;
        private const float MattressLength = 2.35f;
        private const float MattressTop = 0.7f;
        private const float MattressHeadGap = 0.02f;
        private const float HeadboardWidth = 2.6f;
        private const float HeadboardHeight = 1.9f;
        private const float HeadboardDepth = 0.15f;
        private const float HeadboardBacking = 0.08f;
        private const float HeadboardBorder = 0.08f;
        private const int HeadboardChannels = 8;
        private const float ChannelGap = 0.02f;

        // The bedding: a duvet wrapping the mattress with a turned-down cuff, a throw across the foot, and three rows of pillows.
        private const float DuvetOverhang = 0.04f;
        private const float DuvetThickness = 0.03f;
        private const float DuvetDrop = 0.25f;
        private const float DuvetLength = 1.7f;
        private const float CuffLength = 0.3f;
        private const float CuffThickness = 0.03f;
        private const float ThrowOverhang = 0.08f;
        private const float ThrowLength = 0.55f;
        private const float ThrowThickness = 0.025f;

        // The bench at the bed's foot.
        private const float BenchWidth = 1.8f;
        private const float BenchHeight = 0.5f;
        private const float BenchDepth = 0.5f;
        private const float BenchCushion = 0.1f;
        private const float BenchLeg = 0.05f;
        private const float BenchGap = 0.15f;

        // The nightstands and the large lamps on them.
        private const float NightstandWidth = 0.8f;
        private const float NightstandHeight = 0.65f;
        private const float NightstandDepth = 0.5f;
        private const float NightstandGap = 0.1f;
        private const float DrawerFrontDepth = 0.02f;
        private const float LampShadeSide = 0.5f;
        private const float LampHeight = 0.85f;
        private const float LampBaseSide = 0.26f;
        private const float LampBaseHeight = 0.04f;
        private const float LampBodySide = 0.22f;
        private const float LampBodyTop = 0.4f;
        private const float LampStemSide = 0.03f;
        private const float LampShadeHeight = 0.4f;

        // Rule 3.19.4: the long dressers, 2.2 by 1.0 by 0.55 m, three rows of three drawers, clear of the doorways.
        private const float DresserLength = 2.2f;
        private const float DresserHeight = 1.0f;
        private const float DresserDepth = 0.55f;
        private const int DresserRows = 3;
        private const int DresserColumns = 3;
        private const float DresserWestZ = -6.8f;
        private const float DresserEastZ = -4.8f;

        // Rule 3.19.4: the seating area, offset east of the bed to x 19.5 and facing the windows: a sofa 2.4 m wide behind a 1.2 m
        // round table, an armchair 1.0 m wide set 1.5 m out from the table's edge on each side, turned in toward it.
        private const float SeatingX = 19.5f;
        private const float SofaLength = 2.4f;
        private const int SofaCushions = 3;
        private const float ArmchairLength = 1.0f;
        private const float SeatDepth = 0.95f;
        private const float SeatBase = 0.3f;
        private const float SeatHeight = 0.45f;
        private const float SeatBackHeight = 0.9f;
        private const float SeatBackFrame = 0.12f;
        private const float SeatBackCushion = 0.12f;
        private const float SeatArmWidth = 0.2f;
        private const float SeatArmHeight = 0.65f;
        private const float SofaZ = -6.85f;
        private const float SofaTableGap = 0.35f;
        private const float TableDiameter = 1.2f;
        private const float TableHeight = 0.5f;
        private const float TableTop = 0.05f;
        private const float TablePedestal = 0.25f;
        private const float TableFoot = 0.04f;
        private const float TableFootSide = 0.6f;
        private const float ArmchairSetOut = 1.5f;
        private const float ArmchairTurn = 15f;

        // Rule 3.19.4: the rug under the seating, 3.6 by 3.0 m, clear of the south wall.
        private const float RugWidth = 3.6f;
        private const float RugLength = 3.0f;
        private const float RugThickness = 0.015f;
        private const float RugZ = -7.62f;

        // Rule 3.19.4: BedArt, a canvas 2.2 by 1.1 m centered over the headboard, its bottom 0.2 m above the headboard's top.
        private const float BedArtWidth = 2.2f;
        private const float BedArtHeight = 1.1f;
        private const float BedArtGap = 0.2f;

        // Board sizes shared by the case pieces.
        private const float CaseTop = 0.04f;

        /// <summary>Every prefab's front faces local -z, so yaw 0 faces it south.</summary>
        private const float FacingSouth = 0f;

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

        /// <summary>The prefabs of the bedroom's first seating area, which the sofa and the round table replaced.</summary>
        [Unity.Scripting.LifecycleManagement.NoAutoStaticsCleanup]
        private static readonly string[] StalePrefabs = { "Loveseat", "SideTable" };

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
            var bedroom = Room(house.transform, BedroomName);
            BuildBedroom(bedroom, grid, wall);
            BuildCurtains(bedroom, CurtainFabric(), Placeholder("DarkWood"), Placeholder("Canvas"));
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
        /// Rule 3.19.3: <c>Curtains</c> under the bedroom, every part collider-less and casting shadows: a rod at 3.5 m spanning the
        /// south wall between two finials on three brackets, and at each side wall a gathered stack of seven folds 1.4 m wide from
        /// 0.02 m to the window head, alternately deep and set back, held by a tie-back proud of its front, so each covers only its window's outer edge.
        /// </summary>
        private static void BuildCurtains(Transform room, Material fabric, Material rod, Material tie)
        {
            var root = new GameObject(CurtainsName) { layer = PlaygroundBuilder.EnvironmentLayer };
            root.transform.SetParent(room, false);
            var curtains = root.transform;

            var back = BedSouthZ + CurtainWallGap;
            var rodZ = back + (FoldDeep / 2f);
            var rodWest = BedWestX + FinialInset;
            var rodEast = BedEastX - FinialInset;

            // A cylinder primitive is 2 units tall along local y; turned 90 degrees about z it runs along x.
            var bar = Cast(PlaygroundBuilder.Part(
                PrimitiveType.Cylinder, "Rod", curtains, new Vector3((rodWest + rodEast) / 2f, CurtainRodY, rodZ),
                new Vector3(CurtainRodDiameter, (rodEast - rodWest) / 2f, CurtainRodDiameter), rod));
            bar.transform.localRotation = Quaternion.Euler(0f, 0f, 90f);
            Cast(PlaygroundBuilder.Part(PrimitiveType.Sphere, "FinialWest", curtains, new Vector3(rodWest, CurtainRodY, rodZ), Vector3.one * FinialDiameter, rod));
            Cast(PlaygroundBuilder.Part(PrimitiveType.Sphere, "FinialEast", curtains, new Vector3(rodEast, CurtainRodY, rodZ), Vector3.one * FinialDiameter, rod));

            var bracketDepth = rodZ - BedSouthZ;
            var brackets = new[] { BedWestX + BracketInset, (BedWestX + BedEastX) / 2f, BedEastX - BracketInset };
            for (var i = 0; i < brackets.Length; i++)
            {
                Cast(PlaygroundBuilder.Part(
                    PrimitiveType.Cube, $"Bracket{i + 1}", curtains, new Vector3(brackets[i], CurtainRodY, BedSouthZ + (bracketDepth / 2f)),
                    new Vector3(BracketSide, BracketHeight, bracketDepth), rod));
            }

            CurtainStack(curtains, "CurtainWest", BedWestX + CurtainSideGap, back, fabric, tie);
            CurtainStack(curtains, "CurtainEast", BedEastX - CurtainSideGap - CurtainStackWidth, back, fabric, tie);
        }

        /// <summary>
        /// One gathered curtain stack from <paramref name="x0"/> 1.4 m east, its back at <paramref name="back"/>: <c>Fold1</c> to
        /// <c>Fold7</c>, overlapping slim boxes in <c>CurtainFabric.mat</c>, the odd ones deep and the even ones set back and a hair
        /// shorter so their faces never coincide, and a <c>TieBack</c> band around the stack at 1.0 m.
        /// </summary>
        private static void CurtainStack(Transform parent, string name, float x0, float back, Material fabric, Material tie)
        {
            var stack = new GameObject(name) { layer = PlaygroundBuilder.EnvironmentLayer };
            stack.transform.SetParent(parent, false);
            var pitch = (CurtainStackWidth - FoldWidth) / (CurtainFolds - 1);
            for (var i = 0; i < CurtainFolds; i++)
            {
                var deep = i % 2 == 0;
                var depth = deep ? FoldDeep : FoldShallow;
                var foldBack = deep ? back : back + FoldSetback;
                var top = deep ? WindowHead : WindowHead - FoldSetback;
                Cast(PlaygroundBuilder.Part(
                    PrimitiveType.Cube, $"Fold{i + 1}", stack.transform,
                    new Vector3(x0 + (FoldWidth / 2f) + (i * pitch), (CurtainBottom + top) / 2f, foldBack + (depth / 2f)),
                    new Vector3(FoldWidth, top - CurtainBottom, depth), fabric));
            }

            Cast(PlaygroundBuilder.Part(
                PrimitiveType.Cube, "TieBack", stack.transform, new Vector3(x0 + (CurtainStackWidth / 2f), TieBackY, back + (FoldDeep / 2f) + TieBackMargin),
                new Vector3(CurtainStackWidth, TieBackHeight, FoldDeep + (2f * TieBackMargin)), tie));
        }

        /// <summary><c>Assets/Art/Placeholder/CurtainFabric.mat</c>, loaded as it is, or created in a warm off-white when it is missing.</summary>
        private static Material CurtainFabric()
        {
            var existing = AssetDatabase.LoadAssetAtPath<Material>($"{PlaygroundBuilder.ArtFolder}/{CurtainFabricName}.mat");
            return existing != null ? existing : PlaygroundBuilder.LitMaterial(CurtainFabricName, PlaygroundBuilder.Hex(CurtainFabricRgb));
        }

        /// <summary>Rule 3.14.1 and rule 3.19.3: the part casts shadows.</summary>
        private static Renderer Cast(Renderer renderer)
        {
            renderer.shadowCastingMode = ShadowCastingMode.On;
            return renderer;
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
        /// plane at <paramref name="z"/>, as <c>HouseSouthWall</c>'s (rule 3.4.4): a glass pane with no collider or shadow, the solid
        /// <c>Opening</c> stop, and a frame of sill, head, two jambs and three mullions casting shadows with no collider.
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

        /// <summary>
        /// Rule 3.19.4: replaces the root <c>MasterFurniture</c> with the bedroom's pieces, rug and pictures, rewriting the prefabs
        /// first and deleting the prefabs of the earlier seating area.
        /// </summary>
        private static void BuildFurniture(Scene scene)
        {
            foreach (var old in scene.GetRootGameObjects().Where(go => go.name == FurnitureRootName))
            {
                Object.DestroyImmediate(old);
            }

            foreach (var stale in StalePrefabs)
            {
                var path = $"{PrefabFolder}/{stale}.prefab";
                if (AssetDatabase.LoadAssetAtPath<GameObject>(path) != null)
                {
                    AssetDatabase.DeleteAsset(path);
                }
            }

            var wood = Placeholder("Wood");
            var darkWood = Placeholder("DarkWood");
            var fabric = Placeholder("Fabric");
            var frame = Placeholder("Frame");
            var shade = Placeholder("LampShade");
            var canvas = Placeholder("Canvas");
            var carpet = Placeholder("Carpet");
            var linen = CurtainFabric();

            var bed = KingBedPrefab(darkWood, fabric, linen, shade, canvas);
            var bench = BenchPrefab(darkWood, fabric);
            var nightstand = NightstandPrefab(wood, darkWood);
            var lamp = BedsideLampPrefab(frame, shade);
            var dresser = LongDresserPrefab(wood, darkWood);
            var sofa = SeatPrefab("MasterSofa", FurnitureKind.COUCH, SofaLength, SofaCushions, fabric);
            var armchair = SeatPrefab("Armchair", FurnitureKind.ARMCHAIR, ArmchairLength, 1, fabric);
            var table = RoundTablePrefab(wood, darkWood);

            var root = new GameObject(FurnitureRootName) { layer = PlaygroundBuilder.EnvironmentLayer };
            SceneManager.MoveGameObjectToScene(root, scene);
            var parent = root.transform;

            // The bed's headboard stands against the north wall; its foot faces south (yaw 0 faces the local -z front south).
            var bedDepth = PlatformLength + HeadboardDepth;
            var bedNorth = BedNorthZ - WallGap;
            Place(bed, "KingBed", parent, scene, new Vector3(BedX, 0f, bedNorth - (bedDepth / 2f)), FacingSouth);
            Place(bench, "BedBench", parent, scene, new Vector3(BedX, 0f, bedNorth - bedDepth - BenchGap - (BenchDepth / 2f)), FacingSouth);

            var standOffset = (HeadboardWidth / 2f) + NightstandGap + (NightstandWidth / 2f);
            var standZ = bedNorth - (NightstandDepth / 2f);
            foreach (var (side, sign) in new[] { ("West", -1f), ("East", 1f) })
            {
                var x = BedX + (sign * standOffset);
                Place(nightstand, $"Nightstand{side}", parent, scene, new Vector3(x, 0f, standZ), FacingSouth);
                Place(lamp, $"BedsideLamp{side}", parent, scene, new Vector3(x, NightstandHeight, standZ), FacingSouth);
            }

            // The dressers' backs stand against the west and east walls, clear of the doorways (rule 3.11.1 at z -3.91; rule 3.19.7).
            var dresserInset = WallGap + (DresserDepth / 2f);
            Place(dresser, "DresserWest", parent, scene, new Vector3(BedWestX + dresserInset, 0f, DresserWestZ), FacingEast);
            Place(dresser, "DresserEast", parent, scene, new Vector3(BedEastX - dresserInset, 0f, DresserEastZ), FacingWest);

            // The seating area east of the bed, facing the windows: the sofa behind the round table, the armchairs either side of
            // the table turned in toward it, all on the rug.
            var tableZ = SofaZ - (SeatDepth / 2f) - SofaTableGap - (TableDiameter / 2f);
            var chairOffset = (TableDiameter / 2f) + ArmchairSetOut;
            Place(sofa, "Sofa", parent, scene, new Vector3(SeatingX, 0f, SofaZ), FacingSouth);
            Place(table, "SeatingTable", parent, scene, new Vector3(SeatingX, 0f, tableZ), FacingSouth);
            Place(armchair, "ArmchairWest", parent, scene, new Vector3(SeatingX - chairOffset, 0f, tableZ), FacingSouth - ArmchairTurn);
            Place(armchair, "ArmchairEast", parent, scene, new Vector3(SeatingX + chairOffset, 0f, tableZ), FacingSouth + ArmchairTurn);
            Rug(parent, carpet);

            HouseDecor.Framed(
                parent, "BedArt", DecorKind.PICTURE, BedroomRoom,
                new Vector3(BedX, HeadboardHeight + BedArtGap + (BedArtHeight / 2f), BedNorthZ), Vector3.back,
                BedArtWidth, BedArtHeight, HouseDecor.PictureDepth, HouseDecor.PictureBorder, canvas, frame);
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

        /// <summary>Rule 3.19.4: <c>MasterRug</c>, a collider-less 3.6 by 3.0 m carpet under the seating area holding <c>DecorAuthoring</c> kind CARPET.</summary>
        private static void Rug(Transform parent, Material carpet)
        {
            var rug = new GameObject("MasterRug") { layer = PlaygroundBuilder.EnvironmentLayer };
            rug.transform.SetParent(parent, false);
            rug.transform.localPosition = new Vector3(SeatingX, 0f, RugZ);
            rug.AddComponent<DecorAuthoring>().Configure(DecorKind.CARPET, BedroomRoom);
            Cast(PlaygroundBuilder.Part(PrimitiveType.Cube, "Rug", rug.transform, new Vector3(0f, RugThickness / 2f, 0f), new Vector3(RugWidth, RugThickness, RugLength), carpet));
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
        /// Grand king bed, its foot toward local -z: a dark wood plinth under an upholstered platform 2.4 by 2.5 m, a mattress whose top
        /// is at 0.7 m, a headboard 2.6 m wide and 1.9 m high at local +z of eight upholstered channels on a dark wood backing, and
        /// layered bedding: a duvet wrapping the mattress with a turned-down cuff, a throw across the foot, two leaning euro shams,
        /// two sleeping pillows and a lumbar cushion. The hair lies on the mattress.
        /// </summary>
        private static GameObject KingBedPrefab(Material darkWood, Material fabric, Material linen, Material cream, Material accent)
        {
            var depth = PlatformLength + HeadboardDepth;
            var headFront = (depth / 2f) - HeadboardDepth;
            var platformZ = headFront - (PlatformLength / 2f);
            var mattressHead = headFront - MattressHeadGap;
            var mattressZ = mattressHead - (MattressLength / 2f);
            var mattressFoot = mattressHead - MattressLength;
            return Prefab("KingBed", FurnitureKind.KING_BED, new Vector3(HeadboardWidth, HeadboardHeight, depth), new Vector3(0f, MattressTop, mattressZ), new Vector2(MattressWidth, MattressLength), root =>
            {
                PlaygroundBuilder.Part(PrimitiveType.Cube, "Plinth", root, new Vector3(0f, PlinthHeight / 2f, platformZ), new Vector3(PlatformWidth - (2f * PlinthInset), PlinthHeight, PlatformLength - (2f * PlinthInset)), darkWood);
                var platformHeight = PlatformTop - PlinthHeight;
                PlaygroundBuilder.Part(PrimitiveType.Cube, "Platform", root, new Vector3(0f, PlinthHeight + (platformHeight / 2f), platformZ), new Vector3(PlatformWidth, platformHeight, PlatformLength), fabric);
                var mattressThickness = MattressTop - PlatformTop;
                PlaygroundBuilder.Part(PrimitiveType.Cube, "Mattress", root, new Vector3(0f, PlatformTop + (mattressThickness / 2f), mattressZ), new Vector3(MattressWidth, mattressThickness, MattressLength), linen);

                // The headboard: a dark wood backing the full 2.6 by 1.9 m, its channels proud of it from the platform to its border.
                var backingZ = (depth / 2f) - (HeadboardBacking / 2f);
                PlaygroundBuilder.Part(PrimitiveType.Cube, "Headboard", root, new Vector3(0f, HeadboardHeight / 2f, backingZ), new Vector3(HeadboardWidth, HeadboardHeight, HeadboardBacking), darkWood);
                var channelDepth = HeadboardDepth - HeadboardBacking;
                var channelTop = HeadboardHeight - HeadboardBorder;
                var channelWidth = (HeadboardWidth - (2f * HeadboardBorder) - ((HeadboardChannels - 1) * ChannelGap)) / HeadboardChannels;
                for (var i = 0; i < HeadboardChannels; i++)
                {
                    var x = (-HeadboardWidth / 2f) + HeadboardBorder + (channelWidth / 2f) + (i * (channelWidth + ChannelGap));
                    PlaygroundBuilder.Part(
                        PrimitiveType.Cube, $"Channel{i + 1}", root, new Vector3(x, (PlatformTop + channelTop) / 2f, headFront + (channelDepth / 2f)),
                        new Vector3(channelWidth, channelTop - PlatformTop, channelDepth), fabric);
                }

                // The duvet wraps the mattress's sides and foot from just below its top; its head end turns down in a cuff.
                var duvetTop = MattressTop + DuvetThickness;
                var duvetWidth = MattressWidth + (2f * DuvetOverhang);
                var duvetFoot = mattressFoot - DuvetOverhang;
                var duvetHead = duvetFoot + DuvetLength;
                PlaygroundBuilder.Part(PrimitiveType.Cube, "Duvet", root, new Vector3(0f, duvetTop - (DuvetDrop / 2f), (duvetFoot + duvetHead) / 2f), new Vector3(duvetWidth, DuvetDrop, DuvetLength), cream);
                PlaygroundBuilder.Part(PrimitiveType.Cube, "DuvetCuff", root, new Vector3(0f, duvetTop + (CuffThickness / 2f), duvetHead - (CuffLength / 2f)), new Vector3(duvetWidth, CuffThickness, CuffLength), linen);
                var throwTop = duvetTop + ThrowThickness;
                var throwFoot = duvetFoot - (ThrowOverhang / 2f);
                PlaygroundBuilder.Part(
                    PrimitiveType.Cube, "Throw", root, new Vector3(0f, throwTop - (DuvetDrop / 2f), throwFoot + (ThrowLength / 2f)),
                    new Vector3(MattressWidth + (2f * ThrowOverhang), DuvetDrop, ThrowLength), fabric);

                // Pillows: euro shams leaning on the headboard, sleeping pillows leaning on them, a lumbar cushion in front.
                Pillow(root, "EuroShamWest", new Vector3(-0.55f, MattressTop + 0.32f, headFront - 0.16f), new Vector3(0.75f, 0.65f, 0.2f), 12f, fabric);
                Pillow(root, "EuroShamEast", new Vector3(0.55f, MattressTop + 0.32f, headFront - 0.16f), new Vector3(0.75f, 0.65f, 0.2f), 12f, fabric);
                Pillow(root, "PillowWest", new Vector3(-0.52f, MattressTop + 0.2f, headFront - 0.38f), new Vector3(0.9f, 0.5f, 0.16f), 25f, linen);
                Pillow(root, "PillowEast", new Vector3(0.52f, MattressTop + 0.2f, headFront - 0.38f), new Vector3(0.9f, 0.5f, 0.16f), 25f, linen);
                Pillow(root, "Lumbar", new Vector3(0f, MattressTop + 0.14f, headFront - 0.58f), new Vector3(0.9f, 0.3f, 0.14f), 18f, accent);
            });
        }

        /// <summary>A pillow box at <paramref name="center"/>, its top tilted <paramref name="lean"/> degrees back toward the headboard at local +z.</summary>
        private static void Pillow(Transform root, string name, Vector3 center, Vector3 size, float lean, Material material) =>
            PlaygroundBuilder.Part(PrimitiveType.Cube, name, root, center, size, material).transform.localRotation = Quaternion.Euler(lean, 0f, 0f);

        /// <summary>Bed bench: four dark wood legs, an apron and an upholstered cushion 1.8 by 0.5 m at 0.5 m; the hair lies on the cushion.</summary>
        private static GameObject BenchPrefab(Material darkWood, Material fabric) =>
            Prefab("BedBench", FurnitureKind.BENCH, new Vector3(BenchWidth, BenchHeight, BenchDepth), new Vector3(0f, BenchHeight, 0f), new Vector2(BenchWidth, BenchDepth), root =>
            {
                var frameTop = BenchHeight - BenchCushion;
                PlaygroundBuilder.Legs(root, (BenchWidth - BenchLeg) / 2f, (BenchDepth - BenchLeg) / 2f, new Vector3(BenchLeg, frameTop, BenchLeg), darkWood);
                PlaygroundBuilder.Part(PrimitiveType.Cube, "Apron", root, new Vector3(0f, frameTop - (CaseTop / 2f), 0f), new Vector3(BenchWidth, CaseTop, BenchDepth), darkWood);
                PlaygroundBuilder.Part(PrimitiveType.Cube, "Cushion", root, new Vector3(0f, frameTop + (BenchCushion / 2f), 0f), new Vector3(BenchWidth, BenchCushion, BenchDepth), fabric);
            });

        /// <summary>Nightstand: a body, a top and two drawer fronts on its local -z face; the hair lies on the top.</summary>
        private static GameObject NightstandPrefab(Material wood, Material darkWood) =>
            Prefab("Nightstand", FurnitureKind.NIGHTSTAND, new Vector3(NightstandWidth, NightstandHeight, NightstandDepth), new Vector3(0f, NightstandHeight, 0f), new Vector2(NightstandWidth, NightstandDepth), root =>
            {
                var bodyHeight = NightstandHeight - CaseTop;
                PlaygroundBuilder.Part(PrimitiveType.Cube, "Body", root, new Vector3(0f, bodyHeight / 2f, DrawerFrontDepth / 2f), new Vector3(NightstandWidth, bodyHeight, NightstandDepth - DrawerFrontDepth), wood);
                PlaygroundBuilder.Part(PrimitiveType.Cube, "Top", root, new Vector3(0f, NightstandHeight - (CaseTop / 2f), 0f), new Vector3(NightstandWidth, CaseTop, NightstandDepth), wood);
                var frontZ = (-NightstandDepth / 2f) + (DrawerFrontDepth / 2f);
                var drawerSize = new Vector3(NightstandWidth - 0.08f, (bodyHeight / 2f) - 0.05f, DrawerFrontDepth);
                PlaygroundBuilder.Part(PrimitiveType.Cube, "DrawerUpper", root, new Vector3(0f, bodyHeight * 0.75f, frontZ), drawerSize, darkWood);
                PlaygroundBuilder.Part(PrimitiveType.Cube, "DrawerLower", root, new Vector3(0f, bodyHeight * 0.25f, frontZ), drawerSize, darkWood);
            });

        /// <summary>
        /// Large bedside lamp: a round base, a ceramic body, a thin neck and a round shade 0.5 m across; the hair lies on the shade. It
        /// holds no light. A cylinder primitive is 2 units tall at scale 1.
        /// </summary>
        private static GameObject BedsideLampPrefab(Material frame, Material shade)
        {
            var shadeBottom = LampHeight - LampShadeHeight;
            var bodyHeight = LampBodyTop - LampBaseHeight;
            var neckHeight = shadeBottom - LampBodyTop;
            return Prefab("BedsideLamp", FurnitureKind.LAMP, new Vector3(LampShadeSide, LampHeight, LampShadeSide), new Vector3(0f, LampHeight, 0f), new Vector2(LampShadeSide, LampShadeSide), root =>
            {
                PlaygroundBuilder.Part(PrimitiveType.Cylinder, "Base", root, new Vector3(0f, LampBaseHeight / 2f, 0f), new Vector3(LampBaseSide, LampBaseHeight / 2f, LampBaseSide), frame);
                PlaygroundBuilder.Part(PrimitiveType.Cylinder, "Body", root, new Vector3(0f, LampBaseHeight + (bodyHeight / 2f), 0f), new Vector3(LampBodySide, bodyHeight / 2f, LampBodySide), frame);
                PlaygroundBuilder.Part(PrimitiveType.Cylinder, "Neck", root, new Vector3(0f, LampBodyTop + (neckHeight / 2f), 0f), new Vector3(LampStemSide, neckHeight / 2f, LampStemSide), frame);
                PlaygroundBuilder.Part(PrimitiveType.Cylinder, "Shade", root, new Vector3(0f, shadeBottom + (LampShadeHeight / 2f), 0f), new Vector3(LampShadeSide, LampShadeHeight / 2f, LampShadeSide), shade);
            });
        }

        /// <summary>Long dresser: a body, a top and three rows of three drawer fronts on its local -z face; local x runs along its length. The hair lies on the top.</summary>
        private static GameObject LongDresserPrefab(Material wood, Material darkWood) =>
            Prefab("LongDresser", FurnitureKind.LONG_DRESSER, new Vector3(DresserLength, DresserHeight, DresserDepth), new Vector3(0f, DresserHeight, 0f), new Vector2(DresserLength, DresserDepth), root =>
            {
                var bodyHeight = DresserHeight - CaseTop;
                PlaygroundBuilder.Part(PrimitiveType.Cube, "Body", root, new Vector3(0f, bodyHeight / 2f, DrawerFrontDepth / 2f), new Vector3(DresserLength, bodyHeight, DresserDepth - DrawerFrontDepth), wood);
                PlaygroundBuilder.Part(PrimitiveType.Cube, "Top", root, new Vector3(0f, DresserHeight - (CaseTop / 2f), 0f), new Vector3(DresserLength, CaseTop, DresserDepth), wood);
                var frontZ = (-DresserDepth / 2f) + (DrawerFrontDepth / 2f);
                var rowHeight = bodyHeight / DresserRows;
                var columnWidth = DresserLength / DresserColumns;
                var drawerSize = new Vector3(columnWidth - 0.06f, rowHeight - 0.05f, DrawerFrontDepth);
                for (var row = 0; row < DresserRows; row++)
                {
                    for (var column = 0; column < DresserColumns; column++)
                    {
                        var x = (-DresserLength / 2f) + (columnWidth * (column + 0.5f));
                        PlaygroundBuilder.Part(PrimitiveType.Cube, "Drawer", root, new Vector3(x, rowHeight * (row + 0.5f), frontZ), drawerSize, darkWood);
                    }
                }
            });

        /// <summary>
        /// An upholstered seat <paramref name="length"/> wide, its front toward local -z: a base, a back frame at local +z with
        /// <paramref name="cushions"/> back cushions, as many seat cushions, and a track arm from the floor at each end. The hair lies
        /// on the seat cushions.
        /// </summary>
        private static GameObject SeatPrefab(string name, FurnitureKind kind, float length, int cushions, Material fabric)
        {
            var inner = length - (2f * SeatArmWidth);
            var cushionWidth = inner / cushions;
            var backZ = (SeatDepth / 2f) - (SeatBackFrame / 2f);
            var backCushionZ = (SeatDepth / 2f) - SeatBackFrame - (SeatBackCushion / 2f);
            var seatDepth = SeatDepth - SeatBackFrame - SeatBackCushion;
            var seatZ = (-SeatDepth / 2f) + (seatDepth / 2f);
            var armX = (length / 2f) - (SeatArmWidth / 2f);
            return Prefab(name, kind, new Vector3(length, SeatBackHeight, SeatDepth), new Vector3(0f, SeatHeight, seatZ), new Vector2(inner, seatDepth), root =>
            {
                PlaygroundBuilder.Part(PrimitiveType.Cube, "Base", root, new Vector3(0f, SeatBase / 2f, 0f), new Vector3(length, SeatBase, SeatDepth), fabric);
                var backHeight = SeatBackHeight - SeatBase;
                PlaygroundBuilder.Part(PrimitiveType.Cube, "Back", root, new Vector3(0f, SeatBase + (backHeight / 2f), backZ), new Vector3(length, backHeight, SeatBackFrame), fabric);
                var cushionHeight = SeatHeight - SeatBase;
                var backCushionHeight = SeatBackHeight - SeatHeight - 0.05f;
                for (var i = 0; i < cushions; i++)
                {
                    var x = (-inner / 2f) + (cushionWidth * (i + 0.5f));
                    var size = cushionWidth - 0.01f;
                    PlaygroundBuilder.Part(PrimitiveType.Cube, $"SeatCushion{i + 1}", root, new Vector3(x, SeatBase + (cushionHeight / 2f), seatZ), new Vector3(size, cushionHeight, seatDepth), fabric);
                    PlaygroundBuilder.Part(PrimitiveType.Cube, $"BackCushion{i + 1}", root, new Vector3(x, SeatHeight + (backCushionHeight / 2f), backCushionZ), new Vector3(size, backCushionHeight, SeatBackCushion), fabric);
                }

                // The front faces local -z, so a sitter's left hand is +x.
                PlaygroundBuilder.Part(PrimitiveType.Cube, "ArmLeft", root, new Vector3(armX, SeatArmHeight / 2f, 0f), new Vector3(SeatArmWidth, SeatArmHeight, SeatDepth), fabric);
                PlaygroundBuilder.Part(PrimitiveType.Cube, "ArmRight", root, new Vector3(-armX, SeatArmHeight / 2f, 0f), new Vector3(SeatArmWidth, SeatArmHeight, SeatDepth), fabric);
            });
        }

        /// <summary>Round table 1.2 m across: a round wood top on a dark wood pedestal and a round foot; the hair lies on the top. A cylinder primitive is 2 units tall at scale 1.</summary>
        private static GameObject RoundTablePrefab(Material wood, Material darkWood) =>
            Prefab("MasterRoundTable", FurnitureKind.ROUND_TABLE, new Vector3(TableDiameter, TableHeight, TableDiameter), new Vector3(0f, TableHeight, 0f), new Vector2(TableDiameter, TableDiameter), root =>
            {
                var pedestalHeight = TableHeight - TableTop - TableFoot;
                PlaygroundBuilder.Part(PrimitiveType.Cylinder, "Top", root, new Vector3(0f, TableHeight - (TableTop / 2f), 0f), new Vector3(TableDiameter, TableTop / 2f, TableDiameter), wood);
                PlaygroundBuilder.Part(PrimitiveType.Cylinder, "Pedestal", root, new Vector3(0f, TableFoot + (pedestalHeight / 2f), 0f), new Vector3(TablePedestal, pedestalHeight / 2f, TablePedestal), darkWood);
                PlaygroundBuilder.Part(PrimitiveType.Cylinder, "Foot", root, new Vector3(0f, TableFoot / 2f, 0f), new Vector3(TableFootSide, TableFoot / 2f, TableFootSide), darkWood);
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
