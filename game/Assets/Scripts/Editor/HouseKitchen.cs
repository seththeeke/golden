using System.Collections.Generic;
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
    /// Builds the kitchen west of the Great Room (docs/specs/23-house-graybox.md rule 3.18): its shell under <c>House/Kitchen</c> with
    /// the three floor-to-ceiling front windows and the empty opening to the garage, its furniture, dressing, chandelier and pictures under
    /// the root <c>KitchenFurniture</c> from prefabs in <c>Assets/Prefabs/House</c>, and its recessed lights under <c>Lighting/Kitchen</c>.
    /// </summary>
    /// <remarks>Runs after the house shell, the Great Room's furniture and <see cref="HouseLighting.Build"/>.</remarks>
    internal static class HouseKitchen
    {
        /// <summary>The kitchen's room id (rule 3.18.1).</summary>
        internal const string Room = "house-kitchen";

        /// <summary>The root that holds every kitchen piece (rule 3.18.4).</summary>
        internal const string FurnitureRootName = "KitchenFurniture";

        private const string HouseName = "House";
        private const string ShellName = "Kitchen";
        private const string LightingGroupName = "Kitchen";
        private const string PrefabFolder = "Assets/Prefabs/House";
        private const string StoolPath = PlaygroundBuilder.FurniturePrefabFolder + "/Stool.prefab";
        private const string DiningChairPath = PlaygroundBuilder.FurniturePrefabFolder + "/DiningChair.prefab";
        private const string SteelName = "Steel";
        private const int SteelColor = 0xC4C8CC;

        private const float Wall = 0.2f;

        // Rule 3.18.1: the interior bounds and the 12 ft ceiling.
        private const float West = -30.48f;
        private const float East = -10.868f;
        private const float South = -9.144f;
        private const float North = -0.6096f;
        private const float Height = 3.6576f;

        // Rule 3.18.2: three floor-to-ceiling windows 12 ft wide from 0.15 to 3.45 m, framed like the Great Room's (rule 3.4.4).
        private const float WindowHalfWidth = 1.8288f;
        private const float WindowSill = 0.15f;
        private const float WindowHead = 3.45f;
        private const float TransomHeight = 2.6f;
        private const int Mullions = 3;
        private const float FrameBar = 0.06f;
        private const float FrameDepth = 0.1f;
        private const float GlassThickness = 0.02f;

        // Rules 3.18.3 and 3.23.5: the opening of the working door house-door-garage, with casings 0.02 m proud of both faces (rule 3.11.2).
        private const float GarageZ = -6.0f;
        private const float CasingDepth = 0.02f;

        // Rule 3.18.4.1: the base run, 38 in high with a 0.05 m stone counter, 28 in deep with a 0.05 m overhang.
        private const float BaseHeight = 0.9652f;
        private const float BaseDepth = 0.7112f;
        private const float CounterThickness = 0.05f;
        private const float CounterOverhang = 0.05f;
        private const float BodyHeight = BaseHeight - CounterThickness;
        private const float RunZ = North - (BaseDepth / 2f);

        // Rule 3.18.4.1: the upper cabinets, 0.4 m deep from 1.5 to 3.45 m in two tiers, the upper tier glass-fronted.
        private const float UpperBottom = 1.5f;
        private const float TierSplit = 2.75f;
        private const float UpperTop = 3.45f;
        private const float UpperDepth = 0.4f;
        private const float UpperPullRise = 0.15f;

        // Rule 3.18.4.2: the tall columns, 0.9144 m wide and 2.4384 m high, with glass-fronted cabinets above them to 3.45 m.
        private const float TallWidth = 0.9144f;
        private const float TallHeight = 2.4384f;
        private const float TallPullY = 1.1f;
        private const float TallPullLength = 0.6f;

        // Cabinet fronts: shaker doors and drawers, a slab framed by rails and stiles standing proud of it, with steel bar pulls.
        private const float ToeKick = 0.1f;
        private const float DoorThickness = 0.02f;
        private const float RailProud = 0.012f;
        private const float Stile = 0.06f;
        private const float DoorGap = 0.006f;
        private const float DoorTopGap = 0.03f;
        private const float DrawerHeight = 0.18f;
        private const float DoorTargetWidth = 0.6f;
        private const float PanelTargetWidth = 1.2f;
        private const float SkinThickness = 0.006f;
        private const float PullThickness = 0.016f;
        private const float PullStandoff = 0.025f;
        private const float PullInset = 0.05f;
        private const float DoorPullDrop = 0.15f;
        private const float CabinetPullLength = 0.2f;
        private const float DrawerPullLength = 0.28f;
        private const float KnobPullLength = 0.1f;
        private const float BoardThickness = 0.02f;
        private const float ShelfThickness = 0.015f;
        private const float PlateDiameter = 0.2f;
        private const float PlateStack = 0.08f;

        // Rule 3.18.4.1: the built-in fridge, 48 in wide, 2.4384 m high and 0.762 m deep, with two panelled doors.
        private const float FridgeWidth = 1.2192f;
        private const float FridgeDepth = 0.762f;
        private const float FridgeDoorTop = 2.18f;
        private const float FridgeHandleX = 0.04f;
        private const float FridgeHandleLength = 1.0f;
        private const int GrilleSlats = 3;

        // Rule 3.18.4.2: the wall ovens' two steel doors.
        private const float OvenLowerBottom = 0.6f;
        private const float OvenUpperBottom = 1.32f;
        private const float OvenHeight = 0.7f;

        // Rule 3.18.4.1: the 48 in range, six burners and a griddle, two oven doors, knobs, and a canopy hood 1.6 m wide to 3.45 m.
        private const float RangeWidth = 1.2192f;
        private const float CooktopThickness = 0.02f;
        private const float BurnerDiameter = 0.2f;
        private const float BurnerThickness = 0.01f;
        private const float BurnerCapDiameter = 0.08f;
        private const float GrateBar = 0.015f;
        private const float GrateTop = BaseHeight + BurnerThickness + GrateBar;
        private const float GrateWest = -0.58f;
        private const float GrateEast = 0.155f;
        private const float GrateSouth = -0.34f;
        private const float GrateNorth = 0.24f;
        private const float GriddleX = 0.37f;
        private const float GriddleZ = -0.05f;
        private const int KnobCount = 8;
        private const float KnobPitch = 0.15f;
        private const float KnobY = 0.865f;
        private const float KnobDiameter = 0.05f;
        private const float KnobLength = 0.03f;
        private const float OvenDoorBottom = 0.12f;
        private const float OvenDoorTop = 0.79f;
        private const float BackguardHeight = 0.2f;
        private const float BackguardDepth = 0.05f;
        private const float HoodWidth = 1.6f;
        private const float HoodBottom = 1.75f;
        private const float MantleHeight = 0.12f;
        private const float MantleDepth = 0.62f;
        private const float CanopyStep = 0.15f;
        private const float ChimneyWidth = 0.9f;
        private const float ChimneyDepth = 0.42f;

        // Rule 3.18.4.1: the dishwasher and the farmhouse sink with a bridge faucet.
        private const float DishwasherWidth = 0.6096f;
        private const float SinkWidth = 0.9144f;
        private const float ApronWidth = 0.8636f;
        private const float ApronBottom = 0.66f;
        private const float BasinDepth = 0.5f;
        private const float BasinWall = 0.03f;
        private const float FaucetBar = 0.025f;
        private const float FaucetHeight = 0.38f;
        private const float FaucetSetback = 0.06f;
        private const float BridgeHalfSpan = 0.2f;
        private const float BridgePostHeight = 0.16f;
        private const float BridgeRiser = 0.3f;
        private const float HandleSpan = 0.08f;

        // Rules 3.18.4.1 and 3.18.4.2: each piece's span along x, west to east; the range centers on the island.
        private const float RunWest = -30.2f;
        private const float RunEast = -16.0f;
        private const float TallX1 = RunWest + TallWidth;
        private const float OvensX1 = TallX1 + TallWidth;
        private const float FridgeX1 = OvensX1 + FridgeWidth;
        private const float SinkX0 = -25.2f;
        private const float SinkX1 = SinkX0 + SinkWidth;
        private const float DishwasherX1 = SinkX1 + DishwasherWidth;
        private const float RangeX0 = IslandX - (RangeWidth / 2f);
        private const float RangeX1 = IslandX + (RangeWidth / 2f);
        private const float HoodX0 = IslandX - (HoodWidth / 2f);
        private const float HoodX1 = IslandX + (HoodWidth / 2f);

        // Rule 3.18.4.3: the 16 by 5 ft island, its thick waterfall top, its 0.35 m overhang on the south side and six stools.
        private const float IslandX = -21.5f;
        private const float IslandZ = -5.0f;
        private const float IslandLength = 4.8768f;
        private const float IslandDepth = 1.524f;
        private const float IslandTop = 0.08f;
        private const float IslandOverhang = 0.35f;
        private const float PrepX = 1.5f;
        private const float PrepZ = 0.25f;
        private const float PrepFaucetSetback = 0.3f;
        private const int StoolCount = 6;
        private const float StoolPitch = 0.75f;
        private const float StoolZ = -6.05f;

        // Rule 3.18.4.4: the 5 ft round table in the south-east corner and its six chairs, turned so none faces the door's path.
        private const float TableX = -13.2f;
        private const float TableZ = -7.5f;
        private const float TableDiameter = 1.524f;
        private const float TableHeight = 0.76f;
        private const float TableTop = 0.05f;
        private const float ChairRadius = 1.05f;
        private const int ChairCount = 6;
        private const float ChairOffset = 30f;

        // Rule 3.18.4.6: the runner rug under the island and its stools.
        private const float RugThickness = 0.015f;
        private const float RunnerWidth = 6.4f;
        private const float RunnerLength = 3.2f;
        private const float RunnerZ = -5.4f;

        // Rule 3.18.4.7: the linear chandelier, a 2.8 by 0.5 m frame on four rods, its bottom at 2.3 m.
        private const float ChandelierBottom = 2.3f;
        private const float ChandelierFrameHeight = 0.4f;
        private const float ChandelierLength = 2.8f;
        private const float ChandelierWidth = 0.5f;
        private const float ChandelierBar = 0.04f;
        private const float CanopyDiameter = 0.1f;
        private const float CanopyThickness = 0.02f;
        private const float RodDiameter = 0.015f;
        private const float CrystalMargin = 0.1f;
        private const float CrystalPitch = 0.1f;
        private const float CrystalSize = 0.035f;
        private const float StrandThickness = 0.004f;
        private const float StrandShortest = 0.08f;
        private const float StrandLongest = 0.24f;
        private const float OuterRowDrop = 0.75f;
        private const float BulbDiameter = 0.09f;
        private const float ChandelierLightRange = 5f;
        private const float ChandelierLightIntensity = 2f;

        // Rule 3.18.4.9: the wine cellar fills the north-east corner from 0.1 m east of the cabinet run's end (x -16.0) to the east wall,
        // and from the north wall to 0.56 m north of the kitchen door's casing (z -4.963), leaving the doorway's 1.2 m clear.
        private const float CellarWest = -15.9f;
        private const float CellarSouth = -4.4f;
        private const float CellarWidth = East - CellarWest;
        private const float CellarDepth = North - CellarSouth;

        // Rule 3.18.4.9: the glass front, a black metal frame 0.05 m square with posts about every 0.9 m around 0.01 m panes, and
        // the shut glass door in the south front's middle bay: 8 ft high under a transom bar, framed by stiles and rails, with steel pulls.
        private const float CellarFrame = 0.05f;
        private const float CellarPane = 0.01f;
        private const float CellarBayTarget = 0.9f;
        private const float CellarDoorStile = 0.04f;
        private const float CellarDoorRail = 0.1f;
        private const float CellarPullY = 1.05f;
        private const float CellarPullLength = 0.6f;
        private const float CellarPullInset = 0.08f;

        // Rule 3.18.4.9: the dark-wood racks on the north and east walls, 0.35 m deep, 0.02 m off the wall to clear the baseboard and
        // topping at the crown's bottom (3.5576 m), on a 0.1 m plinth, in bays about 0.9 m wide with eight levels of standing bottles.
        private const float RackGap = 0.02f;
        private const float RackDepth = 0.35f;
        private const float RackInset = 0.05f;
        private const float RackTop = 3.5576f;
        private const float RackPlinth = 0.1f;
        private const float RackBoard = 0.025f;
        private const float RackBayTarget = 0.9f;
        private const int RackLevels = 8;
        private const float BottlePitch = 0.1f;
        private const float FoilLength = 0.035f;
        private const float FoilFlare = 1.1f;
        private const float BottleSmoothness = 0.75f;

        // Rule 3.18.5: recessed lights 0.02 m below the ceiling, none within 0.3 m of the wine cellar.
        private const float RecessDepth = 0.02f;
        private const float CellarLightClearance = 0.3f;

        /// <summary>Rule 3.18.2: each window's center along x, west first.</summary>
        [Unity.Scripting.LifecycleManagement.NoAutoStaticsCleanup]
        private static readonly float[] WindowCenters = { -27.0f, -20.7f, -14.4f };

        /// <summary>Rule 3.18.4.1: the six burners' centers on the cooktop (x, z), west column first, front row first.</summary>
        [Unity.Scripting.LifecycleManagement.NoAutoStaticsCleanup]
        private static readonly Vector2[] Burners =
        {
            new Vector2(-0.44f, -0.2f), new Vector2(-0.44f, 0.1f),
            new Vector2(-0.2f, -0.2f), new Vector2(-0.2f, 0.1f),
            new Vector2(0.04f, -0.2f), new Vector2(0.04f, 0.1f),
        };

        /// <summary>Rule 3.18.4.7: the four rods' x along the chandelier's frame, west first.</summary>
        [Unity.Scripting.LifecycleManagement.NoAutoStaticsCleanup]
        private static readonly float[] RodX = { -1.2f, -0.4f, 0.4f, 1.2f };

        /// <summary>Rule 3.18.4.7: the three rows of crystal drops across the frame, south first.</summary>
        [Unity.Scripting.LifecycleManagement.NoAutoStaticsCleanup]
        private static readonly float[] CrystalRowZ = { -0.16f, 0f, 0.16f };

        /// <summary>Rule 3.18.4.7: the three point lights along the frame, west first, each in a glowing bulb on the middle row.</summary>
        [Unity.Scripting.LifecycleManagement.NoAutoStaticsCleanup]
        private static readonly float[] ChandelierLightX = { -0.9f, 0f, 0.9f };

        /// <summary>
        /// Rule 3.18.4.8: each picture's wall, its center along that wall (z on the west and east walls, x on the north and south
        /// walls), its width and its height. Each clears the garage door's casing (z -6.537 to -5.463), the kitchen door's casing
        /// (z -6.037 to -4.963), the cabinet run (x -30.2 to -16.0, out to z -1.372), the windows and the wall ends by at least 0.3 m.
        /// The wine cellar (rule 3.18.4.9) covers the north and east walls' east ends, so the third picture hangs on the east wall south
        /// of the door and the fourth on the south wall's east end.
        /// </summary>
        [Unity.Scripting.LifecycleManagement.NoAutoStaticsCleanup]
        private static readonly (string Wall, float Along, float Width, float Height)[] Pictures =
        {
            ("West", -3.4f, 2.4f, 1.5f),
            ("West", -7.85f, 1.8f, 1.2f),
            ("East", -7.6f, 2.4f, 1.5f),
            ("South", -11.72f, 1.0f, 1.4f),
            ("South", -23.85f, 2.0f, 1.4f),
            ("South", -17.55f, 2.0f, 1.4f),
        };

        /// <summary>Rule 3.18.5: the downlights' columns on a 4 m pitch, west first, centered in the room and 1.806 m from the side walls.</summary>
        [Unity.Scripting.LifecycleManagement.NoAutoStaticsCleanup]
        private static readonly float[] LightColumns = { -28.674f, -24.674f, -20.674f, -16.674f, -12.674f };

        /// <summary>Rule 3.18.5: the downlights' rows on a 2 m pitch, south first, centered in the room and 1.267 m from the north and south walls.</summary>
        [Unity.Scripting.LifecycleManagement.NoAutoStaticsCleanup]
        private static readonly float[] LightRows = { -7.8768f, -5.8768f, -3.8768f, -1.8768f };

        /// <summary>
        /// Rule 3.18.5: the two grid downlights the wine cellar covers, at (-12.674, -3.8768) and (-12.674, -1.8768), moved to the walkway
        /// south of its glass front (x, z), west first.
        /// </summary>
        [Unity.Scripting.LifecycleManagement.NoAutoStaticsCleanup]
        private static readonly Vector2[] MovedLights = { new Vector2(-14.674f, -4.9f), new Vector2(-11.674f, -4.9f) };

        /// <summary>Rule 3.18.4.9: the three bottle shapes, Bordeaux, Burgundy and Champagne: body, shoulder and neck diameters and heights.</summary>
        [Unity.Scripting.LifecycleManagement.NoAutoStaticsCleanup]
        private static readonly (float BodyDiameter, float BodyHeight, float ShoulderDiameter, float ShoulderHeight, float NeckDiameter, float NeckHeight)[] BottleShapes =
        {
            (0.075f, 0.21f, 0.055f, 0.03f, 0.03f, 0.08f),
            (0.08f, 0.18f, 0.058f, 0.05f, 0.03f, 0.08f),
            (0.088f, 0.19f, 0.066f, 0.04f, 0.032f, 0.08f),
        };

        /// <summary>Rule 3.18.4.9: the bottles' glass, dark green, amber and deep red, the same assets and colors the pool bar's bottles use.</summary>
        [Unity.Scripting.LifecycleManagement.NoAutoStaticsCleanup]
        private static readonly (string Name, int Color)[] BottleGlass =
        {
            ("BottleGreen", 0x2E7D32),
            ("BottleAmber", 0xB8691E),
            ("BottleRed", 0x9E1B32),
        };

        /// <summary>Replaces <c>House/Kitchen</c>, the root <c>KitchenFurniture</c> and <c>Lighting/Kitchen</c> with rule 3.18's.</summary>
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

            BuildShell(house.transform);
            BuildFurniture(scene, new Palette());
            BuildLights(lighting.transform);
        }

        /// <summary>Rules 3.18.1 to 3.18.3: the floor, the ceiling, the north wall, the west wall around the garage opening and the south wall around the windows.</summary>
        private static void BuildShell(Transform house)
        {
            var room = new GameObject(ShellName).transform;
            room.SetParent(house, false);
            var grid = Placeholder("Grid");
            var wall = Placeholder("Wall");
            var outerWest = West - Wall;
            var outerSouth = South - Wall;
            var outerNorth = North + Wall;

            // The east side ends at the Great Room's west wall, which belongs to the Great Room.
            Slab(room, "Floor", outerWest, East, -Wall, 0f, outerSouth, outerNorth, grid, false);
            Slab(room, "Ceiling", outerWest, East, Height, Height + Wall, outerSouth, outerNorth, wall, true);
            Slab(room, "WallNorth", outerWest, East, 0f, Height, North, outerNorth, wall, true);

            var doorSouth = GarageZ - HouseSideWalls.OpeningHalfWidth;
            var doorNorth = GarageZ + HouseSideWalls.OpeningHalfWidth;
            Slab(room, "WallWest1", outerWest, West, 0f, Height, South, doorSouth, wall, true);
            Slab(room, "WallWestHeader", outerWest, West, HouseSideWalls.OpeningHeight, Height, doorSouth, doorNorth, wall, true);
            Slab(room, "WallWest2", outerWest, West, 0f, Height, doorNorth, North, wall, true);
            BuildGarageOpening(room, new Vector3(West - (Wall / 2f), 0f, GarageZ), Placeholder("Frame"));

            Slab(room, "WallSouthBase", outerWest, East, 0f, WindowSill, outerSouth, South, wall, true);
            Slab(room, "WallSouthTop", outerWest, East, WindowHead, Height, outerSouth, South, wall, true);
            var from = outerWest;
            for (var i = 0; i < WindowCenters.Length; i++)
            {
                Slab(room, $"WallSouth{i + 1}", from, WindowCenters[i] - WindowHalfWidth, WindowSill, WindowHead, outerSouth, South, wall, true);
                from = WindowCenters[i] + WindowHalfWidth;
            }

            Slab(room, $"WallSouth{WindowCenters.Length + 1}", from, East, WindowSill, WindowHead, outerSouth, South, wall, true);
            var plane = South - (Wall / 2f);
            for (var i = 0; i < WindowCenters.Length; i++)
            {
                Window(room, $"KitchenWindow{i + 1}", WindowCenters[i] - WindowHalfWidth, WindowCenters[i] + WindowHalfWidth, WindowSill, WindowHead, plane);
            }
        }

        /// <summary>
        /// Rules 3.18.3 and 3.23.5: <c>DoorGarage</c> at the west wall's center plane, the empty opening of the working door
        /// <c>house-door-garage</c>: no leaf and no pull, and the three casing bars on both faces, <c>CasingSouth</c>, <c>CasingNorth</c> and
        /// <c>CasingHead</c> on the kitchen face and <c>FarCasingSouth</c>, <c>FarCasingNorth</c> and <c>FarCasingHead</c> on the garage face.
        /// </summary>
        private static void BuildGarageOpening(Transform room, Vector3 position, Material frame)
        {
            var root = new GameObject("DoorGarage") { layer = PlaygroundBuilder.EnvironmentLayer };
            root.transform.SetParent(room, false);
            root.transform.localPosition = position;

            // The kitchen lies toward +x, the garage toward -x.
            BuildCasing(root.transform, string.Empty, 1f, frame);
            BuildCasing(root.transform, "Far", -1f, frame);
        }

        /// <summary>Three collider-less casing bars, <c>{prefix}CasingSouth</c>, <c>North</c> and <c>Head</c>, 0.02 m proud of the wall face toward <paramref name="facing"/>.</summary>
        private static void BuildCasing(Transform root, string prefix, float facing, Material frame)
        {
            var halfWidth = HouseSideWalls.OpeningHalfWidth;
            var height = HouseSideWalls.OpeningHeight;
            var casing = HouseSideWalls.CasingWidth;
            var casingX = facing * ((Wall / 2f) + (CasingDepth / 2f));
            var sideZ = halfWidth + (casing / 2f);
            var sideSize = new Vector3(CasingDepth, height, casing);
            PlaygroundBuilder.Part(PrimitiveType.Cube, prefix + "CasingSouth", root, new Vector3(casingX, height / 2f, -sideZ), sideSize, frame);
            PlaygroundBuilder.Part(PrimitiveType.Cube, prefix + "CasingNorth", root, new Vector3(casingX, height / 2f, sideZ), sideSize, frame);
            PlaygroundBuilder.Part(PrimitiveType.Cube, prefix + "CasingHead", root, new Vector3(casingX, height + (casing / 2f), 0f), new Vector3(CasingDepth, casing, HouseSideWalls.CasingHalfWidth * 2f), frame);
        }

        /// <summary>Rule 3.18.4: writes every kitchen prefab and places the pieces under the root <c>KitchenFurniture</c>.</summary>
        private static void BuildFurniture(Scene scene, Palette m)
        {
            var root = new GameObject(FurnitureRootName);
            SceneManager.MoveGameObjectToScene(root, scene);
            var parent = root.transform;

            // Rules 3.18.4.1 and 3.18.4.2: the run from west to east; every front faces south (local -z at yaw 0).
            Place(TallCabinetPrefab(m), "TallCabinet", parent, scene, RunPoint(RunWest, TallX1), 0f);
            Place(WallOvensPrefab(m), "WallOvens", parent, scene, RunPoint(TallX1, OvensX1), 0f);
            Place(FridgePrefab(m), "Fridge", parent, scene, new Vector3((OvensX1 + FridgeX1) / 2f, 0f, North - (FridgeDepth / 2f)), 0f);
            Place(BaseCabinetPrefab("KitchenBaseCabinetWest", SinkX0 - FridgeX1, m), "BaseCabinetWest", parent, scene, RunPoint(FridgeX1, SinkX0), 0f);
            Place(SinkPrefab(m), "Sink", parent, scene, RunPoint(SinkX0, SinkX1), 0f);
            Place(DishwasherPrefab(m), "Dishwasher", parent, scene, RunPoint(SinkX1, DishwasherX1), 0f);
            Place(BaseCabinetPrefab("KitchenBaseCabinetCoffee", RangeX0 - DishwasherX1, m), "BaseCabinetCoffee", parent, scene, RunPoint(DishwasherX1, RangeX0), 0f);
            var range = RunPoint(RangeX0, RangeX1);
            Place(RangePrefab(m), "Range", parent, scene, range, 0f);
            Place(BaseCabinetPrefab("KitchenBaseCabinetEast", RunEast - RangeX1, m), "BaseCabinetEast", parent, scene, RunPoint(RangeX1, RunEast), 0f);
            var upperZ = North - (UpperDepth / 2f);
            Place(UpperCabinetPrefab("KitchenUpperCabinetWest", HoodX0 - FridgeX1, m), "UpperCabinetWest", parent, scene, new Vector3((FridgeX1 + HoodX0) / 2f, 0f, upperZ), 0f);
            Place(UpperCabinetPrefab("KitchenUpperCabinetEast", RunEast - HoodX1, m), "UpperCabinetEast", parent, scene, new Vector3((HoodX1 + RunEast) / 2f, 0f, upperZ), 0f);

            // Rule 3.18.4.3: the island and six stools facing it from the south, clear of its collider.
            Place(IslandPrefab(m), "Island", parent, scene, new Vector3(IslandX, 0f, IslandZ), 0f);
            var stool = Existing(StoolPath);
            for (var i = 0; i < StoolCount; i++)
            {
                var x = IslandX + ((i - ((StoolCount - 1) / 2f)) * StoolPitch);
                Place(stool, $"IslandStool{i + 1}", parent, scene, new Vector3(x, 0f, StoolZ), 180f);
            }

            // Rule 3.18.4.4: a chair's front faces its local -z, so a chair whose local +z points away from the table at yaw a faces the center.
            Place(TablePrefab(m), "KitchenTable", parent, scene, new Vector3(TableX, 0f, TableZ), 0f);
            var chair = Existing(DiningChairPath);
            for (var i = 0; i < ChairCount; i++)
            {
                var yaw = ChairOffset + (360f * i / ChairCount);
                var radians = yaw * Mathf.Deg2Rad;
                var position = new Vector3(TableX + (ChairRadius * Mathf.Sin(radians)), 0f, TableZ + (ChairRadius * Mathf.Cos(radians)));
                Place(chair, $"KitchenChair{i + 1}", parent, scene, position, yaw);
            }

            // Rule 3.18.4.5: a stock pot on the front-west burner and a pan on the back-middle burner, on the grates.
            Place(PotPrefab(m), "Pot", parent, scene, new Vector3(range.x + Burners[0].x, GrateTop, range.z + Burners[0].y), 0f);
            Place(PanPrefab(m), "Pan", parent, scene, new Vector3(range.x + Burners[3].x, GrateTop, range.z + Burners[3].y), 0f);

            // Rule 3.18.4.6: the coffee bar on the counter between the dishwasher and the range.
            Place(CoffeeMakerPrefab(m), "CoffeeMaker", parent, scene, new Vector3(-23.35f, BaseHeight, -0.85f), 0f);
            Place(CanisterSetPrefab(m), "CanisterSet", parent, scene, new Vector3(-22.85f, BaseHeight, -0.78f), 0f);
            Place(FruitBowlPrefab(m), "FruitBowl", parent, scene, new Vector3(-22.4f, BaseHeight, -1.05f), 0f);
            Place(RunnerPrefab(m), "KitchenRunner", parent, scene, new Vector3(IslandX, 0f, RunnerZ), 0f);

            // Rule 3.18.4.9: the wine cellar in the north-east corner, right of a player walking in from the Great Room.
            Place(WineCellarPrefab(m), "WineCellar", parent, scene, new Vector3((CellarWest + East) / 2f, 0f, (CellarSouth + North) / 2f), 0f);

            // Rule 3.18.4.7: the chandelier hangs from the ceiling over the island's center.
            Place(ChandelierPrefab(m), "IslandChandelier", parent, scene, new Vector3(IslandX, Height, IslandZ), 0f);

            // Rule 3.18.4.8: the pictures, built as rule 3.14.9's.
            var canvas = Placeholder("Canvas");
            for (var i = 0; i < Pictures.Length; i++)
            {
                var picture = Pictures[i];
                var (wallPoint, inward) = WallPoint(picture.Wall, picture.Along);
                HouseDecor.Framed(
                    parent, $"KitchenPicture{i + 1}", DecorKind.PICTURE, Room, wallPoint, inward,
                    picture.Width, picture.Height, HouseDecor.PictureDepth, HouseDecor.PictureBorder, canvas, m.Frame);
            }
        }

        /// <summary>The point on a kitchen wall's face at picture height, and the wall's normal into the room.</summary>
        private static (Vector3 Point, Vector3 Inward) WallPoint(string wall, float along) => wall switch
        {
            "West" => (new Vector3(West, HouseDecor.PictureHeightCenter, along), Vector3.right),
            "East" => (new Vector3(East, HouseDecor.PictureHeightCenter, along), Vector3.left),
            "North" => (new Vector3(along, HouseDecor.PictureHeightCenter, North), Vector3.back),
            "South" => (new Vector3(along, HouseDecor.PictureHeightCenter, South), Vector3.forward),
            _ => throw new System.ArgumentException($"No kitchen wall named {wall}.", nameof(wall)),
        };

        /// <summary>
        /// Rule 3.18.5: the downlights on a 4 by 2 m grid under <c>Lighting/Kitchen</c>, south row first and west first in each row, but
        /// the two over the wine cellar, which stand on the walkway south of it instead, last.
        /// </summary>
        private static void BuildLights(Transform lighting)
        {
            var group = new GameObject(LightingGroupName).transform;
            group.SetParent(lighting, false);
            var trim = Placeholder(HouseLighting.EmissiveName);
            var index = 1;
            foreach (var z in LightRows)
            {
                foreach (var x in LightColumns)
                {
                    if (x > CellarWest - CellarLightClearance && z > CellarSouth - CellarLightClearance)
                    {
                        continue;
                    }

                    HouseLighting.Downlight(group, $"KitchenDownlight{index++:00}", new Vector3(x, Height - RecessDepth, z), trim);
                }
            }

            foreach (var spot in MovedLights)
            {
                HouseLighting.Downlight(group, $"KitchenDownlight{index++:00}", new Vector3(spot.x, Height - RecessDepth, spot.y), trim);
            }
        }

        /// <summary>A floor point on the base run's center line between <paramref name="x0"/> and <paramref name="x1"/>.</summary>
        private static Vector3 RunPoint(float x0, float x1) => new Vector3((x0 + x1) / 2f, 0f, RunZ);

        /// <summary>Places an instance of <paramref name="prefab"/> named <paramref name="name"/>; a furniture piece's label is set to the same text.</summary>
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

        /// <summary>Base cabinets: a wood body, a stone counter with its overhang, and drawers over doors; the hair lies on the counter.</summary>
        private static GameObject BaseCabinetPrefab(string prefab, float width, Palette m) =>
            FurnitureAsset(prefab, FurnitureKind.BASE_CABINET, BaseCollider(width), CounterTop(width), root =>
            {
                BaseBody(root, width, m);
                Counter(root, "Counter", 0f, width, (-BaseDepth / 2f) - CounterOverhang, BaseDepth / 2f, m);
                BaseFronts(root, string.Empty, width, BodyHeight, Face(BaseDepth), -1f, m);
            });

        /// <summary>
        /// The farmhouse sink: a white fireclay basin whose apron stands flush with the counter's edge, the counter around it, doors
        /// under the apron, and a bridge faucet behind the basin.
        /// </summary>
        private static GameObject SinkPrefab(Palette m) =>
            FurnitureAsset("KitchenSink", FurnitureKind.SINK, BaseCollider(SinkWidth), CounterTop(SinkWidth), root =>
            {
                var face = Face(BaseDepth);
                var back = BaseDepth / 2f;
                var front = (-BaseDepth / 2f) - CounterOverhang;
                var basinBack = front + BasinDepth;
                var basinZ = (front + basinBack) / 2f;
                var half = ApronWidth / 2f;
                var side = (SinkWidth - ApronWidth) / 2f;
                var wallHeight = BaseHeight - ApronBottom;
                var wallY = (ApronBottom + BaseHeight) / 2f;
                var upper = BodyHeight - ApronBottom;

                // The body below the basin, behind it, and in a thin cheek at each side.
                Cube(root, "Body", new Vector3(0f, ApronBottom / 2f, DoorThickness / 2f), new Vector3(SinkWidth, ApronBottom, BaseDepth - DoorThickness), m.Wood);
                Cube(root, "BodyBack", new Vector3(0f, ApronBottom + (upper / 2f), (basinBack + back) / 2f), new Vector3(SinkWidth, upper, back - basinBack), m.Wood);
                Counter(root, "CounterBack", 0f, SinkWidth, basinBack, back, m);
                foreach (var (name, sign) in new[] { ("West", -1f), ("East", 1f) })
                {
                    var x = sign * (half + (side / 2f));
                    Cube(root, $"Body{name}", new Vector3(x, ApronBottom + (upper / 2f), (face + basinBack) / 2f), new Vector3(side, upper, basinBack - face), m.Wood);
                    Counter(root, $"Counter{name}", x, side, front, basinBack, m);
                    Cube(root, $"Basin{name}", new Vector3(sign * (half - (BasinWall / 2f)), wallY, basinZ), new Vector3(BasinWall, wallHeight, BasinDepth), m.Frame);
                }

                Cube(root, "Apron", new Vector3(0f, wallY, front + (BasinWall / 2f)), new Vector3(ApronWidth, wallHeight, BasinWall), m.Frame);
                Cube(root, "BasinBack", new Vector3(0f, wallY, basinBack - (BasinWall / 2f)), new Vector3(ApronWidth, wallHeight, BasinWall), m.Frame);
                Cube(root, "BasinFloor", new Vector3(0f, ApronBottom + (BasinWall / 2f), basinZ), new Vector3(ApronWidth, BasinWall, BasinDepth), m.Frame);
                Cylinder(root, "Drain", new Vector3(0f, ApronBottom + BasinWall + (SkinThickness / 2f), basinZ), BurnerCapDiameter, SkinThickness, m.Steel);

                Cube(root, "ToeKick", new Vector3(0f, ToeKick / 2f, face - (SkinThickness / 2f)), new Vector3(SinkWidth, ToeKick, SkinThickness), m.Soot);
                var doorTop = ApronBottom - DoorGap;
                DoorRow(root, "Door", SinkWidth, ToeKick, doorTop, face, -1f, doorTop - DoorPullDrop, CabinetPullLength, m);
                BridgeFaucet(root, basinBack + FaucetSetback, basinZ, m.Steel);
            });

        /// <summary>The dishwasher: a panel-ready door matching the cabinets with a steel bar pull across its top, under the counter.</summary>
        private static GameObject DishwasherPrefab(Palette m) =>
            FurnitureAsset("KitchenDishwasher", FurnitureKind.DISHWASHER, BaseCollider(DishwasherWidth), CounterTop(DishwasherWidth), root =>
            {
                var face = Face(BaseDepth);
                BaseBody(root, DishwasherWidth, m);
                Counter(root, "Counter", 0f, DishwasherWidth, (-BaseDepth / 2f) - CounterOverhang, BaseDepth / 2f, m);
                Cube(root, "ToeKick", new Vector3(0f, ToeKick / 2f, face - (SkinThickness / 2f)), new Vector3(DishwasherWidth, ToeKick, SkinThickness), m.Soot);
                var top = BodyHeight - DoorTopGap;
                Shaker(root, "Door", 0f, ToeKick, top, DishwasherWidth - DoorGap, face, -1f, m.DarkWood);
                Pull(root, "Handle", new Vector3(0f, top - (DrawerHeight / 2f), FrontSurface(face, -1f)), -1f, true, DishwasherWidth * 0.7f, m.Steel);
            });

        /// <summary>
        /// The 48 in range: a steel body under a dark cooktop with six cold burners under cast grates and a griddle, a backguard,
        /// eight knobs, a large and a small oven door with windows and bar handles, and the canopy hood: a wooden mantle, three
        /// stepped steel tiers and a chimney to 3.45 m. The collider covers the range below the counter line; the hood's parts have none.
        /// </summary>
        private static GameObject RangePrefab(Palette m) =>
            FurnitureAsset("KitchenRange", FurnitureKind.RANGE, BaseCollider(RangeWidth), CounterTop(RangeWidth), root =>
            {
                var back = BaseDepth / 2f;
                var front = (-BaseDepth / 2f) - CounterOverhang;
                var depth = back - front;
                var body = BaseHeight - CooktopThickness;
                var halfWidth = RangeWidth / 2f;
                Cube(root, "Body", new Vector3(0f, body / 2f, (front + DoorThickness + back) / 2f), new Vector3(RangeWidth, body, depth - DoorThickness), m.Steel);
                Cube(root, "Cooktop", new Vector3(0f, body + (CooktopThickness / 2f), (front + back) / 2f), new Vector3(RangeWidth, CooktopThickness, depth), m.Soot);
                Cube(root, "Backguard", new Vector3(0f, BaseHeight + (BackguardHeight / 2f), back - (BackguardDepth / 2f)), new Vector3(RangeWidth, BackguardHeight, BackguardDepth), m.Steel);

                // Six burners: a dark ring and a steel cap each, under a grate of bars along both axes.
                for (var i = 0; i < Burners.Length; i++)
                {
                    var spot = Burners[i];
                    Cylinder(root, $"Burner{i + 1}", new Vector3(spot.x, BaseHeight + (BurnerThickness / 2f), spot.y), BurnerDiameter, BurnerThickness, m.Soot);
                    Cylinder(root, $"BurnerCap{i + 1}", new Vector3(spot.x, BaseHeight + BurnerThickness, spot.y), BurnerCapDiameter, BurnerThickness, m.Steel);
                }

                var grateY = BaseHeight + BurnerThickness + (GrateBar / 2f);
                var grateLength = GrateEast - GrateWest;
                var grateDepth = GrateNorth - GrateSouth;
                var grateX = (GrateWest + GrateEast) / 2f;
                var grateZ = (GrateSouth + GrateNorth) / 2f;
                foreach (var (name, z) in new[] { ("South", GrateSouth), ("Front", Burners[0].y), ("Back", Burners[1].y), ("North", GrateNorth) })
                {
                    Cube(root, $"Grate{name}", new Vector3(grateX, grateY, z), new Vector3(grateLength, GrateBar, GrateBar), m.Soot);
                }

                foreach (var (name, x) in new[] { ("West", GrateWest), ("Column1", Burners[0].x), ("Column2", Burners[2].x), ("Column3", Burners[4].x), ("East", GrateEast) })
                {
                    Cube(root, $"Grate{name}", new Vector3(x, grateY, grateZ), new Vector3(GrateBar, GrateBar, grateDepth), m.Soot);
                }

                Cube(root, "Griddle", new Vector3(GriddleX, BaseHeight + (GrateBar / 2f), GriddleZ), new Vector3(0.4f, GrateBar, 0.5f), m.Steel);

                // The front: a control strip with eight knobs, two oven doors and a toe kick.
                var doorZ = front + (DoorThickness / 2f);
                Cube(root, "ControlStrip", new Vector3(0f, KnobY, doorZ), new Vector3(RangeWidth - (2f * DoorGap), 0.11f, DoorThickness), m.Soot);
                for (var i = 0; i < KnobCount; i++)
                {
                    var x = (i - ((KnobCount - 1) / 2f)) * KnobPitch;
                    var knob = Cylinder(root, $"Knob{i + 1}", new Vector3(x, KnobY, front - (KnobLength / 2f)), KnobDiameter, KnobLength, m.Steel);
                    knob.transform.localRotation = Quaternion.Euler(90f, 0f, 0f);
                }

                var large = 0.72f;
                var small = RangeWidth - large - (3f * DoorGap);
                var ovens = new[] { ("OvenLarge", -halfWidth + DoorGap + (large / 2f), large), ("OvenSmall", halfWidth - DoorGap - (small / 2f), small) };
                var ovenHeight = OvenDoorTop - OvenDoorBottom;
                foreach (var (name, x, width) in ovens)
                {
                    Cube(root, $"{name}Door", new Vector3(x, (OvenDoorBottom + OvenDoorTop) / 2f, doorZ), new Vector3(width, ovenHeight, DoorThickness), m.Steel);
                    Cube(root, $"{name}Window", new Vector3(x, OvenDoorBottom + (ovenHeight * 0.42f), front - (SkinThickness / 2f)), new Vector3(width * 0.7f, ovenHeight * 0.42f, SkinThickness), m.Soot);
                    Pull(root, $"{name}Handle", new Vector3(x, OvenDoorTop - 0.07f, front), -1f, true, width * 0.85f, m.Steel);
                }

                Cube(root, "Kick", new Vector3(0f, OvenDoorBottom / 2f, front + DoorThickness - (SkinThickness / 2f)), new Vector3(RangeWidth, OvenDoorBottom, SkinThickness), m.Soot);

                // The canopy hood: a wooden mantle, three steel tiers stepping in, a dark liner under it and the chimney to the uppers' top.
                Cube(root, "HoodLiner", new Vector3(0f, HoodBottom - (SkinThickness / 2f), back - (MantleDepth / 2f)), new Vector3(HoodWidth - 0.04f, SkinThickness, MantleDepth - 0.04f), m.Soot);
                Cube(root, "HoodMantle", new Vector3(0f, HoodBottom + (MantleHeight / 2f), back - (MantleDepth / 2f)), new Vector3(HoodWidth, MantleHeight, MantleDepth), m.DarkWood);
                var tierBottom = HoodBottom + MantleHeight;
                var tiers = new[] { (1.52f, 0.58f), (1.36f, 0.52f), (1.16f, 0.46f) };
                for (var i = 0; i < tiers.Length; i++)
                {
                    var (width, tierDepth) = tiers[i];
                    Cube(root, $"HoodCanopy{i + 1}", new Vector3(0f, tierBottom + (CanopyStep / 2f), back - (tierDepth / 2f)), new Vector3(width, CanopyStep, tierDepth), m.Steel);
                    tierBottom += CanopyStep;
                }

                var chimney = UpperTop - tierBottom;
                Cube(root, "HoodChimney", new Vector3(0f, tierBottom + (chimney / 2f), back - (ChimneyDepth / 2f)), new Vector3(ChimneyWidth, chimney, ChimneyDepth), m.Steel);
                foreach (var (name, y) in new[] { ("HoodStrapLower", tierBottom + (chimney * 0.3f)), ("HoodStrapUpper", tierBottom + (chimney * 0.75f)) })
                {
                    Cube(root, name, new Vector3(0f, y, back - ChimneyDepth - (SkinThickness / 2f)), new Vector3(ChimneyWidth, 0.05f, SkinThickness), m.Soot);
                }
            });

        /// <summary>The built-in fridge: two panelled doors matching the cabinets with long steel pulls, a grille above, and glass cabinets over it.</summary>
        private static GameObject FridgePrefab(Palette m) =>
            FurnitureAsset(
                "KitchenFridge",
                FurnitureKind.FRIDGE,
                (new Vector3(0f, TallHeight / 2f, 0f), new Vector3(FridgeWidth, TallHeight, FridgeDepth)),
                (new Vector3(0f, TallHeight, 0f), new Vector2(FridgeWidth, FridgeDepth)),
                root =>
                {
                    TallBody(root, FridgeWidth, FridgeDepth, m);
                    var face = Face(FridgeDepth);
                    var surface = FrontSurface(face, -1f);
                    var doorWidth = (FridgeWidth - DoorGap) / 2f;
                    foreach (var (side, sign) in new[] { ("Left", -1f), ("Right", 1f) })
                    {
                        Shaker(root, $"Door{side}", sign * (doorWidth + DoorGap) / 2f, ToeKick, FridgeDoorTop, doorWidth, face, -1f, m.DarkWood);
                        Pull(root, $"Handle{side}", new Vector3(sign * FridgeHandleX, (ToeKick + FridgeDoorTop) / 2f, surface), -1f, false, FridgeHandleLength, m.Steel);
                    }

                    var grilleBottom = FridgeDoorTop + DoorGap;
                    var grilleTop = TallHeight - DoorTopGap;
                    Shaker(root, "Grille", 0f, grilleBottom, grilleTop, FridgeWidth - DoorGap, face, -1f, m.DarkWood);
                    for (var i = 0; i < GrilleSlats; i++)
                    {
                        var y = grilleBottom + ((grilleTop - grilleBottom) * (i + 1) / (GrilleSlats + 1));
                        Cube(root, $"GrilleSlat{i + 1}", new Vector3(0f, y, face - DoorThickness - (SkinThickness / 2f)), new Vector3(FridgeWidth * 0.7f, 0.02f, SkinThickness), m.Soot);
                    }

                    GlassTier(root, "Glass", FridgeWidth, FridgeDepth, TallHeight, UpperTop, m);
                });

        /// <summary>Rule 3.18.4.2: the tall pantry-style column, two tall panelled doors with long pulls over a toe kick, glass cabinets above.</summary>
        private static GameObject TallCabinetPrefab(Palette m) =>
            FurnitureAsset("KitchenTallCabinet", FurnitureKind.TALL_CABINET, TallCollider(TallWidth), TallTop(TallWidth), root =>
            {
                TallBody(root, TallWidth, BaseDepth, m);
                DoorRow(root, "Door", TallWidth, ToeKick, TallHeight - DoorTopGap, Face(BaseDepth), -1f, TallPullY, TallPullLength, m);
                GlassTier(root, "Glass", TallWidth, BaseDepth, TallHeight, UpperTop, m);
            });

        /// <summary>Rule 3.18.4.2: the wall oven pair, two steel oven doors with windows, controls and bar handles between a drawer and a top door, glass cabinets above.</summary>
        private static GameObject WallOvensPrefab(Palette m) =>
            FurnitureAsset("KitchenWallOvens", FurnitureKind.WALL_OVEN, TallCollider(TallWidth), TallTop(TallWidth), root =>
            {
                TallBody(root, TallWidth, BaseDepth, m);
                var face = Face(BaseDepth);
                var width = TallWidth - DoorGap;
                Shaker(root, "Drawer", 0f, ToeKick, OvenLowerBottom - DoorGap, width, face, -1f, m.DarkWood);
                Pull(root, "DrawerPull", new Vector3(0f, OvenLowerBottom - DoorPullDrop, FrontSurface(face, -1f)), -1f, true, DrawerPullLength, m.Steel);
                foreach (var (name, bottom) in new[] { ("OvenLower", OvenLowerBottom), ("OvenUpper", OvenUpperBottom) })
                {
                    var top = bottom + OvenHeight;
                    var skinZ = face - DoorThickness - (SkinThickness / 2f);
                    Cube(root, name, new Vector3(0f, bottom + (OvenHeight / 2f), face - (DoorThickness / 2f)), new Vector3(width, OvenHeight, DoorThickness), m.Steel);
                    Cube(root, $"{name}Window", new Vector3(0f, bottom + (OvenHeight * 0.42f), skinZ), new Vector3(width * 0.7f, OvenHeight * 0.45f, SkinThickness), m.Soot);
                    Cube(root, $"{name}Controls", new Vector3(0f, top - 0.04f, skinZ), new Vector3(width * 0.9f, 0.05f, SkinThickness), m.Soot);
                    Pull(root, $"{name}Handle", new Vector3(0f, top - 0.12f, face - DoorThickness), -1f, true, width * 0.8f, m.Steel);
                }

                Shaker(root, "TopDoor", 0f, OvenUpperBottom + OvenHeight + DoorGap, TallHeight - DoorTopGap, width, face, -1f, m.DarkWood);
                GlassTier(root, "Glass", TallWidth, BaseDepth, TallHeight, UpperTop, m);
            });

        /// <summary>Upper cabinets from 1.5 to 3.45 m, 0.4 m deep against the wall: panelled doors to 2.75 m and a glass-fronted tier above.</summary>
        private static GameObject UpperCabinetPrefab(string prefab, float width, Palette m) =>
            FurnitureAsset(
                prefab,
                FurnitureKind.UPPER_CABINET,
                (new Vector3(0f, (UpperBottom + UpperTop) / 2f, 0f), new Vector3(width, UpperTop - UpperBottom, UpperDepth)),
                (new Vector3(0f, UpperTop, 0f), new Vector2(width, UpperDepth)),
                root =>
                {
                    var face = Face(UpperDepth);
                    Cube(root, "Body", new Vector3(0f, (UpperBottom + TierSplit) / 2f, DoorThickness / 2f), new Vector3(width, TierSplit - UpperBottom, UpperDepth - DoorThickness), m.Wood);
                    DoorRow(root, "Door", width, UpperBottom + DoorGap, TierSplit - DoorGap, face, -1f, UpperBottom + UpperPullRise, CabinetPullLength, m);
                    GlassTier(root, "Glass", width, UpperDepth, TierSplit, UpperTop, m);
                });

        /// <summary>
        /// Rule 3.18.4.3: the island: a thick stone top that falls to the floor at both ends, overhanging 0.35 m on the south (local -z)
        /// side over panelled faces, drawers over doors on the north face, and a prep sink under a gooseneck faucet. The collider covers
        /// the whole counter footprint.
        /// </summary>
        private static GameObject IslandPrefab(Palette m) =>
            FurnitureAsset(
                "KitchenIsland",
                FurnitureKind.ISLAND,
                (new Vector3(0f, BaseHeight / 2f, 0f), new Vector3(IslandLength, BaseHeight, IslandDepth)),
                (new Vector3(0f, BaseHeight, 0f), new Vector2(IslandLength, IslandDepth)),
                root =>
                {
                    var bodyTop = BaseHeight - IslandTop;
                    var inner = IslandLength - (2f * IslandTop);
                    var south = (-IslandDepth / 2f) + IslandOverhang;
                    var north = (IslandDepth / 2f) - DoorThickness;
                    Cube(root, "Body", new Vector3(0f, bodyTop / 2f, (south + north) / 2f), new Vector3(inner, bodyTop, north - south), m.Wood);
                    Cube(root, "Counter", new Vector3(0f, BaseHeight - (IslandTop / 2f), 0f), new Vector3(IslandLength, IslandTop, IslandDepth), m.Stone);
                    foreach (var (name, sign) in new[] { ("West", -1f), ("East", 1f) })
                    {
                        Cube(root, $"Waterfall{name}", new Vector3(sign * (IslandLength - IslandTop) / 2f, bodyTop / 2f, 0f), new Vector3(IslandTop, bodyTop, IslandDepth), m.Stone);
                    }

                    BaseFronts(root, "North", inner, bodyTop, north, 1f, m);

                    // The seating side under the overhang: plain panels over a toe kick.
                    Cube(root, "SouthToeKick", new Vector3(0f, ToeKick / 2f, south - (SkinThickness / 2f)), new Vector3(inner, ToeKick, SkinThickness), m.Soot);
                    var panels = Count(inner, PanelTargetWidth);
                    var each = inner / panels;
                    for (var i = 0; i < panels; i++)
                    {
                        Shaker(root, $"SouthPanel{i + 1}", (-inner / 2f) + (each * (i + 0.5f)), ToeKick, bodyTop - DoorTopGap, each - DoorGap, south, -1f, m.DarkWood);
                    }

                    Cube(root, "PrepBasin", new Vector3(PrepX, BaseHeight + (SkinThickness / 2f), PrepZ), new Vector3(0.55f, SkinThickness, 0.42f), m.Soot);
                    Faucet(root, "PrepFaucet", PrepX, BaseHeight, PrepZ + PrepFaucetSetback, PrepZ, FaucetHeight, m.Steel);
                });

        /// <summary>Rule 3.18.4.4: the round table, a thick disc top on a turned pedestal with a collar, a plinth and a round foot; the hair lies on the top.</summary>
        private static GameObject TablePrefab(Palette m) =>
            FurnitureAsset(
                "KitchenTable",
                FurnitureKind.ROUND_TABLE,
                (new Vector3(0f, TableHeight / 2f, 0f), new Vector3(TableDiameter, TableHeight, TableDiameter)),
                (new Vector3(0f, TableHeight, 0f), new Vector2(TableDiameter, TableDiameter)),
                root =>
                {
                    var under = TableHeight - TableTop;
                    Cylinder(root, "Top", new Vector3(0f, under + (TableTop / 2f), 0f), TableDiameter, TableTop, m.Wood);
                    Cylinder(root, "Apron", new Vector3(0f, under - 0.04f, 0f), TableDiameter * 0.8f, 0.08f, m.DarkWood);
                    Cylinder(root, "Collar", new Vector3(0f, under - 0.13f, 0f), 0.4f, 0.1f, m.Wood);
                    Cylinder(root, "Pedestal", new Vector3(0f, 0.12f + ((under - 0.3f) / 2f), 0f), 0.28f, under - 0.3f, m.Wood);
                    Cylinder(root, "Plinth", new Vector3(0f, 0.09f, 0f), 0.6f, 0.06f, m.DarkWood);
                    Cylinder(root, "Foot", new Vector3(0f, 0.03f, 0f), 0.9f, 0.06f, m.Wood);
                });

        /// <summary>Rule 3.18.4.5: a tall steel stock pot with a lid, a knob and two side handles; its origin is its bottom's center.</summary>
        private static GameObject PotPrefab(Palette m) =>
            DecorAsset("KitchenPot", DecorKind.DISHWARE, root =>
            {
                Cylinder(root, "Body", new Vector3(0f, 0.13f, 0f), 0.26f, 0.26f, m.Steel);
                Cylinder(root, "Lid", new Vector3(0f, 0.266f, 0f), 0.27f, 0.012f, m.Steel);
                Cylinder(root, "LidKnob", new Vector3(0f, 0.287f, 0f), 0.04f, 0.03f, m.Soot);
                Cube(root, "HandleWest", new Vector3(-0.155f, 0.22f, 0f), new Vector3(0.05f, 0.02f, 0.03f), m.Soot);
                Cube(root, "HandleEast", new Vector3(0.155f, 0.22f, 0f), new Vector3(0.05f, 0.02f, 0.03f), m.Soot);
            });

        /// <summary>Rule 3.18.4.5: a dark pan with a wooden handle pointing east; its origin is its bottom's center.</summary>
        private static GameObject PanPrefab(Palette m) =>
            DecorAsset("KitchenPan", DecorKind.DISHWARE, root =>
            {
                Cylinder(root, "Body", new Vector3(0f, 0.025f, 0f), 0.28f, 0.05f, m.Soot);
                Cube(root, "Handle", new Vector3(0.265f, 0.04f, 0f), new Vector3(0.25f, 0.025f, 0.035f), m.DarkWood);
            });

        /// <summary>Rule 3.18.4.6: a coffee maker, a base, a back tower, a brew head and a glass carafe.</summary>
        private static GameObject CoffeeMakerPrefab(Palette m) =>
            DecorAsset("KitchenCoffeeMaker", DecorKind.COFFEE_MAKER, root =>
            {
                Cube(root, "Base", new Vector3(0f, 0.015f, 0f), new Vector3(0.24f, 0.03f, 0.28f), m.Soot);
                Cube(root, "Tower", new Vector3(0f, 0.19f, 0.09f), new Vector3(0.24f, 0.38f, 0.1f), m.Soot);
                Cube(root, "Head", new Vector3(0f, 0.35f, -0.01f), new Vector3(0.24f, 0.06f, 0.26f), m.Soot);
                Cylinder(root, "Carafe", new Vector3(0f, 0.11f, -0.04f), 0.14f, 0.16f, m.Glass);
            });

        /// <summary>Rule 3.18.4.6: three ceramic canisters of falling height with wooden lids.</summary>
        private static GameObject CanisterSetPrefab(Palette m) =>
            DecorAsset("KitchenCanisterSet", DecorKind.CANISTER_SET, root =>
            {
                foreach (var (name, x, diameter, height) in new[] { ("Large", -0.16f, 0.14f, 0.26f), ("Medium", 0f, 0.12f, 0.21f), ("Small", 0.14f, 0.1f, 0.16f) })
                {
                    Cylinder(root, $"Canister{name}", new Vector3(x, height / 2f, 0f), diameter, height, m.Frame);
                    Cylinder(root, $"Lid{name}", new Vector3(x, height + 0.01f, 0f), diameter + 0.01f, 0.02f, m.DarkWood);
                }
            });

        /// <summary>Rule 3.18.4.6: a wooden bowl holding four pieces of fruit.</summary>
        private static GameObject FruitBowlPrefab(Palette m) =>
            DecorAsset("KitchenFruitBowl", DecorKind.FRUIT_BOWL, root =>
            {
                Cylinder(root, "Bowl", new Vector3(0f, 0.04f, 0f), 0.3f, 0.08f, m.Wood);
                var fruit = new[] { (-0.06f, -0.04f, m.Foliage), (0.06f, -0.03f, m.Orange), (0f, 0.06f, m.Orange), (0.01f, 0f, m.Foliage) };
                for (var i = 0; i < fruit.Length; i++)
                {
                    var y = i == fruit.Length - 1 ? 0.15f : 0.11f;
                    PlaygroundBuilder.Part(PrimitiveType.Sphere, $"Fruit{i + 1}", root, new Vector3(fruit[i].Item1, y, fruit[i].Item2), Vector3.one * 0.08f, fruit[i].Item3);
                }
            });

        /// <summary>Rule 3.18.4.6: the runner rug under the island and its stools, one thin slab of cloth on the floor.</summary>
        private static GameObject RunnerPrefab(Palette m) =>
            DecorAsset("KitchenRunner", DecorKind.CARPET, root =>
                Cube(root, "Rug", new Vector3(0f, RugThickness / 2f, 0f), new Vector3(RunnerWidth, RugThickness, RunnerLength), m.Fabric));

        /// <summary>
        /// Rule 3.18.4.7: the linear chandelier; its origin is the ceiling point over its center. A steel frame 2.8 by 0.5 m and 0.4 m
        /// tall, its bottom at 2.3 m, hangs on four rods from ceiling canopies; three rails inside it carry rows of glass drops on
        /// strands, arched longest at the middle, with neither collider nor shadow; three glowing bulbs on the middle row each hold a
        /// warm point light of range 5 and intensity 2 with no shadows.
        /// </summary>
        private static GameObject ChandelierPrefab(Palette m) =>
            DecorAsset("KitchenIslandChandelier", DecorKind.KITCHEN_CHANDELIER, root =>
            {
                var bottom = ChandelierBottom - Height;
                var top = bottom + ChandelierFrameHeight;
                var halfLength = ChandelierLength / 2f;
                var halfWidth = ChandelierWidth / 2f;
                var bar = ChandelierBar;
                var center = (bottom + top) / 2f;
                foreach (var (level, y) in new[] { ("Bottom", bottom + (bar / 2f)), ("Top", top - (bar / 2f)) })
                {
                    Cube(root, $"Frame{level}North", new Vector3(0f, y, halfWidth - (bar / 2f)), new Vector3(ChandelierLength, bar, bar), m.Steel);
                    Cube(root, $"Frame{level}South", new Vector3(0f, y, -halfWidth + (bar / 2f)), new Vector3(ChandelierLength, bar, bar), m.Steel);
                    Cube(root, $"Frame{level}West", new Vector3(-halfLength + (bar / 2f), y, 0f), new Vector3(bar, bar, ChandelierWidth - (2f * bar)), m.Steel);
                    Cube(root, $"Frame{level}East", new Vector3(halfLength - (bar / 2f), y, 0f), new Vector3(bar, bar, ChandelierWidth - (2f * bar)), m.Steel);
                }

                Cube(root, "FrameSpine", new Vector3(0f, top - (bar / 2f), 0f), new Vector3(ChandelierLength - (2f * bar), bar, bar), m.Steel);
                var post = new Vector3(bar, ChandelierFrameHeight - (2f * bar), bar);
                var corner = 1;
                foreach (var sx in new[] { -1f, 1f })
                {
                    foreach (var sz in new[] { -1f, 1f })
                    {
                        Cube(root, $"FramePost{corner++}", new Vector3(sx * (halfLength - (bar / 2f)), center, sz * (halfWidth - (bar / 2f))), post, m.Steel);
                    }
                }

                var rod = -top - CanopyThickness;
                for (var i = 0; i < RodX.Length; i++)
                {
                    Cylinder(root, $"Canopy{i + 1}", new Vector3(RodX[i], -CanopyThickness / 2f, 0f), CanopyDiameter, CanopyThickness, m.Steel);
                    Cylinder(root, $"Rod{i + 1}", new Vector3(RodX[i], top + (rod / 2f), 0f), RodDiameter, rod, m.Steel);
                }

                var railY = top - bar - StrandThickness;
                var count = Mathf.RoundToInt((ChandelierLength - (2f * CrystalMargin)) / CrystalPitch) + 1;
                for (var r = 0; r < CrystalRowZ.Length; r++)
                {
                    var z = CrystalRowZ[r];
                    var middle = r == CrystalRowZ.Length / 2;
                    Cube(root, $"DropRail{r + 1}", new Vector3(0f, railY, z), new Vector3(ChandelierLength - (2f * bar), 2f * StrandThickness, 2f * StrandThickness), m.Steel);
                    for (var i = 0; i < count; i++)
                    {
                        var x = -halfLength + CrystalMargin + (i * CrystalPitch);
                        if (middle && ChandelierLightX.Any(light => Mathf.Abs(light - x) < CrystalPitch / 2f))
                        {
                            continue;
                        }

                        var arch = Mathf.Sin(Mathf.PI * i / (count - 1)) * (middle ? 1f : OuterRowDrop);
                        var strand = StrandShortest + ((StrandLongest - StrandShortest) * arch);
                        NoShadow(Cube(root, $"Strand{r + 1}_{i + 1:00}", new Vector3(x, railY - (strand / 2f), z), new Vector3(StrandThickness, strand, StrandThickness), m.Glass));
                        var crystal = Cube(root, $"Crystal{r + 1}_{i + 1:00}", new Vector3(x, railY - strand - (CrystalSize * 0.7f), z), Vector3.one * CrystalSize, m.Glass);
                        crystal.transform.localRotation = Quaternion.Euler(45f, 0f, 45f);
                        NoShadow(crystal);
                    }
                }

                for (var i = 0; i < ChandelierLightX.Length; i++)
                {
                    var spot = new Vector3(ChandelierLightX[i], center, 0f);
                    PlaygroundBuilder.Glow(PlaygroundBuilder.Part(PrimitiveType.Sphere, $"Bulb{i + 1}", root, spot, Vector3.one * BulbDiameter, m.Emissive));
                    PlaygroundBuilder.AddLight(root, spot, LightType.Point, ChandelierLightRange, ChandelierLightIntensity, LightShadows.None);
                }
            });

        /// <summary>
        /// Rule 3.18.4.9: the wine cellar; its origin is the floor point at its footprint's center, its back walls at local +z (north)
        /// and +x (east). A full-height glass front in a black metal frame closes its south (local -z) and west (local -x) sides, the
        /// south front's middle bay a shut glass door under a transom with a steel pull on each face. Dark-wood racks fill the north and
        /// east walls from the floor to the crown's bottom, with standing bottles of three shapes in green, amber and red glass on every
        /// shelf. The bottles are batched into one mesh per glass and one for the foils, written to <c>Assets/Art/Generated/House</c>,
        /// so the cellar keeps under a hundred renderers. The collider encloses the whole room.
        /// </summary>
        private static GameObject WineCellarPrefab(Palette m) =>
            FurnitureAsset(
                "KitchenWineCellar",
                FurnitureKind.KITCHEN_WINE_CELLAR,
                (new Vector3(0f, Height / 2f, 0f), new Vector3(CellarWidth, Height, CellarDepth)),
                (new Vector3(0f, Height, 0f), new Vector2(CellarWidth, CellarDepth)),
                root =>
                {
                    var halfWidth = CellarWidth / 2f;
                    var halfDepth = CellarDepth / 2f;

                    // The fronts: the south one from the west corner to the east wall, the west one from the south corner to the north wall.
                    var south = Count(CellarWidth, CellarBayTarget);
                    GlassFront(root, "FrontSouth", true, -halfWidth, halfWidth, -halfDepth + (CellarFrame / 2f), south / 2, true, m);
                    GlassFront(root, "FrontWest", false, -halfDepth, halfDepth, -halfWidth + (CellarFrame / 2f), -1, false, m);

                    // The racks: the north one stops at the east one's front, which runs to the north wall.
                    var glass = BottleGlass.Select(_ => new List<CombineInstance>()).ToArray();
                    var foils = new List<CombineInstance>();
                    var cylinder = PrimitiveMesh(PrimitiveType.Cylinder);
                    var inner = -halfWidth + CellarFrame + RackInset;
                    var northEnd = halfWidth - RackGap - RackDepth;
                    var northRack = new Vector3((inner + northEnd) / 2f, 0f, halfDepth - RackGap - (RackDepth / 2f));
                    Rack(root, "RackNorth", northRack, 0f, northEnd - inner, 0, cylinder, glass, foils, m);
                    var eastStart = -halfDepth + CellarFrame + RackInset;
                    var eastEnd = halfDepth - RackGap;
                    var eastRack = new Vector3(halfWidth - RackGap - (RackDepth / 2f), 0f, (eastStart + eastEnd) / 2f);
                    Rack(root, "RackEast", eastRack, 90f, eastEnd - eastStart, 1, cylinder, glass, foils, m);

                    for (var i = 0; i < BottleGlass.Length; i++)
                    {
                        var name = BottleGlass[i].Name.Replace("Bottle", string.Empty);
                        Batch(root, $"Bottles{name}", $"KitchenWineCellarBottles{name}", glass[i], m.Bottles[i]);
                    }

                    Batch(root, "Foils", "KitchenWineCellarFoils", foils, m.Soot);
                });

        /// <summary>
        /// A full-height glass front from <paramref name="from"/> to <paramref name="to"/> along local x (<paramref name="alongX"/>) or z,
        /// centered on the plane at <paramref name="plane"/>: a black sill and head, posts about every 0.9 m (the first one skipped where
        /// another front already stands on the corner), a shadowless pane in each bay, and in bay <paramref name="doorBay"/> the shut door.
        /// </summary>
        private static void GlassFront(Transform root, string name, bool alongX, float from, float to, float plane, int doorBay, bool firstPost, Palette m)
        {
            Vector3 At(float along, float y) => alongX ? new Vector3(along, y, plane) : new Vector3(plane, y, along);
            Vector3 Size(float along, float height, float across) => alongX ? new Vector3(along, height, across) : new Vector3(across, height, along);

            var length = to - from;
            var middle = (from + to) / 2f;
            var frame = CellarFrame;
            Cube(root, $"{name}Sill", At(middle, frame / 2f), Size(length, frame, frame), m.Soot);
            Cube(root, $"{name}Head", At(middle, Height - (frame / 2f)), Size(length, frame, frame), m.Soot);

            var bays = Count(length, CellarBayTarget);
            var each = length / bays;
            for (var i = firstPost ? 0 : 1; i <= bays; i++)
            {
                var along = Mathf.Clamp(from + (i * each), from + (frame / 2f), to - (frame / 2f));
                Cube(root, $"{name}Post{i}", At(along, Height / 2f), Size(frame, Height - (2f * frame), frame), m.Soot);
            }

            for (var b = 0; b < bays; b++)
            {
                var a0 = Mathf.Max(from + (b * each) + (frame / 2f), from + frame);
                var a1 = Mathf.Min(from + ((b + 1) * each) - (frame / 2f), to - frame);
                var width = a1 - a0;
                var center = (a0 + a1) / 2f;
                if (b != doorBay)
                {
                    NoShadow(Cube(root, $"{name}Pane{b + 1}", At(center, Height / 2f), Size(width, Height - (2f * frame), CellarPane), m.Glass));
                    continue;
                }

                // The door: a pane under a transom bar at 8 ft and a pane above it, the leaf's stiles and rails, and a pull on each face.
                var head = HouseSideWalls.OpeningHeight;
                NoShadow(Cube(root, $"{name}DoorPane", At(center, (frame + head) / 2f), Size(width, head - frame, CellarPane), m.Glass));
                NoShadow(Cube(root, $"{name}TransomPane", At(center, (head + frame + Height - frame) / 2f), Size(width, Height - head - (2f * frame), CellarPane), m.Glass));
                Cube(root, $"{name}Transom", At(center, head + (frame / 2f)), Size(width, frame, frame), m.Soot);
                var stileHeight = head - frame;
                Cube(root, $"{name}DoorStileWest", At(a0 + (CellarDoorStile / 2f), frame + (stileHeight / 2f)), Size(CellarDoorStile, stileHeight, frame), m.Soot);
                Cube(root, $"{name}DoorStileEast", At(a1 - (CellarDoorStile / 2f), frame + (stileHeight / 2f)), Size(CellarDoorStile, stileHeight, frame), m.Soot);
                Cube(root, $"{name}DoorRailBottom", At(center, frame + (CellarDoorRail / 2f)), Size(width, CellarDoorRail, frame), m.Soot);
                Cube(root, $"{name}DoorRailTop", At(center, head - (CellarDoorStile / 2f)), Size(width, CellarDoorStile, frame), m.Soot);

                // The pulls stand on the latch stile, one on the kitchen face (-z) and one inside (+z); only the south front holds the door.
                var pullAlong = a1 - CellarPullInset;
                Pull(root, $"{name}DoorPullOutside", new Vector3(pullAlong, CellarPullY, plane - (frame / 2f)), -1f, false, CellarPullLength, m.Steel);
                Pull(root, $"{name}DoorPullInside", new Vector3(pullAlong, CellarPullY, plane + (frame / 2f)), 1f, false, CellarPullLength, m.Steel);
            }
        }

        /// <summary>
        /// A dark-wood rack <paramref name="length"/> long, its center on the floor at <paramref name="center"/> and turned
        /// <paramref name="yaw"/> so its back (local +z) is on the wall: a back panel, a plinth, a top board under the crown, a shelf at
        /// each of the eight levels, uprights about every 0.9 m, and a row of standing bottles in every bay of every level. Each bay's
        /// level holds one shape in one glass; <paramref name="offset"/> varies the pattern between racks.
        /// </summary>
        private static void Rack(Transform root, string name, Vector3 center, float yaw, float length, int offset, Mesh cylinder, List<CombineInstance>[] glass, List<CombineInstance> foils, Palette m)
        {
            var rack = new GameObject(name) { layer = root.gameObject.layer }.transform;
            rack.SetParent(root, false);
            rack.localPosition = center;
            rack.localRotation = Quaternion.Euler(0f, yaw, 0f);
            var half = length / 2f;
            var back = RackDepth / 2f;
            var front = RackDepth - RackBoard;
            var frontZ = -RackBoard / 2f;
            Cube(rack, "Back", new Vector3(0f, RackTop / 2f, back - (RackBoard / 2f)), new Vector3(length, RackTop, RackBoard), m.DarkWood);
            Cube(rack, "Plinth", new Vector3(0f, RackPlinth / 2f, frontZ), new Vector3(length, RackPlinth, front), m.DarkWood);
            Cube(rack, "Top", new Vector3(0f, RackTop - (RackBoard / 2f), frontZ), new Vector3(length, RackBoard, front), m.DarkWood);

            var pitch = (RackTop - RackBoard - RackPlinth) / RackLevels;
            for (var k = 1; k < RackLevels; k++)
            {
                Cube(rack, $"Shelf{k}", new Vector3(0f, RackPlinth + (k * pitch) - (RackBoard / 2f), frontZ), new Vector3(length, RackBoard, front), m.DarkWood);
            }

            var bays = Count(length, RackBayTarget);
            var each = length / bays;
            var uprightHeight = RackTop - RackBoard - RackPlinth;
            for (var i = 0; i <= bays; i++)
            {
                var x = Mathf.Clamp(-half + (i * each), -half + (RackBoard / 2f), half - (RackBoard / 2f));
                Cube(rack, $"Upright{i}", new Vector3(x, RackPlinth + (uprightHeight / 2f), frontZ), new Vector3(RackBoard, uprightHeight, front), m.DarkWood);
            }

            var toRoot = Matrix4x4.TRS(rack.localPosition, rack.localRotation, Vector3.one);
            var count = Mathf.FloorToInt((each - RackBoard) / BottlePitch);
            for (var b = 0; b < bays; b++)
            {
                var bayCenter = -half + ((b + 0.5f) * each);
                for (var k = 0; k < RackLevels; k++)
                {
                    var shape = BottleShapes[(b + (2 * k) + offset) % BottleShapes.Length];
                    var bottles = glass[(b + k + offset) % glass.Length];
                    var floor = RackPlinth + (k * pitch);
                    for (var i = 0; i < count; i++)
                    {
                        var x = bayCenter + ((i - ((count - 1) / 2f)) * BottlePitch);
                        var y = floor;
                        Bottle(bottles, cylinder, toRoot, x, ref y, frontZ, shape.BodyDiameter, shape.BodyHeight);
                        Bottle(bottles, cylinder, toRoot, x, ref y, frontZ, shape.ShoulderDiameter, shape.ShoulderHeight);
                        Bottle(bottles, cylinder, toRoot, x, ref y, frontZ, shape.NeckDiameter, shape.NeckHeight - FoilLength);
                        Bottle(foils, cylinder, toRoot, x, ref y, frontZ, shape.NeckDiameter * FoilFlare, FoilLength);
                    }
                }
            }
        }

        /// <summary>Adds one standing cylinder of a bottle, from <paramref name="y"/> up by <paramref name="height"/>, and moves <paramref name="y"/> to its top.</summary>
        private static void Bottle(List<CombineInstance> parts, Mesh cylinder, Matrix4x4 toRoot, float x, ref float y, float z, float diameter, float height)
        {
            var local = Matrix4x4.TRS(new Vector3(x, y + (height / 2f), z), Quaternion.identity, new Vector3(diameter, height / 2f, diameter));
            parts.Add(new CombineInstance { mesh = cylinder, transform = toRoot * local });
            y += height;
        }

        /// <summary>
        /// A collider-less child <paramref name="name"/> rendering <paramref name="parts"/> merged into one mesh, written to
        /// <c>Assets/Art/Generated/House/&lt;asset&gt;.asset</c> and refilled in place on a rebuild so the prefab's reference keeps its GUID.
        /// </summary>
        private static void Batch(Transform root, string name, string asset, List<CombineInstance> parts, Material material)
        {
            EnsureFolder(HouseBuilder.GeneratedFolder);
            var path = $"{HouseBuilder.GeneratedFolder}/{asset}.asset";
            var mesh = AssetDatabase.LoadAssetAtPath<Mesh>(path);
            if (mesh == null)
            {
                mesh = new Mesh();
                AssetDatabase.CreateAsset(mesh, path);
            }

            mesh.Clear();
            mesh.name = asset;
            mesh.indexFormat = IndexFormat.UInt32;
            mesh.CombineMeshes(parts.ToArray(), true, true);
            mesh.RecalculateBounds();
            EditorUtility.SetDirty(mesh);

            var batch = new GameObject(name) { layer = root.gameObject.layer };
            batch.transform.SetParent(root, false);
            batch.AddComponent<MeshFilter>().sharedMesh = mesh;
            batch.AddComponent<MeshRenderer>().sharedMaterial = material;
        }

        /// <summary>The built-in mesh of a primitive, read from a throwaway instance.</summary>
        private static Mesh PrimitiveMesh(PrimitiveType type)
        {
            var probe = GameObject.CreatePrimitive(type);
            try
            {
                return probe.GetComponent<MeshFilter>().sharedMesh;
            }
            finally
            {
                Object.DestroyImmediate(probe);
            }
        }

        /// <summary>Creates <paramref name="folder"/> and its parents in the asset database.</summary>
        private static void EnsureFolder(string folder)
        {
            if (AssetDatabase.IsValidFolder(folder))
            {
                return;
            }

            var slash = folder.LastIndexOf('/');
            var parent = folder.Substring(0, slash);
            EnsureFolder(parent);
            AssetDatabase.CreateFolder(parent, folder.Substring(slash + 1));
        }

        /// <summary>A base cabinet's wood body behind its fronts, its back at local +z against the wall.</summary>
        private static void BaseBody(Transform root, float width, Palette m) =>
            Cube(root, "Body", new Vector3(0f, BodyHeight / 2f, DoorThickness / 2f), new Vector3(width, BodyHeight, BaseDepth - DoorThickness), m.Wood);

        /// <summary>A stone counter slab named <paramref name="name"/> centered on local x <paramref name="x"/>, from local z <paramref name="z0"/> to <paramref name="z1"/>.</summary>
        private static void Counter(Transform root, string name, float x, float width, float z0, float z1, Palette m) =>
            Cube(root, name, new Vector3(x, BodyHeight + (CounterThickness / 2f), (z0 + z1) / 2f), new Vector3(width, CounterThickness, z1 - z0), m.Stone);

        /// <summary>A tall column's wood body to 2.4384 m and its dark toe kick, its back at local +z against the wall.</summary>
        private static void TallBody(Transform root, float width, float depth, Palette m)
        {
            Cube(root, "Body", new Vector3(0f, TallHeight / 2f, DoorThickness / 2f), new Vector3(width, TallHeight, depth - DoorThickness), m.Wood);
            Cube(root, "ToeKick", new Vector3(0f, ToeKick / 2f, Face(depth) - (SkinThickness / 2f)), new Vector3(width, ToeKick, SkinThickness), m.Soot);
        }

        /// <summary>
        /// A bank of fronts across <paramref name="width"/>, centered on local x 0, on the body face at local z <paramref name="face"/>,
        /// standing out toward <paramref name="outward"/>: a dark toe kick, a row of drawers under <paramref name="top"/> with centered
        /// bar pulls, and panelled doors below with pulls at their meeting edges.
        /// </summary>
        private static void BaseFronts(Transform root, string prefix, float width, float top, float face, float outward, Palette m)
        {
            Cube(root, $"{prefix}ToeKick", new Vector3(0f, ToeKick / 2f, face + (outward * SkinThickness / 2f)), new Vector3(width, ToeKick, SkinThickness), m.Soot);
            var drawerTop = top - DoorTopGap;
            var drawerBottom = drawerTop - DrawerHeight;
            var doorTop = drawerBottom - DoorGap;
            var count = Count(width, DoorTargetWidth);
            var each = width / count;
            var surface = FrontSurface(face, outward);
            for (var i = 0; i < count; i++)
            {
                var x = (-width / 2f) + (each * (i + 0.5f));
                Shaker(root, $"{prefix}Drawer{i + 1}", x, drawerBottom, drawerTop, each - DoorGap, face, outward, m.DarkWood);
                Pull(root, $"{prefix}DrawerPull{i + 1}", new Vector3(x, (drawerBottom + drawerTop) / 2f, surface), outward, true, DrawerPullLength, m.Steel);
            }

            DoorRow(root, $"{prefix}Door", width, ToeKick, doorTop, face, outward, doorTop - DoorPullDrop, CabinetPullLength, m);
        }

        /// <summary>
        /// A row of panelled doors about 0.6 m wide across <paramref name="width"/>, from <paramref name="y0"/> to <paramref name="y1"/>, on
        /// the face at local z <paramref name="face"/>, standing out toward <paramref name="outward"/>; each pair's vertical pulls sit at
        /// their meeting edges, centered at <paramref name="pullY"/>.
        /// </summary>
        private static void DoorRow(Transform root, string prefix, float width, float y0, float y1, float face, float outward, float pullY, float pullLength, Palette m)
        {
            var count = Count(width, DoorTargetWidth);
            var each = width / count;
            var surface = FrontSurface(face, outward);
            for (var i = 0; i < count; i++)
            {
                var x = (-width / 2f) + (each * (i + 0.5f));
                Shaker(root, $"{prefix}{i + 1}", x, y0, y1, each - DoorGap, face, outward, m.DarkWood);
                Pull(root, $"{prefix}Pull{i + 1}", new Vector3(MeetingEdge(x, each, i, count), pullY, surface), outward, false, pullLength, m.Steel);
            }
        }

        /// <summary>
        /// A glass-fronted cabinet tier from <paramref name="y0"/> to <paramref name="y1"/>, <paramref name="depth"/> deep with its back
        /// at local +z: a wood case with a shelf, white plates and bowls on the floor and the shelf, and glass doors with small pulls.
        /// </summary>
        private static void GlassTier(Transform root, string prefix, float width, float depth, float y0, float y1, Palette m)
        {
            var back = depth / 2f;
            var face = Face(depth);
            var inner = back - face;
            var midZ = (back + face) / 2f;
            var height = y1 - y0;
            var midY = (y0 + y1) / 2f;
            Cube(root, $"{prefix}CaseBack", new Vector3(0f, midY, back - (BoardThickness / 2f)), new Vector3(width, height, BoardThickness), m.Wood);
            Cube(root, $"{prefix}CaseFloor", new Vector3(0f, y0 + (BoardThickness / 2f), midZ), new Vector3(width, BoardThickness, inner), m.Wood);
            Cube(root, $"{prefix}CaseTop", new Vector3(0f, y1 - (BoardThickness / 2f), midZ), new Vector3(width, BoardThickness, inner), m.Wood);
            Cube(root, $"{prefix}CaseWest", new Vector3((-width / 2f) + (BoardThickness / 2f), midY, midZ), new Vector3(BoardThickness, height, inner), m.Wood);
            Cube(root, $"{prefix}CaseEast", new Vector3((width / 2f) - (BoardThickness / 2f), midY, midZ), new Vector3(BoardThickness, height, inner), m.Wood);
            Cube(root, $"{prefix}Shelf", new Vector3(0f, midY, midZ), new Vector3(width - (2f * BoardThickness), ShelfThickness, inner - BoardThickness), m.Wood);

            var count = Count(width, DoorTargetWidth);
            var each = width / count;
            for (var i = 0; i < count; i++)
            {
                var x = (-width / 2f) + (each * (i + 0.5f));
                GlassDoor(root, $"{prefix}Door{i + 1}", x, y0 + DoorGap, y1 - DoorGap, each - DoorGap, face, m);
                Pull(root, $"{prefix}Knob{i + 1}", new Vector3(MeetingEdge(x, each, i, count), y0 + UpperPullRise, face - DoorThickness), -1f, false, KnobPullLength, m.Steel);
                Cylinder(root, $"{prefix}Plates{i + 1}", new Vector3(x, y0 + BoardThickness + (PlateStack / 2f), midZ), PlateDiameter, PlateStack, m.Frame);
                Cylinder(root, $"{prefix}Bowls{i + 1}", new Vector3(x, midY + (ShelfThickness / 2f) + (PlateStack / 2f), midZ), PlateDiameter * 0.75f, PlateStack, m.Frame);
            }
        }

        /// <summary>A glass door facing local -z on the face at <paramref name="face"/>: a wood frame and a center muntin around a pane with no shadow.</summary>
        private static void GlassDoor(Transform root, string name, float x, float y0, float y1, float width, float face, Palette m)
        {
            var y = (y0 + y1) / 2f;
            var height = y1 - y0;
            var z = face - (DoorThickness / 2f);
            Cube(root, $"{name}RailTop", new Vector3(x, y1 - (Stile / 2f), z), new Vector3(width, Stile, DoorThickness), m.DarkWood);
            Cube(root, $"{name}RailBottom", new Vector3(x, y0 + (Stile / 2f), z), new Vector3(width, Stile, DoorThickness), m.DarkWood);
            Cube(root, $"{name}StileWest", new Vector3(x - (width / 2f) + (Stile / 2f), y, z), new Vector3(Stile, height - (2f * Stile), DoorThickness), m.DarkWood);
            Cube(root, $"{name}StileEast", new Vector3(x + (width / 2f) - (Stile / 2f), y, z), new Vector3(Stile, height - (2f * Stile), DoorThickness), m.DarkWood);
            Cube(root, $"{name}Muntin", new Vector3(x, y, z), new Vector3(width - (2f * Stile), Stile / 2f, DoorThickness), m.DarkWood);
            NoShadow(Cube(root, $"{name}Pane", new Vector3(x, y, z), new Vector3(width - Stile, height - Stile, SkinThickness), m.Glass));
        }

        /// <summary>
        /// A panelled (shaker) front: a slab from <paramref name="y0"/> to <paramref name="y1"/> on the face at local z
        /// <paramref name="face"/>, framed by two rails and two stiles standing proud of it toward <paramref name="outward"/>.
        /// </summary>
        private static void Shaker(Transform root, string name, float x, float y0, float y1, float width, float face, float outward, Material wood)
        {
            var height = y1 - y0;
            var y = (y0 + y1) / 2f;
            Cube(root, name, new Vector3(x, y, face + (outward * DoorThickness / 2f)), new Vector3(width, height, DoorThickness), wood);
            var rail = Mathf.Min(Stile, Mathf.Min(width, height) / 4f);
            var z = face + (outward * (DoorThickness + (RailProud / 2f)));
            Cube(root, $"{name}RailTop", new Vector3(x, y1 - (rail / 2f), z), new Vector3(width, rail, RailProud), wood);
            Cube(root, $"{name}RailBottom", new Vector3(x, y0 + (rail / 2f), z), new Vector3(width, rail, RailProud), wood);
            Cube(root, $"{name}StileWest", new Vector3(x - (width / 2f) + (rail / 2f), y, z), new Vector3(rail, height - (2f * rail), RailProud), wood);
            Cube(root, $"{name}StileEast", new Vector3(x + (width / 2f) - (rail / 2f), y, z), new Vector3(rail, height - (2f * rail), RailProud), wood);
        }

        /// <summary>
        /// A steel bar pull of <paramref name="length"/>, horizontal or vertical, centered at <paramref name="at"/> whose z is the surface it
        /// stands on: two posts out toward <paramref name="outward"/> and the bar across their ends.
        /// </summary>
        private static void Pull(Transform root, string name, Vector3 at, float outward, bool horizontal, float length, Material steel)
        {
            var along = horizontal ? Vector3.right : Vector3.up;
            var offset = along * ((length / 2f) - PullThickness);
            var postOut = new Vector3(0f, 0f, outward * PullStandoff / 2f);
            var post = new Vector3(PullThickness * 0.75f, PullThickness * 0.75f, PullStandoff);
            Cube(root, $"{name}PostA", at - offset + postOut, post, steel);
            Cube(root, $"{name}PostB", at + offset + postOut, post, steel);
            var bar = horizontal ? new Vector3(length, PullThickness, PullThickness) : new Vector3(PullThickness, length, PullThickness);
            Cube(root, name, at + new Vector3(0f, 0f, outward * (PullStandoff + (PullThickness / 2f))), bar, steel);
        }

        /// <summary>A pull's x near the edge where door <paramref name="i"/> meets its pair, or near its free edge for the last odd door.</summary>
        private static float MeetingEdge(float x, float each, int i, int count)
        {
            var edge = i % 2 == 0 && i < count - 1 ? 1f : -1f;
            return x + (edge * ((each / 2f) - PullInset));
        }

        /// <summary>How many fronts of about <paramref name="target"/> fit across <paramref name="width"/>, at least one.</summary>
        private static int Count(float width, float target) => Mathf.Max(1, Mathf.RoundToInt(width / target));

        /// <summary>The local z of a body's front face for a piece <paramref name="depth"/> deep with its back at +z, its doors in front of it.</summary>
        private static float Face(float depth) => (-depth / 2f) + DoorThickness;

        /// <summary>The local z of a panelled front's rails, where its pulls stand.</summary>
        private static float FrontSurface(float face, float outward) => face + (outward * (DoorThickness + RailProud));

        /// <summary>
        /// A bridge faucet behind the basin: two posts with cross handles on a bridge bar at local z <paramref name="baseZ"/>, and a
        /// gooseneck rising from the bridge's center to a spout over <paramref name="spoutZ"/>.
        /// </summary>
        private static void BridgeFaucet(Transform root, float baseZ, float spoutZ, Material steel)
        {
            var bridgeY = BaseHeight + (BridgePostHeight * 0.6f);
            foreach (var (name, sign) in new[] { ("West", -1f), ("East", 1f) })
            {
                var x = sign * BridgeHalfSpan;
                Cylinder(root, $"Faucet{name}Post", new Vector3(x, BaseHeight + (BridgePostHeight / 2f), baseZ), FaucetBar, BridgePostHeight, steel);
                var handleY = BaseHeight + BridgePostHeight + (FaucetBar / 4f);
                Cube(root, $"Faucet{name}HandleX", new Vector3(x, handleY, baseZ), new Vector3(HandleSpan, FaucetBar / 2f, FaucetBar / 2f), steel);
                Cube(root, $"Faucet{name}HandleZ", new Vector3(x, handleY, baseZ), new Vector3(FaucetBar / 2f, FaucetBar / 2f, HandleSpan), steel);
            }

            Cube(root, "FaucetBridge", new Vector3(0f, bridgeY, baseZ), new Vector3(2f * BridgeHalfSpan, FaucetBar, FaucetBar), steel);
            Faucet(root, "Faucet", 0f, bridgeY, baseZ, spoutZ, BridgeRiser, steel);
        }

        /// <summary>A gooseneck: a post at <paramref name="postZ"/> rising <paramref name="height"/> from <paramref name="baseY"/>, an arm reaching over the basin and a spout at <paramref name="spoutZ"/>.</summary>
        private static void Faucet(Transform root, string prefix, float x, float baseY, float postZ, float spoutZ, float height, Material steel)
        {
            Cylinder(root, $"{prefix}Riser", new Vector3(x, baseY + (height / 2f), postZ), FaucetBar, height, steel);
            Cube(root, $"{prefix}Arm", new Vector3(x, baseY + height, (postZ + spoutZ) / 2f), new Vector3(FaucetBar, FaucetBar, Mathf.Abs(postZ - spoutZ) + FaucetBar), steel);
            Cube(root, $"{prefix}Spout", new Vector3(x, baseY + height - 0.05f, spoutZ), new Vector3(FaucetBar, 0.1f, FaucetBar), steel);
        }

        /// <summary>A base piece's collider: the body and the counter's overhang, from the wall at local +z to the counter's front edge.</summary>
        private static (Vector3 Center, Vector3 Size) BaseCollider(float width) =>
            (new Vector3(0f, BaseHeight / 2f, -CounterOverhang / 2f), new Vector3(width, BaseHeight, BaseDepth + CounterOverhang));

        private static (Vector3 Center, Vector2 Size) CounterTop(float width) =>
            (new Vector3(0f, BaseHeight, -CounterOverhang / 2f), new Vector2(width, BaseDepth + CounterOverhang));

        private static (Vector3 Center, Vector3 Size) TallCollider(float width) =>
            (new Vector3(0f, TallHeight / 2f, 0f), new Vector3(width, TallHeight, BaseDepth));

        private static (Vector3 Center, Vector2 Size) TallTop(float width) =>
            (new Vector3(0f, TallHeight, 0f), new Vector2(width, BaseDepth));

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
                return SavePrefab(root);
            }
            finally
            {
                Object.DestroyImmediate(root);
            }
        }

        /// <summary>Writes <c>Assets/Prefabs/House/&lt;name&gt;.prefab</c>: a static, collider-less root holding <c>DecorAuthoring</c> of its kind in the kitchen.</summary>
        private static GameObject DecorAsset(string name, DecorKind kind, System.Action<Transform> parts)
        {
            var root = new GameObject(name);
            try
            {
                root.AddComponent<DecorAuthoring>().Configure(kind, Room);
                parts(root.transform);
                return SavePrefab(root);
            }
            finally
            {
                Object.DestroyImmediate(root);
            }
        }

        private static GameObject SavePrefab(GameObject root)
        {
            foreach (var t in root.GetComponentsInChildren<Transform>(true))
            {
                t.gameObject.isStatic = true;
            }

            Directory.CreateDirectory(PrefabFolder);
            return PrefabUtility.SaveAsPrefabAsset(root, $"{PrefabFolder}/{root.name}.prefab");
        }

        /// <summary>A prefab another builder writes, loaded as it is.</summary>
        private static GameObject Existing(string path)
        {
            var prefab = AssetDatabase.LoadAssetAtPath<GameObject>(path);
            if (prefab == null)
            {
                throw new System.InvalidOperationException($"{path} is missing; rebuild the house's Great Room furniture first.");
            }

            return prefab;
        }

        private static Renderer Cube(Transform root, string name, Vector3 center, Vector3 size, Material material) =>
            PlaygroundBuilder.Part(PrimitiveType.Cube, name, root, center, size, material);

        /// <summary>A cylinder of <paramref name="diameter"/> and <paramref name="height"/>; the primitive is 2 units tall, so its y scale is half the height.</summary>
        private static Renderer Cylinder(Transform root, string name, Vector3 center, float diameter, float height, Material material) =>
            PlaygroundBuilder.Part(PrimitiveType.Cylinder, name, root, center, new Vector3(diameter, height / 2f, diameter), material);

        /// <summary>Rule 3.18.4.7: a crystal drop or its strand casts no shadow.</summary>
        private static void NoShadow(Renderer renderer) => renderer.shadowCastingMode = ShadowCastingMode.Off;

        /// <summary>
        /// A window from <paramref name="x0"/> to <paramref name="x1"/> and <paramref name="sill"/> to <paramref name="head"/> on the wall
        /// plane at <paramref name="z"/>: a glass pane with no collider or shadow, the solid <c>Opening</c> stop, and a frame of sill,
        /// head, two jambs, three mullions and a transom, casting shadows with no collider (rule 3.4.4).
        /// </summary>
        private static void Window(Transform parent, string name, float x0, float x1, float sill, float head, float z)
        {
            var window = new GameObject(name) { layer = PlaygroundBuilder.EnvironmentLayer };
            window.transform.SetParent(parent, false);
            window.transform.localPosition = new Vector3((x0 + x1) / 2f, (sill + head) / 2f, z);
            var width = x1 - x0;
            var height = head - sill;
            var glass = PlaygroundBuilder.Part(PrimitiveType.Cube, "Glass", window.transform, Vector3.zero, new Vector3(width, height, GlassThickness), Placeholder("Glass"));
            PlaygroundBuilder.WindowStop(window.transform, width, height);
            glass.shadowCastingMode = ShadowCastingMode.Off;

            var frame = Placeholder("Frame");
            var half = FrameBar / 2f;
            Cube(window.transform, "Sill", new Vector3(0f, (-height / 2f) + half, 0f), new Vector3(width, FrameBar, FrameDepth), frame);
            Cube(window.transform, "Head", new Vector3(0f, (height / 2f) - half, 0f), new Vector3(width, FrameBar, FrameDepth), frame);
            Cube(window.transform, "JambWest", new Vector3((-width / 2f) + half, 0f, 0f), new Vector3(FrameBar, height, FrameDepth), frame);
            Cube(window.transform, "JambEast", new Vector3((width / 2f) - half, 0f, 0f), new Vector3(FrameBar, height, FrameDepth), frame);
            Cube(window.transform, "Transom", new Vector3(0f, TransomHeight - ((sill + head) / 2f), 0f), new Vector3(width, FrameBar, FrameDepth), frame);
            for (var i = 1; i <= Mullions; i++)
            {
                Cube(window.transform, $"Mullion{i}", new Vector3((-width / 2f) + (width * i / (Mullions + 1)), 0f, 0f), new Vector3(FrameBar, height, FrameDepth), frame);
            }
        }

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

        /// <summary><c>Steel.mat</c> for the appliances, a light grey metallic URP Lit material created only when its asset is missing.</summary>
        private static Material SteelMaterial()
        {
            var existing = AssetDatabase.LoadAssetAtPath<Material>($"{PlaygroundBuilder.ArtFolder}/{SteelName}.mat");
            if (existing != null)
            {
                return existing;
            }

            var steel = PlaygroundBuilder.LitMaterial(SteelName, PlaygroundBuilder.Hex(SteelColor));
            steel.SetFloat("_Metallic", 0.8f);
            steel.SetFloat("_Smoothness", 0.6f);
            EditorUtility.SetDirty(steel);
            return steel;
        }

        /// <summary>A glossy bottle-glass URP Lit material from <c>Assets/Art/Placeholder</c>, created in <paramref name="rgb"/> only when its asset is missing.</summary>
        private static Material BottleMaterial(string name, int rgb)
        {
            var existing = AssetDatabase.LoadAssetAtPath<Material>($"{PlaygroundBuilder.ArtFolder}/{name}.mat");
            if (existing != null)
            {
                return existing;
            }

            var material = PlaygroundBuilder.LitMaterial(name, PlaygroundBuilder.Hex(rgb));
            material.SetFloat("_Smoothness", BottleSmoothness);
            EditorUtility.SetDirty(material);
            return material;
        }

        /// <summary>The kitchen's materials, loaded once per build.</summary>
        private sealed class Palette
        {
            internal Palette()
            {
                Wood = Placeholder("Wood");
                DarkWood = Placeholder("DarkWood");
                Stone = Placeholder("Stone");
                Frame = Placeholder("Frame");
                Fabric = Placeholder("Fabric");
                Soot = Placeholder("Soot");
                Glass = Placeholder("Glass");
                Foliage = Placeholder("Foliage");
                Orange = Placeholder("DogCoat");
                Emissive = Placeholder(HouseLighting.EmissiveName);
                Steel = SteelMaterial();
                Bottles = BottleGlass.Select(b => BottleMaterial(b.Name, b.Color)).ToArray();
            }

            internal Material Wood { get; }

            internal Material DarkWood { get; }

            internal Material Stone { get; }

            internal Material Frame { get; }

            internal Material Fabric { get; }

            internal Material Soot { get; }

            internal Material Glass { get; }

            internal Material Foliage { get; }

            /// <summary><c>DogCoat.mat</c>'s warm orange, for the oranges in the fruit bowl.</summary>
            internal Material Orange { get; }

            /// <summary><c>HouseEmissive.mat</c>, for the chandelier's bulbs.</summary>
            internal Material Emissive { get; }

            internal Material Steel { get; }

            /// <summary>Rule 3.18.4.9: the bottles' glass in <see cref="BottleGlass"/>'s order.</summary>
            internal Material[] Bottles { get; }
        }
    }
}
