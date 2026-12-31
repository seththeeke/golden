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
    /// the three front windows and the garage door placeholder, its furniture and dressing under the root <c>KitchenFurniture</c>
    /// from prefabs in <c>Assets/Prefabs/House</c>, and its recessed lights under <c>Lighting/Kitchen</c>.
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

        // Rule 3.18.2: three windows 8 ft wide from 3.5 to 8.5 ft, framed like the Great Room's (rule 3.4.4).
        private const float WindowHalfWidth = 1.2192f;
        private const float WindowSill = 1.0668f;
        private const float WindowHead = 2.5908f;
        private const int Mullions = 3;
        private const float FrameBar = 0.06f;
        private const float FrameDepth = 0.1f;
        private const float GlassThickness = 0.02f;

        // Rule 3.18.3: the garage door placeholder, built like the Great Room's fixed doors (rule 3.11.2).
        private const float GarageZ = -6.0f;
        private const float LeafThickness = 0.05f;
        private const float CasingDepth = 0.02f;
        private const float DoorPullThickness = 0.03f;
        private const float DoorPullLength = 0.45f;
        private const float DoorPullHeight = 1.1f;
        private const float DoorPullInset = 0.12f;

        // Rule 3.18.4.1: the cabinet run along the north wall.
        private const float BaseHeight = 0.9144f;
        private const float BaseDepth = 0.6096f;
        private const float CounterThickness = 0.04f;
        private const float BodyHeight = BaseHeight - CounterThickness;
        private const float UpperBottom = 1.4f;
        private const float UpperTop = 2.3f;
        private const float UpperDepth = 0.35f;
        private const float TallHeight = UpperTop;
        private const float RunZ = North - (BaseDepth / 2f);

        // Cabinet fronts.
        private const float ToeKick = 0.1f;
        private const float DoorThickness = 0.02f;
        private const float DoorGap = 0.006f;
        private const float DoorTopGap = 0.03f;
        private const float DoorTargetWidth = 0.6f;
        private const float PullThickness = 0.02f;
        private const float PullLength = 0.12f;
        private const float PullInset = 0.05f;
        private const float PullDrop = 0.1f;

        // Rule 3.18.4.1: the appliances.
        private const float FridgeWidth = 0.9144f;
        private const float FridgeHeight = 2.1336f;
        private const float FridgeDepth = 0.75f;
        private const float FridgeDoorDepth = 0.03f;
        private const float RangeWidth = 0.762f;
        private const float CooktopThickness = 0.02f;
        private const float BurnerDiameter = 0.2f;
        private const float BurnerThickness = 0.01f;
        private const float BurnerX = 0.19f;
        private const float FrontBurnerZ = -0.14f;
        private const float BackBurnerZ = 0.12f;
        private const float HoodBottom = 1.6f;
        private const float HoodTop = 1.9f;
        private const float HoodDepth = 0.5f;
        private const float ChimneyWidth = 0.3f;
        private const float ChimneyDepth = 0.25f;
        private const float DishwasherWidth = 0.6096f;
        private const float SinkWidth = 0.9144f;
        private const float BasinThickness = 0.006f;
        private const float FaucetHeight = 0.35f;
        private const float FaucetBar = 0.03f;

        // Rule 3.18.4.1 and 3.18.4.2: each piece's span along x, west to east.
        private const float TallX0 = -29.8f;
        private const float TallX1 = -28.9f;
        private const float OvensX1 = -28.138f;
        private const float FridgeX1 = -27.2236f;
        private const float BaseWestX1 = -24.6f;
        private const float SinkX1 = -23.6856f;
        private const float DishwasherX1 = -23.076f;
        private const float RangeX0 = -21.0f;
        private const float RangeX1 = -20.238f;
        private const float RunEastX = -17.0f;

        // Rule 3.18.4.3: the island, its overhang on the south side and its stools.
        private const float IslandX = -21.5f;
        private const float IslandZ = -5.0f;
        private const float IslandLength = 3.6576f;
        private const float IslandDepth = 1.2192f;
        private const float Overhang = 0.3f;
        private const float StoolZ = -5.75f;

        // Rule 3.18.4.4: the round table and its six chairs.
        private const float TableX = -14.4f;
        private const float TableZ = -6.0f;
        private const float TableDiameter = 1.2192f;
        private const float TableHeight = 0.76f;
        private const float TableTop = 0.04f;
        private const float TableBase = 0.05f;
        private const float TableBaseDiameter = 0.6f;
        private const float PedestalDiameter = 0.12f;
        private const float ChairRadius = 0.95f;
        private const int ChairCount = 6;

        // Rule 3.18.4.6: the runner rug and the pendants.
        private const float RugThickness = 0.015f;
        private const float PendantZ = -5.0f;
        private const float CanopyThickness = 0.02f;
        private const float CordLength = 1.55f;
        private const float ShadeDiameter = 0.35f;
        private const float ShadeHeight = 0.25f;

        // Rule 3.18.5: recessed lights 0.02 m below the ceiling.
        private const float RecessDepth = 0.02f;

        /// <summary>Rule 3.18.2: each window's center along x, west first.</summary>
        [Unity.Scripting.LifecycleManagement.NoAutoStaticsCleanup]
        private static readonly float[] WindowCenters = { -27.0f, -20.7f, -14.4f };

        /// <summary>Rule 3.18.4.3: the four stools' x along the island's south side, west first.</summary>
        [Unity.Scripting.LifecycleManagement.NoAutoStaticsCleanup]
        private static readonly float[] StoolX = { -22.95f, -21.983f, -21.017f, -20.05f };

        /// <summary>Rule 3.18.5: the downlights' columns on a 4 m pitch, west first, centered in the room and 1.806 m from the side walls.</summary>
        [Unity.Scripting.LifecycleManagement.NoAutoStaticsCleanup]
        private static readonly float[] LightColumns = { -28.674f, -24.674f, -20.674f, -16.674f, -12.674f };

        /// <summary>Rule 3.18.5: the downlights' rows on a 2 m pitch, south first, centered in the room and 1.267 m from the north and south walls.</summary>
        [Unity.Scripting.LifecycleManagement.NoAutoStaticsCleanup]
        private static readonly float[] LightRows = { -7.8768f, -5.8768f, -3.8768f, -1.8768f };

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

        /// <summary>Rules 3.18.1 to 3.18.3: the floor, the ceiling, the north wall, the west wall around the garage door and the south wall around the windows.</summary>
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
            BuildGarageDoor(room, new Vector3(West - (Wall / 2f), 0f, GarageZ), Placeholder("Door"), Placeholder("Frame"));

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
        /// Rule 3.18.3: <c>DoorGarage</c> at the west wall's center plane, built like rule 3.11.2's placeholders: <c>Leaf</c> with a
        /// collider, <c>Pull</c> on the kitchen side 0.12 m from the leaf's north edge, and the three casing bars on the kitchen face.
        /// </summary>
        private static void BuildGarageDoor(Transform room, Vector3 position, Material door, Material frame)
        {
            var root = new GameObject("DoorGarage") { layer = PlaygroundBuilder.EnvironmentLayer };
            root.transform.SetParent(room, false);
            root.transform.localPosition = position;
            var halfWidth = HouseSideWalls.OpeningHalfWidth;
            var height = HouseSideWalls.OpeningHeight;
            var casing = HouseSideWalls.CasingWidth;

            var leaf = PlaygroundBuilder.Box(root.transform, "Leaf", new Vector3(0f, height / 2f, 0f), new Vector3(LeafThickness, height, halfWidth * 2f), door);
            PlaygroundBuilder.Shell(leaf);

            // The kitchen lies toward +x.
            var pullX = (LeafThickness / 2f) + (DoorPullThickness / 2f);
            PlaygroundBuilder.Part(PrimitiveType.Cube, "Pull", root.transform, new Vector3(pullX, DoorPullHeight, halfWidth - DoorPullInset), new Vector3(DoorPullThickness, DoorPullLength, DoorPullThickness), frame);

            var casingX = (Wall / 2f) + (CasingDepth / 2f);
            var sideZ = halfWidth + (casing / 2f);
            var sideSize = new Vector3(CasingDepth, height, casing);
            PlaygroundBuilder.Part(PrimitiveType.Cube, "CasingSouth", root.transform, new Vector3(casingX, height / 2f, -sideZ), sideSize, frame);
            PlaygroundBuilder.Part(PrimitiveType.Cube, "CasingNorth", root.transform, new Vector3(casingX, height / 2f, sideZ), sideSize, frame);
            PlaygroundBuilder.Part(PrimitiveType.Cube, "CasingHead", root.transform, new Vector3(casingX, height + (casing / 2f), 0f), new Vector3(CasingDepth, casing, HouseSideWalls.CasingHalfWidth * 2f), frame);
        }

        /// <summary>Rule 3.18.4: writes every kitchen prefab and places the pieces under the root <c>KitchenFurniture</c>.</summary>
        private static void BuildFurniture(Scene scene, Palette m)
        {
            var root = new GameObject(FurnitureRootName);
            SceneManager.MoveGameObjectToScene(root, scene);
            var parent = root.transform;

            // Rules 3.18.4.1 and 3.18.4.2: the run from west to east; every front faces south (local -z at yaw 0).
            Place(TallCabinetPrefab(m), "TallCabinet", parent, scene, RunPoint(TallX0, TallX1), 0f);
            Place(WallOvensPrefab(m), "WallOvens", parent, scene, RunPoint(TallX1, OvensX1), 0f);
            Place(FridgePrefab(m), "Fridge", parent, scene, new Vector3((OvensX1 + FridgeX1) / 2f, 0f, North - (FridgeDepth / 2f)), 0f);
            Place(BaseCabinetPrefab("KitchenBaseCabinetWest", FridgeX1 - BaseWestX1, m), "BaseCabinetWest", parent, scene, RunPoint(FridgeX1, BaseWestX1), 0f);
            Place(SinkPrefab(m), "Sink", parent, scene, RunPoint(BaseWestX1, SinkX1), 0f);
            Place(DishwasherPrefab(m), "Dishwasher", parent, scene, RunPoint(SinkX1, DishwasherX1), 0f);
            Place(BaseCabinetPrefab("KitchenBaseCabinetCoffee", RangeX0 - DishwasherX1, m), "BaseCabinetCoffee", parent, scene, RunPoint(DishwasherX1, RangeX0), 0f);
            var range = RunPoint(RangeX0, RangeX1);
            Place(RangePrefab(m), "Range", parent, scene, range, 0f);
            Place(BaseCabinetPrefab("KitchenBaseCabinetEast", RunEastX - RangeX1, m), "BaseCabinetEast", parent, scene, RunPoint(RangeX1, RunEastX), 0f);
            var upperZ = North - (UpperDepth / 2f);
            Place(UpperCabinetPrefab("KitchenUpperCabinetWest", RangeX0 - FridgeX1, m), "UpperCabinetWest", parent, scene, new Vector3((FridgeX1 + RangeX0) / 2f, 0f, upperZ), 0f);
            Place(UpperCabinetPrefab("KitchenUpperCabinetEast", RunEastX - RangeX1, m), "UpperCabinetEast", parent, scene, new Vector3((RangeX1 + RunEastX) / 2f, 0f, upperZ), 0f);

            // Rule 3.18.4.3: the island and four stools facing it from the south.
            Place(IslandPrefab(m), "Island", parent, scene, new Vector3(IslandX, 0f, IslandZ), 0f);
            var stool = Existing(StoolPath);
            for (var i = 0; i < StoolX.Length; i++)
            {
                Place(stool, $"IslandStool{i + 1}", parent, scene, new Vector3(StoolX[i], 0f, StoolZ), 180f);
            }

            // Rule 3.18.4.4: a chair's front faces its local -z, so a chair whose local +z points away from the table at yaw a faces the center.
            Place(TablePrefab(m), "KitchenTable", parent, scene, new Vector3(TableX, 0f, TableZ), 0f);
            var chair = Existing(DiningChairPath);
            for (var i = 0; i < ChairCount; i++)
            {
                var yaw = 360f * i / ChairCount;
                var radians = yaw * Mathf.Deg2Rad;
                var position = new Vector3(TableX + (ChairRadius * Mathf.Sin(radians)), 0f, TableZ + (ChairRadius * Mathf.Cos(radians)));
                Place(chair, $"KitchenChair{i + 1}", parent, scene, position, yaw);
            }

            // Rule 3.18.4.5: a pot on the front-west burner and a pan on the back-east burner, on the burners' tops.
            var burnerTop = BaseHeight + BurnerThickness;
            Place(PotPrefab(m), "Pot", parent, scene, new Vector3(range.x - BurnerX, burnerTop, range.z + FrontBurnerZ), 0f);
            Place(PanPrefab(m), "Pan", parent, scene, new Vector3(range.x + BurnerX, burnerTop, range.z + BackBurnerZ), 0f);

            // Rule 3.18.4.6: the coffee bar on the counter between the dishwasher and the range.
            Place(CoffeeMakerPrefab(m), "CoffeeMaker", parent, scene, new Vector3(-22.75f, BaseHeight, -0.8f), 0f);
            Place(CanisterSetPrefab(m), "CanisterSet", parent, scene, new Vector3(-22.2f, BaseHeight, -0.75f), 0f);
            Place(FruitBowlPrefab(m), "FruitBowl", parent, scene, new Vector3(-21.45f, BaseHeight, -1.0f), 0f);
            Place(RunnerPrefab(m), "KitchenRunner", parent, scene, new Vector3(IslandX, 0f, -5.2f), 0f);
            var pendant = PendantPrefab(m);
            Place(pendant, "PendantWest", parent, scene, new Vector3(IslandX - 0.9f, Height, PendantZ), 0f);
            Place(pendant, "PendantEast", parent, scene, new Vector3(IslandX + 0.9f, Height, PendantZ), 0f);
        }

        /// <summary>Rule 3.18.5: the downlights on a 4 by 2 m grid under <c>Lighting/Kitchen</c>, south row first and west first in each row.</summary>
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
                    HouseLighting.Downlight(group, $"KitchenDownlight{index++:00}", new Vector3(x, Height - RecessDepth, z), trim);
                }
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

        /// <summary>Base cabinets: a wood body, a stone counter, and doors with pulls on the front; the hair lies on the counter.</summary>
        private static GameObject BaseCabinetPrefab(string prefab, float width, Palette m) =>
            FurnitureAsset(prefab, FurnitureKind.BASE_CABINET, BaseCollider(width), CounterTop(width), root => BaseParts(root, width, m));

        /// <summary>The sink base: base cabinets with a steel basin set in the counter under a gooseneck faucet.</summary>
        private static GameObject SinkPrefab(Palette m) =>
            FurnitureAsset("KitchenSink", FurnitureKind.SINK, BaseCollider(SinkWidth), CounterTop(SinkWidth), root =>
            {
                BaseParts(root, SinkWidth, m);
                Cube(root, "Basin", new Vector3(0f, BaseHeight + (BasinThickness / 2f), -0.05f), new Vector3(0.6f, BasinThickness, 0.42f), m.Soot);
                Faucet(root, "Faucet", 0f, 0.22f, -0.05f, m.Steel);
            });

        /// <summary>The dishwasher: a steel body and door under the counter, with a handle across the door's top.</summary>
        private static GameObject DishwasherPrefab(Palette m) =>
            FurnitureAsset("KitchenDishwasher", FurnitureKind.DISHWASHER, BaseCollider(DishwasherWidth), CounterTop(DishwasherWidth), root =>
            {
                Cube(root, "Body", new Vector3(0f, BodyHeight / 2f, DoorThickness / 2f), new Vector3(DishwasherWidth, BodyHeight, BaseDepth - DoorThickness), m.Steel);
                Cube(root, "Counter", new Vector3(0f, BodyHeight + (CounterThickness / 2f), 0f), new Vector3(DishwasherWidth, CounterThickness, BaseDepth), m.Stone);
                var face = -BaseDepth / 2f;
                Cube(root, "Door", new Vector3(0f, (ToeKick + BodyHeight) / 2f, face + (DoorThickness / 2f)), new Vector3(DishwasherWidth - DoorGap, BodyHeight - ToeKick, DoorThickness), m.Steel);
                Cube(root, "Handle", new Vector3(0f, BodyHeight - 0.06f, face - (PullThickness / 2f)), new Vector3(DishwasherWidth * 0.7f, PullThickness, PullThickness), m.Frame);
            });

        /// <summary>
        /// The range: a steel body under a dark cooktop with four cold steel burners, an oven door with a window and a handle, and the
        /// hood above it to 2.3 m. The collider covers the range below the counter line; the hood's parts have none.
        /// </summary>
        private static GameObject RangePrefab(Palette m) =>
            FurnitureAsset("KitchenRange", FurnitureKind.RANGE, BaseCollider(RangeWidth), CounterTop(RangeWidth), root =>
            {
                var body = BaseHeight - CooktopThickness;
                Cube(root, "Body", new Vector3(0f, body / 2f, DoorThickness / 2f), new Vector3(RangeWidth, body, BaseDepth - DoorThickness), m.Steel);
                Cube(root, "Cooktop", new Vector3(0f, body + (CooktopThickness / 2f), 0f), new Vector3(RangeWidth, CooktopThickness, BaseDepth), m.Soot);
                var burners = new[] { (-BurnerX, FrontBurnerZ), (BurnerX, FrontBurnerZ), (-BurnerX, BackBurnerZ), (BurnerX, BackBurnerZ) };
                for (var i = 0; i < burners.Length; i++)
                {
                    Cylinder(root, $"Burner{i + 1}", new Vector3(burners[i].Item1, BaseHeight + (BurnerThickness / 2f), burners[i].Item2), BurnerDiameter, BurnerThickness, m.Steel);
                }

                var face = -BaseDepth / 2f;
                Cube(root, "OvenDoor", new Vector3(0f, 0.425f, face + (DoorThickness / 2f)), new Vector3(RangeWidth - DoorGap, 0.55f, DoorThickness), m.Steel);
                Cube(root, "OvenWindow", new Vector3(0f, 0.42f, face - 0.0025f), new Vector3(RangeWidth * 0.6f, 0.25f, 0.005f), m.Soot);
                Cube(root, "OvenHandle", new Vector3(0f, 0.66f, face - (PullThickness / 2f)), new Vector3(RangeWidth * 0.8f, PullThickness, PullThickness), m.Frame);
                Cube(root, "ControlPanel", new Vector3(0f, 0.8f, face - 0.005f), new Vector3(RangeWidth, 0.08f, 0.01f), m.Soot);

                var back = BaseDepth / 2f;
                Cube(root, "Hood", new Vector3(0f, (HoodBottom + HoodTop) / 2f, back - (HoodDepth / 2f)), new Vector3(RangeWidth, HoodTop - HoodBottom, HoodDepth), m.Steel);
                Cube(root, "HoodChimney", new Vector3(0f, (HoodTop + UpperTop) / 2f, back - (ChimneyDepth / 2f)), new Vector3(ChimneyWidth, UpperTop - HoodTop, ChimneyDepth), m.Steel);
            });

        /// <summary>The fridge: a steel body with two full-height doors and their handles at the meeting edges; it stands proud of the run.</summary>
        private static GameObject FridgePrefab(Palette m) =>
            FurnitureAsset(
                "KitchenFridge",
                FurnitureKind.FRIDGE,
                (new Vector3(0f, FridgeHeight / 2f, 0f), new Vector3(FridgeWidth, FridgeHeight, FridgeDepth)),
                (new Vector3(0f, FridgeHeight, 0f), new Vector2(FridgeWidth, FridgeDepth)),
                root =>
                {
                    var bodyDepth = FridgeDepth - FridgeDoorDepth;
                    Cube(root, "Body", new Vector3(0f, FridgeHeight / 2f, FridgeDoorDepth / 2f), new Vector3(FridgeWidth, FridgeHeight, bodyDepth), m.Steel);
                    var doorWidth = (FridgeWidth - DoorGap) / 2f;
                    var doorZ = (-FridgeDepth / 2f) + (FridgeDoorDepth / 2f);
                    var handleZ = (-FridgeDepth / 2f) - (PullThickness / 2f);
                    foreach (var (side, sign) in new[] { ("Left", -1f), ("Right", 1f) })
                    {
                        Cube(root, $"Door{side}", new Vector3(sign * (doorWidth + DoorGap) / 2f, FridgeHeight / 2f, doorZ), new Vector3(doorWidth, FridgeHeight - 0.06f, FridgeDoorDepth), m.Steel);
                        Cube(root, $"Handle{side}", new Vector3(sign * 0.04f, 1.2f, handleZ), new Vector3(PullThickness, 0.6f, PullThickness), m.Frame);
                    }
                });

        /// <summary>Rule 3.18.4.2: the tall pantry-style column, two tall doors over a toe kick.</summary>
        private static GameObject TallCabinetPrefab(Palette m)
        {
            var width = TallX1 - TallX0;
            return FurnitureAsset("KitchenTallCabinet", FurnitureKind.TALL_CABINET, TallCollider(width), TallTop(width), root =>
            {
                Cube(root, "Body", new Vector3(0f, TallHeight / 2f, DoorThickness / 2f), new Vector3(width, TallHeight, BaseDepth - DoorThickness), m.Wood);
                Doors(root, "Door", width, ToeKick, TallHeight - DoorTopGap, (-BaseDepth / 2f) + DoorThickness, -1f, 1.1f, m.DarkWood, m.Frame);
            });
        }

        /// <summary>Rule 3.18.4.2: the wall oven pair, two steel oven doors with windows and handles between a drawer and a top door.</summary>
        private static GameObject WallOvensPrefab(Palette m)
        {
            var width = OvensX1 - TallX1;
            return FurnitureAsset("KitchenWallOvens", FurnitureKind.WALL_OVEN, TallCollider(width), TallTop(width), root =>
            {
                Cube(root, "Body", new Vector3(0f, TallHeight / 2f, DoorThickness / 2f), new Vector3(width, TallHeight, BaseDepth - DoorThickness), m.Wood);
                var face = -BaseDepth / 2f;
                var panelZ = face + (DoorThickness / 2f);
                var panelWidth = width - DoorGap;
                Cube(root, "Drawer", new Vector3(0f, 0.35f, panelZ), new Vector3(panelWidth, 0.5f, DoorThickness), m.DarkWood);
                foreach (var (name, bottom) in new[] { ("OvenLower", 0.65f), ("OvenUpper", 1.35f) })
                {
                    Cube(root, name, new Vector3(0f, bottom + 0.325f, panelZ), new Vector3(panelWidth, 0.65f, DoorThickness), m.Steel);
                    Cube(root, $"{name}Window", new Vector3(0f, bottom + 0.3f, face - 0.0025f), new Vector3(width * 0.6f, 0.3f, 0.005f), m.Soot);
                    Cube(root, $"{name}Handle", new Vector3(0f, bottom + 0.58f, face - (PullThickness / 2f)), new Vector3(width * 0.8f, PullThickness, PullThickness), m.Frame);
                }

                Cube(root, "TopDoor", new Vector3(0f, (2.05f + TallHeight - DoorTopGap) / 2f, panelZ), new Vector3(panelWidth, TallHeight - DoorTopGap - 2.05f, DoorThickness), m.DarkWood);
            });
        }

        /// <summary>Upper cabinets from 1.4 to 2.3 m, 0.35 m deep against the wall, with doors whose pulls sit near their bottoms.</summary>
        private static GameObject UpperCabinetPrefab(string prefab, float width, Palette m)
        {
            var height = UpperTop - UpperBottom;
            var center = (UpperBottom + UpperTop) / 2f;
            return FurnitureAsset(
                prefab,
                FurnitureKind.UPPER_CABINET,
                (new Vector3(0f, center, 0f), new Vector3(width, height, UpperDepth)),
                (new Vector3(0f, UpperTop, 0f), new Vector2(width, UpperDepth)),
                root =>
                {
                    Cube(root, "Body", new Vector3(0f, center, DoorThickness / 2f), new Vector3(width, height, UpperDepth - DoorThickness), m.Wood);
                    Doors(root, "Door", width, UpperBottom + 0.01f, UpperTop - 0.01f, (-UpperDepth / 2f) + DoorThickness, -1f, UpperBottom + 0.08f, m.DarkWood, m.Frame);
                });
        }

        /// <summary>
        /// Rule 3.18.4.3: the island, its counter overhanging 0.3 m on the south (local -z) side over a wood body with doors on the north
        /// face, and a prep sink under a gooseneck faucet. The collider covers the whole counter footprint.
        /// </summary>
        private static GameObject IslandPrefab(Palette m) =>
            FurnitureAsset(
                "KitchenIsland",
                FurnitureKind.ISLAND,
                (new Vector3(0f, BaseHeight / 2f, 0f), new Vector3(IslandLength, BaseHeight, IslandDepth)),
                (new Vector3(0f, BaseHeight, 0f), new Vector2(IslandLength, IslandDepth)),
                root =>
                {
                    var bodySouth = (-IslandDepth / 2f) + Overhang;
                    var face = (IslandDepth / 2f) - DoorThickness;
                    Cube(root, "Body", new Vector3(0f, BodyHeight / 2f, (bodySouth + face) / 2f), new Vector3(IslandLength, BodyHeight, face - bodySouth), m.Wood);
                    Cube(root, "Counter", new Vector3(0f, BodyHeight + (CounterThickness / 2f), 0f), new Vector3(IslandLength, CounterThickness, IslandDepth), m.Stone);
                    Doors(root, "Door", IslandLength, ToeKick, BodyHeight - DoorTopGap, face, 1f, BodyHeight - PullDrop, m.DarkWood, m.Frame);
                    Cube(root, "PrepBasin", new Vector3(0.9f, BaseHeight + (BasinThickness / 2f), 0.1f), new Vector3(0.45f, BasinThickness, 0.38f), m.Soot);
                    Faucet(root, "PrepFaucet", 0.9f, 0.42f, 0.1f, m.Steel);
                });

        /// <summary>Rule 3.18.4.4: the round table, a disc top on a pedestal and a round base; the hair lies on the top.</summary>
        private static GameObject TablePrefab(Palette m) =>
            FurnitureAsset(
                "KitchenTable",
                FurnitureKind.ROUND_TABLE,
                (new Vector3(0f, TableHeight / 2f, 0f), new Vector3(TableDiameter, TableHeight, TableDiameter)),
                (new Vector3(0f, TableHeight, 0f), new Vector2(TableDiameter, TableDiameter)),
                root =>
                {
                    Cylinder(root, "Top", new Vector3(0f, TableHeight - (TableTop / 2f), 0f), TableDiameter, TableTop, m.Wood);
                    var pedestal = TableHeight - TableTop - TableBase;
                    Cylinder(root, "Pedestal", new Vector3(0f, TableBase + (pedestal / 2f), 0f), PedestalDiameter, pedestal, m.Wood);
                    Cylinder(root, "Base", new Vector3(0f, TableBase / 2f, 0f), TableBaseDiameter, TableBase, m.Wood);
                });

        /// <summary>Rule 3.18.4.5: a steel pot with a lid, a knob and two side handles; its origin is its bottom's center.</summary>
        private static GameObject PotPrefab(Palette m) =>
            DecorAsset("KitchenPot", DecorKind.DISHWARE, root =>
            {
                Cylinder(root, "Body", new Vector3(0f, 0.08f, 0f), 0.24f, 0.16f, m.Steel);
                Cylinder(root, "Lid", new Vector3(0f, 0.166f, 0f), 0.25f, 0.012f, m.Steel);
                Cylinder(root, "LidKnob", new Vector3(0f, 0.187f, 0f), 0.04f, 0.03f, m.Soot);
                Cube(root, "HandleWest", new Vector3(-0.145f, 0.13f, 0f), new Vector3(0.05f, 0.02f, 0.03f), m.Soot);
                Cube(root, "HandleEast", new Vector3(0.145f, 0.13f, 0f), new Vector3(0.05f, 0.02f, 0.03f), m.Soot);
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
                Cube(root, "Rug", new Vector3(0f, RugThickness / 2f, 0f), new Vector3(4.6f, RugThickness, 2.0f), m.Fabric));

        /// <summary>Rule 3.18.4.6: a pendant hanging from the ceiling, a canopy, a cord and a shade, with no light; its origin is the ceiling point.</summary>
        private static GameObject PendantPrefab(Palette m) =>
            DecorAsset("KitchenPendant", DecorKind.PENDANT, root =>
            {
                Cylinder(root, "Canopy", new Vector3(0f, -CanopyThickness / 2f, 0f), 0.12f, CanopyThickness, m.Frame);
                Cylinder(root, "Cord", new Vector3(0f, -CanopyThickness - (CordLength / 2f), 0f), 0.012f, CordLength, m.Soot);
                Cylinder(root, "Shade", new Vector3(0f, -CanopyThickness - CordLength - (ShadeHeight / 2f), 0f), ShadeDiameter, ShadeHeight, m.LampShade);
            });

        /// <summary>A base cabinet's body, counter and doors, its back at local +z against the wall.</summary>
        private static void BaseParts(Transform root, float width, Palette m)
        {
            Cube(root, "Body", new Vector3(0f, BodyHeight / 2f, DoorThickness / 2f), new Vector3(width, BodyHeight, BaseDepth - DoorThickness), m.Wood);
            Cube(root, "Counter", new Vector3(0f, BodyHeight + (CounterThickness / 2f), 0f), new Vector3(width, CounterThickness, BaseDepth), m.Stone);
            Doors(root, "Door", width, ToeKick, BodyHeight - DoorTopGap, (-BaseDepth / 2f) + DoorThickness, -1f, BodyHeight - PullDrop, m.DarkWood, m.Frame);
        }

        /// <summary>
        /// A row of equal doors about 0.6 m wide across <paramref name="width"/>, from <paramref name="y0"/> to <paramref name="y1"/>, on the
        /// face at local z <paramref name="face"/>, standing out toward <paramref name="outward"/>; each pair's pulls sit at their meeting edges.
        /// </summary>
        private static void Doors(Transform root, string prefix, float width, float y0, float y1, float face, float outward, float pullY, Material door, Material pull)
        {
            var count = Mathf.Max(1, Mathf.RoundToInt(width / DoorTargetWidth));
            var each = width / count;
            for (var i = 0; i < count; i++)
            {
                var x = (-width / 2f) + (each * (i + 0.5f));
                Cube(root, $"{prefix}{i + 1}", new Vector3(x, (y0 + y1) / 2f, face + (outward * DoorThickness / 2f)), new Vector3(each - DoorGap, y1 - y0, DoorThickness), door);
                var edge = i % 2 == 0 && i < count - 1 ? 1f : -1f;
                var pullX = x + (edge * ((each / 2f) - PullInset));
                Cube(root, $"{prefix}Pull{i + 1}", new Vector3(pullX, pullY, face + (outward * (DoorThickness + (PullThickness / 2f)))), new Vector3(PullThickness, PullLength, PullThickness), pull);
            }
        }

        /// <summary>A gooseneck faucet: a post at <paramref name="postZ"/> rising from the counter, an arm reaching over the basin and a spout at <paramref name="spoutZ"/>.</summary>
        private static void Faucet(Transform root, string prefix, float x, float postZ, float spoutZ, Material steel)
        {
            Cylinder(root, $"{prefix}Post", new Vector3(x, BaseHeight + (FaucetHeight / 2f), postZ), FaucetBar, FaucetHeight, steel);
            Cube(root, $"{prefix}Arm", new Vector3(x, BaseHeight + FaucetHeight, (postZ + spoutZ) / 2f), new Vector3(FaucetBar, FaucetBar, Mathf.Abs(postZ - spoutZ) + FaucetBar), steel);
            Cube(root, $"{prefix}Spout", new Vector3(x, BaseHeight + FaucetHeight - 0.05f, spoutZ), new Vector3(FaucetBar, 0.1f, FaucetBar), steel);
        }

        private static (Vector3 Center, Vector3 Size) BaseCollider(float width) =>
            (new Vector3(0f, BaseHeight / 2f, 0f), new Vector3(width, BaseHeight, BaseDepth));

        private static (Vector3 Center, Vector2 Size) CounterTop(float width) =>
            (new Vector3(0f, BaseHeight, 0f), new Vector2(width, BaseDepth));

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

        private static void Cube(Transform root, string name, Vector3 center, Vector3 size, Material material) =>
            PlaygroundBuilder.Part(PrimitiveType.Cube, name, root, center, size, material);

        /// <summary>A cylinder of <paramref name="diameter"/> and <paramref name="height"/>; the primitive is 2 units tall, so its y scale is half the height.</summary>
        private static void Cylinder(Transform root, string name, Vector3 center, float diameter, float height, Material material) =>
            PlaygroundBuilder.Part(PrimitiveType.Cylinder, name, root, center, new Vector3(diameter, height / 2f, diameter), material);

        /// <summary>
        /// A window from <paramref name="x0"/> to <paramref name="x1"/> and <paramref name="sill"/> to <paramref name="head"/> on the wall
        /// plane at <paramref name="z"/>: a glass pane with no collider or shadow, and a frame of sill, head, two jambs and three
        /// mullions, casting shadows with no collider (rule 3.4.4).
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
                LampShade = Placeholder("LampShade");
                Foliage = Placeholder("Foliage");
                Orange = Placeholder("DogCoat");
                Steel = SteelMaterial();
            }

            internal Material Wood { get; }

            internal Material DarkWood { get; }

            internal Material Stone { get; }

            internal Material Frame { get; }

            internal Material Fabric { get; }

            internal Material Soot { get; }

            internal Material Glass { get; }

            internal Material LampShade { get; }

            internal Material Foliage { get; }

            /// <summary><c>DogCoat.mat</c>'s warm orange, for the oranges in the fruit bowl.</summary>
            internal Material Orange { get; }

            internal Material Steel { get; }
        }
    }
}
