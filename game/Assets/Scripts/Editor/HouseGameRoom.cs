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
    /// Builds the game room north of the Great Room (docs/specs/23-house-graybox.md rules 3.23 and 3.28): its shell under
    /// <c>House/GameRoom</c> (the floor, the ceiling, the south and east walls, and the exterior part of the north wall with four
    /// floor-to-ceiling windows; the west wall is the pool hall's and the north wall's east part is the weight room's), the pinball
    /// machines, arcade cabinets, pool table, ping-pong table, lounge, kitchenette and posters under the root
    /// <c>GameRoomFurniture</c> from prefabs in <c>Assets/Prefabs/House</c>, and its recessed lights under <c>Lighting/GameRoom</c>.
    /// </summary>
    /// <remarks>Runs after the house shell and <see cref="HouseLighting.Build"/>, before <see cref="HouseTrim.Build"/>.</remarks>
    internal static class HouseGameRoom
    {
        /// <summary>The game room's room id (rule 3.23.2).</summary>
        internal const string Room = "house-game-room";

        /// <summary>The root that holds every game room piece.</summary>
        internal const string FurnitureRootName = "GameRoomFurniture";

        private const string HouseName = "House";
        private const string ShellName = "GameRoom";
        private const string LightingGroupName = "GameRoom";
        private const string PrefabFolder = "Assets/Prefabs/House";
        private const string StoolPath = PlaygroundBuilder.FurniturePrefabFolder + "/Stool.prefab";

        private const float Wall = 0.2f;

        // Rule 3.23.2: the interior bounds, x -20.8 to 6.4 and z 6.6 to 13.4, under a 12 ft ceiling.
        private const float West = -20.8f;
        private const float East = 6.4f;
        private const float South = 6.6f;
        private const float North = 13.4f;

        // Rule 3.23.5: the door from the pool hall in the west wall and the door to the weight room in the north wall.
        private const float WestDoorZ = 11.6f;
        private const float GymDoorX = 0.4f;

        /// <summary>The north wall is exterior from the west wall to here; east of it the wall is the weight room's.</summary>
        private const float GymWallWest = -1.6f;

        // The north wall's exterior part holds four floor-to-ceiling windows 12 ft wide from 0.15 to 3.45 m, framed like the
        // kitchen's (rules 3.4.4 and 3.18.2). The pool room's south wall stands behind x -20.8 to -18.8, so the windows start east of it.
        private const float WindowHalfWidth = 1.8288f;
        private const float WindowSill = 0.15f;
        private const float WindowHead = 3.45f;
        private const float TransomHeight = 2.6f;
        private const int Mullions = 3;
        private const float FrameBar = 0.06f;
        private const float FrameDepth = 0.1f;
        private const float GlassThickness = 0.02f;

        // The pinball machines: a cabinet on four legs, a glass-covered playfield and a backbox with a glowing backglass.
        private const float PinballWidth = 0.74f;
        private const float PinballLength = 1.4f;
        private const float PinballReach = 0.78f;
        private const float PinballDepth = 1.42f;
        private const float PinballLegHeight = 0.72f;
        private const float PinballTop = 1.0f;
        private const float BackboxBottom = 1.12f;
        private const float BackboxTop = 1.95f;
        private const float BackboxDepth = 0.24f;

        // The arcade cabinets: 0.76 m wide, 0.85 m deep and 1.85 m tall, with a glowing screen and marquee.
        private const float ArcadeWidth = 0.76f;
        private const float ArcadeDepth = 0.87f;
        private const float ArcadeHeight = 1.85f;
        private const float ArcadeBodyDepth = 0.85f;
        private const float ArcadeBaseHeight = 0.9f;
        private const float ArcadeUpperDepth = 0.5f;

        // A full-size 9 ft pool table: 2.84 by 1.6 m outside, a 2.54 by 1.27 m bed of felt at 0.76 m, rails to 0.8 m.
        private const float PoolLength = 2.84f;
        private const float PoolWidth = 1.6f;
        private const float PoolBedLength = 2.54f;
        private const float PoolBedWidth = 1.27f;
        private const float PoolFeltTop = 0.76f;
        private const float PoolRailTop = 0.8f;
        private const float BallDiameter = 0.057f;
        private const float PocketDiameter = 0.12f;

        // A regulation ping-pong table: 2.74 by 1.525 m, its top at 0.76 m, with a 0.1525 m net overhanging each side by 0.1525 m.
        private const float PingPongLength = 2.74f;
        private const float PingPongWidth = 1.525f;
        private const float PingPongTop = 0.76f;
        private const float NetHeight = 0.1525f;
        private const float LineWidth = 0.02f;
        private const float LineThickness = 0.002f;

        // The lounge: an L sectional of two pieces 1.0 m deep, four bean bags, a coffee table, a TV on the east wall over a console stand.
        private const float SofaDepth = 1.0f;
        private const float SofaHeight = 0.85f;
        private const float SofaSeat = 0.45f;
        private const float SofaBaseTop = 0.26f;
        private const float SofaBack = 0.25f;
        private const float SofaArm = 0.22f;
        private const float SofaArmHeight = 0.62f;
        private const float SofaPlinth = 0.06f;
        private const float SectionalLength = 3.2f;
        private const float ReturnLength = 1.8f;
        private const float BeanBagDiameter = 0.95f;
        private const float BeanBagHeight = 0.72f;
        private const float CoffeeTableLength = 1.3f;
        private const float CoffeeTableDepth = 0.7f;
        private const float CoffeeTableHeight = 0.42f;
        private const float TvWidth = 2.0f;
        private const float TvHeight = 1.15f;
        private const float TvCenterY = 1.55f;
        private const float StandLength = 2.6f;
        private const float StandDepth = 0.45f;
        private const float StandHeight = 0.5f;

        // The kitchenette in the south-west corner: a 3.6 m counter 0.92 m high with a sink, open shelves above, and a drinks fridge.
        private const float CounterLength = 3.6f;
        private const float CounterHeight = 0.92f;
        private const float CounterBodyDepth = 0.7f;
        private const float CounterOverhang = 0.05f;
        private const float CounterThickness = 0.05f;
        private const float FridgeWidth = 0.8f;
        private const float FridgeHeight = 2.0f;
        private const float FridgeBodyDepth = 0.7f;
        private const float FridgeReach = 0.75f;
        private const int FridgeColumns = 8;
        private const float CanDiameter = 0.066f;
        private const float CanHeight = 0.123f;
        private const float BottleDiameter = 0.065f;
        private const float BottleHeight = 0.2f;
        private const float NeckDiameter = 0.025f;
        private const float NeckHeight = 0.07f;
        private const float ShelfLength = 3.2f;
        private const float ShelfDepth = 0.3f;
        private const float ShelfThickness = 0.03f;

        // The posters: framed like rule 3.14.9's pictures, centered at its height.
        private const float PosterDepth = 0.04f;
        private const float PosterBorder = 0.06f;

        // The rug under the lounge and the lamp over the pool table.
        private const float RugThickness = 0.015f;
        private const float LampBottom = 1.6f;
        private const float LampLength = 1.8f;

        // Rule 3.18.5: recessed lights 0.02 m below the ceiling.
        private const float RecessDepth = 0.02f;

        private const float FacingNorth = 180f;
        private const float FacingEast = 270f;
        private const float FacingWest = 90f;
        private const float ScreenGlow = 3f;

        /// <summary>
        /// The game room's plan (rule 3.23.4): its bounds, its 12 ft ceiling, and the two doors that touch it, the pool hall's door in
        /// the west wall at z 11.6 and the weight room's door in the north wall at x 0.4.
        /// </summary>
        [Unity.Scripting.LifecycleManagement.NoAutoStaticsCleanup]
        internal static readonly RoomPlan Plan = new RoomPlan(
            Room, "Game Room", ShellName, West, East, South, North,
            doors: new[]
            {
                new RoomDoorGap(WallSide.WEST, WestDoorZ, HouseSideWalls.CasingHalfWidth),
                new RoomDoorGap(WallSide.NORTH, GymDoorX, HouseSideWalls.CasingHalfWidth),
            });

        /// <summary>The four north windows' centers along x, west first, 0.5 m inside the exterior span's ends with equal piers between them.</summary>
        [Unity.Scripting.LifecycleManagement.NoAutoStaticsCleanup]
        private static readonly float[] WindowCenters = { -16.4712f, -12.2904f, -8.1096f, -3.9288f };

        /// <summary>The arcade cabinets' centers along x on the south wall, west first.</summary>
        [Unity.Scripting.LifecycleManagement.NoAutoStaticsCleanup]
        private static readonly float[] ArcadeX = { -6.6f, -5.8f, -5.0f, -4.2f };

        /// <summary>The two pinball machines' centers along x on the south wall, west first.</summary>
        [Unity.Scripting.LifecycleManagement.NoAutoStaticsCleanup]
        private static readonly float[] PinballX = { -10.0f, -8.9f };

        /// <summary>The bean bags' floor points around the lounge, each turned to face the TV.</summary>
        [Unity.Scripting.LifecycleManagement.NoAutoStaticsCleanup]
        private static readonly Vector3[] BeanBags =
        {
            new Vector3(4.9f, 0f, 12.4f),
            new Vector3(3.7f, 0f, 12.6f),
            new Vector3(5.1f, 0f, 7.6f),
            new Vector3(3.4f, 0f, 7.5f),
        };

        /// <summary>
        /// Each poster's wall, its center along that wall (z on the west and east walls, x on the north and south walls), its width
        /// and its height, 1.2 to 2.0 m tall. Each clears the doors' casings, the windows, the TV, the kitchenette's shelves and the
        /// pieces against its wall.
        /// </summary>
        [Unity.Scripting.LifecycleManagement.NoAutoStaticsCleanup]
        private static readonly (string Wall, float Along, float Width, float Height)[] Posters =
        {
            ("South", -14.6f, 1.2f, 1.8f),
            ("South", -12.0f, 1.4f, 2.0f),
            ("South", -2.3f, 1.4f, 2.0f),
            ("South", 0.6f, 1.2f, 1.8f),
            ("West", 9.0f, 1.2f, 1.8f),
            ("East", 7.5f, 1.2f, 1.8f),
            ("East", 12.5f, 1.2f, 1.8f),
            ("North", 3.6f, 1.4f, 2.0f),
        };

        /// <summary>Rule 3.18.5: the downlights' columns on a 4 m pitch, west first, centered in the room and 1.6 m from the side walls.</summary>
        [Unity.Scripting.LifecycleManagement.NoAutoStaticsCleanup]
        private static readonly float[] LightColumns = { -19.2f, -15.2f, -11.2f, -7.2f, -3.2f, 0.8f, 4.8f };

        /// <summary>Rule 3.18.5: the downlights' rows on a 2 m pitch, south first, centered in the room and 1.4 m from the north and south walls.</summary>
        [Unity.Scripting.LifecycleManagement.NoAutoStaticsCleanup]
        private static readonly float[] LightRows = { 8.0f, 10.0f, 12.0f };

        /// <summary>Replaces <c>House/GameRoom</c>, the root <c>GameRoomFurniture</c> and <c>Lighting/GameRoom</c>.</summary>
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

        /// <summary>
        /// The floor, the ceiling, the south wall, the east wall, and the north wall from the west wall to the weight room's wall with
        /// its four windows. The west wall is the pool hall's and the north wall east of x -1.6 the weight room's; neither is built here.
        /// </summary>
        private static void BuildShell(Transform house)
        {
            var room = new GameObject(ShellName).transform;
            room.SetParent(house, false);
            var grid = Placeholder("Grid");
            var wall = Placeholder("Wall");
            var west = Plan.MinX;
            var east = Plan.MaxX;
            var south = Plan.MinZ;
            var north = Plan.MaxZ;
            var height = Plan.Ceiling;
            var outerEast = east + Wall;
            var outerSouth = south - Wall;
            var outerNorth = north + Wall;

            Slab(room, "Floor", west, outerEast, -Wall, 0f, outerSouth, north, grid, false);
            Slab(room, "Ceiling", west, outerEast, height, height + Wall, outerSouth, outerNorth, wall, true);

            // The south wall covers the south-east corner; the east wall stops at the weight room's wall, which covers the north-east corner.
            Slab(room, "WallSouth", west, outerEast, 0f, height, outerSouth, south, wall, true);
            Slab(room, "WallEast", east, outerEast, 0f, height, south, north, wall, true);

            // The north wall's exterior part: a base below the sills, a top above the heads, and the piers between the windows.
            Slab(room, "WallNorthBase", west, GymWallWest, 0f, WindowSill, north, outerNorth, wall, true);
            Slab(room, "WallNorthTop", west, GymWallWest, WindowHead, height, north, outerNorth, wall, true);
            var from = west;
            for (var i = 0; i < WindowCenters.Length; i++)
            {
                Slab(room, $"WallNorth{i + 1}", from, WindowCenters[i] - WindowHalfWidth, WindowSill, WindowHead, north, outerNorth, wall, true);
                from = WindowCenters[i] + WindowHalfWidth;
            }

            Slab(room, $"WallNorth{WindowCenters.Length + 1}", from, GymWallWest, WindowSill, WindowHead, north, outerNorth, wall, true);
            var plane = north + (Wall / 2f);
            for (var i = 0; i < WindowCenters.Length; i++)
            {
                Window(room, $"GameRoomWindow{i + 1}", WindowCenters[i] - WindowHalfWidth, WindowCenters[i] + WindowHalfWidth, WindowSill, WindowHead, plane);
            }
        }

        /// <summary>Writes every game room prefab and places the pieces under the root <c>GameRoomFurniture</c>.</summary>
        private static void BuildFurniture(Scene scene, Palette m)
        {
            var root = new GameObject(FurnitureRootName);
            SceneManager.MoveGameObjectToScene(root, scene);
            var parent = root.transform;

            // The kitchenette in the south-west corner: the drinks fridge against the west wall, the counter east of it, the shelves
            // over the counter, and three stools at the counter. Every front faces north (yaw 180 turns local -z north).
            Place(DrinksFridgePrefab(m), "DrinksFridge", parent, scene, new Vector3(West + 0.05f + (FridgeWidth / 2f), 0f, South + (FridgeBodyDepth / 2f)), FacingNorth);
            const float counterX = -18.1f;
            Place(KitchenettePrefab(m), "Kitchenette", parent, scene, new Vector3(counterX, 0f, South + (CounterBodyDepth / 2f)), FacingNorth);
            KitchenetteShelves(parent, new Vector3(counterX, 0f, South), m);
            var stool = Existing(StoolPath);
            for (var i = 0; i < 3; i++)
            {
                Place(stool, $"KitchenetteStool{i + 1}", parent, scene, new Vector3(counterX + ((i - 1) * 0.8f), 0f, 7.66f), FacingNorth);
            }

            // The pool table, its lamp and the cue rack on the solid part of the north wall, west of the windows.
            var poolTable = new Vector3(-13.4f, 0f, 10.0f);
            Place(PoolTablePrefab(m), "PoolTable", parent, scene, poolTable, 0f);
            PoolTableLamp(parent, new Vector3(poolTable.x, Plan.Ceiling, poolTable.z), m);
            CueRack(parent, new Vector3(-19.6f, 0f, North), m);

            // The pinball machines and the arcade row against the south wall, their backs to it.
            var pinball = PinballPrefab(m);
            for (var i = 0; i < PinballX.Length; i++)
            {
                Place(pinball, $"Pinball{i + 1}", parent, scene, new Vector3(PinballX[i], 0f, South + (PinballDepth / 2f)), FacingNorth);
            }

            var sides = new[] { m.Red, m.Teal, m.Gold, m.Purple };
            for (var i = 0; i < ArcadeX.Length; i++)
            {
                Place(ArcadePrefab($"GameArcadeCabinet{i + 1}", sides[i], m), $"ArcadeCabinet{i + 1}", parent, scene, new Vector3(ArcadeX[i], 0f, South + (ArcadeBodyDepth / 2f)), FacingNorth);
            }

            Place(PingPongPrefab(m), "PingPongTable", parent, scene, new Vector3(-6.8f, 0f, 10.6f), 0f);

            // The lounge at the east end: the sectional's long side faces the TV on the east wall, its return runs east along the south.
            Place(SofaPrefab("GameSectionalMain", SectionalLength, false, true, m), "SectionalMain", parent, scene, new Vector3(2.0f, 0f, 10.0f), FacingEast);
            Place(SofaPrefab("GameSectionalReturn", ReturnLength, true, false, m), "SectionalReturn", parent, scene, new Vector3(3.4f, 0f, 8.9f), FacingNorth);
            Place(CoffeeTablePrefab(m), "LoungeCoffeeTable", parent, scene, new Vector3(3.7f, 0f, 10.7f), FacingWest);
            var bagColors = new[] { m.Red, m.Teal, m.Gold, m.Purple };
            for (var i = 0; i < BeanBags.Length; i++)
            {
                Place(BeanBagPrefab($"GameBeanBag{i + 1}", bagColors[i]), $"BeanBag{i + 1}", parent, scene, BeanBags[i], FacingEast);
            }

            Place(ConsoleStandPrefab(m), "ConsoleStand", parent, scene, new Vector3(East - (StandDepth / 2f), 0f, 10.0f), FacingWest);
            Tv(parent, new Vector3(East, 0f, 10.0f), m);
            Rug(parent, new Vector3(3.5f, 0f, 10.0f), m);

            // The posters, framed like rule 3.14.9's pictures, each face in one of the room's accent colors.
            var faces = new[] { m.Red, m.Teal, m.Gold, m.Purple };
            for (var i = 0; i < Posters.Length; i++)
            {
                var poster = Posters[i];
                var (wallPoint, inward) = WallPoint(poster.Wall, poster.Along);
                HouseDecor.Framed(
                    parent, $"GamePoster{i + 1}", DecorKind.PICTURE, Room, wallPoint, inward,
                    poster.Width, poster.Height, PosterDepth, PosterBorder, faces[i % faces.Length], m.Frame);
            }
        }

        /// <summary>The point on a game room wall's face at picture height, and the wall's normal into the room.</summary>
        private static (Vector3 Point, Vector3 Inward) WallPoint(string wall, float along) => wall switch
        {
            "West" => (new Vector3(West, HouseDecor.PictureHeightCenter, along), Vector3.right),
            "East" => (new Vector3(East, HouseDecor.PictureHeightCenter, along), Vector3.left),
            "North" => (new Vector3(along, HouseDecor.PictureHeightCenter, North), Vector3.back),
            "South" => (new Vector3(along, HouseDecor.PictureHeightCenter, South), Vector3.forward),
            _ => throw new System.ArgumentException($"No game room wall named {wall}.", nameof(wall)),
        };

        /// <summary>Rule 3.18.5: the downlights on a 4 by 2 m grid under <c>Lighting/GameRoom</c>, south row first and west first in each row.</summary>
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
                    HouseLighting.Downlight(group, $"GameRoomDownlight{index++:00}", new Vector3(x, Plan.Ceiling - RecessDepth, z), trim);
                }
            }
        }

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

        /// <summary>
        /// A pinball machine, its player end at local -z and its backbox at +z: four steel legs, a wood cabinet, a playfield under
        /// glass with bumpers and flippers, the lockdown bar, flipper buttons, a coin door, and the backbox with a glowing backglass
        /// and score display.
        /// </summary>
        private static GameObject PinballPrefab(Palette m) =>
            FurnitureAsset(
                "GamePinball", FurnitureKind.GAME_PINBALL,
                (new Vector3(0f, BackboxTop / 2f, 0f), new Vector3(PinballReach, BackboxTop, PinballDepth)),
                (new Vector3(0f, PinballTop, -0.12f), new Vector2(PinballWidth, 1.16f)),
                root =>
                {
                    var half = PinballLength / 2f;
                    PlaygroundBuilder.Legs(root, (PinballWidth / 2f) - 0.05f, half - 0.06f, new Vector3(0.06f, PinballLegHeight, 0.06f), m.Steel);
                    var cabinetHeight = PinballTop - PinballLegHeight;
                    Cube(root, "Cabinet", new Vector3(0f, PinballLegHeight + (cabinetHeight / 2f), 0f), new Vector3(PinballWidth, cabinetHeight, PinballLength), m.DarkWood);
                    Cube(root, "Playfield", new Vector3(0f, PinballTop + 0.005f, -0.12f), new Vector3(PinballWidth - 0.08f, 0.01f, 1.08f), m.Teal);
                    NoShadow(Cube(root, "PlayfieldGlass", new Vector3(0f, PinballTop + 0.032f, -0.12f), new Vector3(PinballWidth - 0.06f, 0.006f, 1.1f), m.Glass));
                    foreach (var (name, sign) in new[] { ("West", -1f), ("East", 1f) })
                    {
                        Cube(root, $"Rail{name}", new Vector3(sign * ((PinballWidth / 2f) - 0.015f), PinballTop + 0.02f, -0.12f), new Vector3(0.03f, 0.04f, 1.12f), m.Steel);
                        Cube(root, $"Flipper{name}", new Vector3(sign * 0.08f, PinballTop + 0.016f, -0.5f), new Vector3(0.1f, 0.012f, 0.025f), m.Frame);
                        Cube(root, $"Button{name}", new Vector3(sign * ((PinballReach / 2f) - 0.01f), 0.93f, -half + 0.1f), new Vector3(0.02f, 0.03f, 0.03f), m.Red);
                    }

                    var bumpers = new[] { new Vector3(-0.12f, 0f, 0.1f), new Vector3(0.12f, 0f, 0.1f), new Vector3(0f, 0f, 0.25f) };
                    for (var i = 0; i < bumpers.Length; i++)
                    {
                        Cylinder(root, $"Bumper{i + 1}", new Vector3(bumpers[i].x, PinballTop + 0.02f, bumpers[i].z), 0.08f, 0.02f, m.Red);
                    }

                    Cube(root, "LockdownBar", new Vector3(0f, PinballTop + 0.015f, -half + 0.03f), new Vector3(PinballWidth - 0.04f, 0.03f, 0.06f), m.Steel);
                    Cube(root, "CoinDoor", new Vector3(0f, 0.86f, -half - 0.005f), new Vector3(0.3f, 0.16f, 0.01f), m.Steel);

                    var backZ = half - (BackboxDepth / 2f);
                    Cube(root, "BackboxNeck", new Vector3(0f, (PinballTop + BackboxBottom) / 2f, backZ), new Vector3(0.3f, BackboxBottom - PinballTop, 0.14f), m.DarkWood);
                    Cube(root, "Backbox", new Vector3(0f, (BackboxBottom + BackboxTop) / 2f, backZ), new Vector3(PinballWidth, BackboxTop - BackboxBottom, BackboxDepth), m.DarkWood);
                    var face = half - BackboxDepth - 0.005f;
                    PlaygroundBuilder.Glow(Cube(root, "Backglass", new Vector3(0f, 1.56f, face), new Vector3(PinballWidth - 0.1f, 0.6f, 0.01f), m.Neon));
                    PlaygroundBuilder.Glow(Cube(root, "ScoreDisplay", new Vector3(0f, 1.2f, face), new Vector3(0.5f, 0.1f, 0.01f), m.Emissive));
                });

        /// <summary>
        /// An upright arcade cabinet, its front at local -z: a black body with colored side panels, a control panel with a joystick
        /// and four buttons, a coin door, and a glowing screen and marquee.
        /// </summary>
        private static GameObject ArcadePrefab(string prefab, Material side, Palette m) =>
            FurnitureAsset(
                prefab, FurnitureKind.GAME_ARCADE_CABINET,
                (new Vector3(0f, ArcadeHeight / 2f, -(ArcadeDepth - ArcadeBodyDepth) / 2f), new Vector3(ArcadeWidth, ArcadeHeight, ArcadeDepth)),
                (new Vector3(0f, ArcadeHeight, (ArcadeBodyDepth - ArcadeUpperDepth) / 2f), new Vector2(ArcadeWidth, ArcadeUpperDepth)),
                root =>
                {
                    var inner = ArcadeWidth - 0.04f;
                    var front = -ArcadeBodyDepth / 2f;
                    var upperFront = (ArcadeBodyDepth / 2f) - ArcadeUpperDepth;
                    Cube(root, "Base", new Vector3(0f, ArcadeBaseHeight / 2f, 0f), new Vector3(inner, ArcadeBaseHeight, ArcadeBodyDepth), m.Soot);
                    var upperHeight = ArcadeHeight - ArcadeBaseHeight;
                    Cube(root, "Upper", new Vector3(0f, ArcadeBaseHeight + (upperHeight / 2f), upperFront + (ArcadeUpperDepth / 2f)), new Vector3(inner, upperHeight, ArcadeUpperDepth), m.Soot);
                    foreach (var (name, sign) in new[] { ("West", -1f), ("East", 1f) })
                    {
                        Cube(root, $"Side{name}", new Vector3(sign * ((ArcadeWidth / 2f) - 0.01f), ArcadeHeight / 2f, 0f), new Vector3(0.02f, ArcadeHeight, ArcadeBodyDepth), side);
                    }

                    Cube(root, "ControlPanel", new Vector3(0f, ArcadeBaseHeight + 0.03f, front + 0.15f), new Vector3(inner, 0.06f, 0.3f), m.DarkWood);
                    var panelTop = ArcadeBaseHeight + 0.06f;
                    Cylinder(root, "Joystick", new Vector3(-0.15f, panelTop + 0.04f, front + 0.13f), 0.02f, 0.08f, m.Steel);
                    PlaygroundBuilder.Part(PrimitiveType.Sphere, "JoystickBall", root, new Vector3(-0.15f, panelTop + 0.09f, front + 0.13f), new Vector3(0.04f, 0.04f, 0.04f), m.Red);
                    var buttons = new[] { m.Red, m.Teal, m.Gold, m.Purple };
                    for (var i = 0; i < buttons.Length; i++)
                    {
                        Cylinder(root, $"Button{i + 1}", new Vector3(0.02f + (i * 0.06f), panelTop + 0.0075f, front + 0.13f), 0.035f, 0.015f, buttons[i]);
                    }

                    Cube(root, "CoinDoor", new Vector3(0f, 0.45f, front - 0.005f), new Vector3(0.24f, 0.3f, 0.01f), m.Steel);
                    PlaygroundBuilder.Glow(Cube(root, "Screen", new Vector3(0f, 1.33f, upperFront - 0.005f), new Vector3(0.56f, 0.44f, 0.01f), m.Screen));
                    PlaygroundBuilder.Glow(Cube(root, "Marquee", new Vector3(0f, 1.72f, upperFront - 0.005f), new Vector3(inner - 0.06f, 0.16f, 0.01f), m.Neon));
                });

        /// <summary>
        /// A 9 ft pool table, its length along local x: felt on the bed, four wood rails, six pockets, an apron on four legs, fifteen
        /// racked balls at the foot spot, the cue ball at the head spot, and a cube of chalk on a rail.
        /// </summary>
        private static GameObject PoolTablePrefab(Palette m) =>
            FurnitureAsset(
                "GamePoolTable", FurnitureKind.GAME_POOL_TABLE,
                (new Vector3(0f, PoolRailTop / 2f, 0f), new Vector3(PoolLength, PoolRailTop, PoolWidth)),
                (new Vector3(0f, PoolFeltTop, 0f), new Vector2(PoolBedLength, PoolBedWidth)),
                root =>
                {
                    PlaygroundBuilder.Legs(root, 1.15f, 0.55f, new Vector3(0.16f, 0.54f, 0.16f), m.DarkWood);
                    Cube(root, "Apron", new Vector3(0f, 0.63f, 0f), new Vector3(PoolLength - 0.1f, 0.18f, PoolWidth - 0.1f), m.DarkWood);
                    Cube(root, "Felt", new Vector3(0f, PoolFeltTop - 0.02f, 0f), new Vector3(PoolBedLength, 0.04f, PoolBedWidth), m.Felt);
                    var rail = (PoolWidth - PoolBedWidth) / 2f;
                    var railY = PoolRailTop - 0.03f;
                    foreach (var (name, sign) in new[] { ("South", -1f), ("North", 1f) })
                    {
                        Cube(root, $"Rail{name}", new Vector3(0f, railY, sign * ((PoolWidth - rail) / 2f)), new Vector3(PoolLength, 0.06f, rail), m.Wood);
                    }

                    var endRail = (PoolLength - PoolBedLength) / 2f;
                    foreach (var (name, sign) in new[] { ("West", -1f), ("East", 1f) })
                    {
                        Cube(root, $"Rail{name}", new Vector3(sign * ((PoolLength - endRail) / 2f), railY, 0f), new Vector3(endRail, 0.06f, PoolBedWidth), m.Wood);
                    }

                    var pocketX = new[] { -PoolBedLength / 2f, 0f, PoolBedLength / 2f };
                    var pocket = 1;
                    foreach (var z in new[] { -PoolBedWidth / 2f, PoolBedWidth / 2f })
                    {
                        foreach (var x in pocketX)
                        {
                            Cylinder(root, $"Pocket{pocket++}", new Vector3(x, PoolRailTop - 0.035f, z), PocketDiameter, 0.07f, m.Soot);
                        }
                    }

                    // The rack: five rows from the apex at the foot spot, the eight ball in the middle of the third row.
                    var colors = new[] { m.Gold, m.Teal, m.Red, m.Purple };
                    var ballY = PoolFeltTop + (BallDiameter / 2f);
                    var row = BallDiameter * 0.866f;
                    var footX = PoolBedLength / 4f;
                    var ball = 1;
                    for (var r = 0; r < 5; r++)
                    {
                        for (var j = 0; j <= r; j++)
                        {
                            var material = r == 2 && j == 1 ? m.Soot : colors[ball % colors.Length];
                            Sphere(root, $"Ball{ball}", new Vector3(footX + (r * row), ballY, (j - (r / 2f)) * BallDiameter), BallDiameter, material);
                            ball++;
                        }
                    }

                    Sphere(root, "CueBall", new Vector3(-footX, ballY, 0f), BallDiameter, m.Frame);
                    Cube(root, "Chalk", new Vector3(-1.0f, PoolRailTop + 0.011f, -(PoolWidth - rail) / 2f), new Vector3(0.022f, 0.022f, 0.022f), m.Teal);
                });

        /// <summary>
        /// A regulation ping-pong table, its length along local x: a blue top with white lines, a net on two posts across the middle,
        /// a steel undercarriage, two paddles and a ball.
        /// </summary>
        private static GameObject PingPongPrefab(Palette m) =>
            FurnitureAsset(
                "GamePingPongTable", FurnitureKind.GAME_PING_PONG_TABLE,
                (new Vector3(0f, PingPongTop / 2f, 0f), new Vector3(PingPongLength, PingPongTop, PingPongWidth)),
                (new Vector3(0f, PingPongTop, 0f), new Vector2(PingPongLength, PingPongWidth)),
                root =>
                {
                    Cube(root, "Top", new Vector3(0f, PingPongTop - 0.015f, 0f), new Vector3(PingPongLength, 0.03f, PingPongWidth), m.TableBlue);
                    var lineY = PingPongTop + (LineThickness / 2f);
                    foreach (var (name, sign) in new[] { ("South", -1f), ("North", 1f) })
                    {
                        Cube(root, $"Line{name}", new Vector3(0f, lineY, sign * ((PingPongWidth - LineWidth) / 2f)), new Vector3(PingPongLength, LineThickness, LineWidth), m.Frame);
                    }

                    foreach (var (name, sign) in new[] { ("West", -1f), ("East", 1f) })
                    {
                        Cube(root, $"Line{name}", new Vector3(sign * ((PingPongLength - LineWidth) / 2f), lineY, 0f), new Vector3(LineWidth, LineThickness, PingPongWidth), m.Frame);
                    }

                    Cube(root, "LineCenter", new Vector3(0f, lineY, 0f), new Vector3(PingPongLength, LineThickness, 0.003f), m.Frame);
                    var netLength = PingPongWidth + (2f * NetHeight);
                    Cube(root, "Net", new Vector3(0f, PingPongTop + (NetHeight / 2f), 0f), new Vector3(0.01f, NetHeight, netLength), m.Soot);
                    foreach (var (name, sign) in new[] { ("South", -1f), ("North", 1f) })
                    {
                        Cube(root, $"NetPost{name}", new Vector3(0f, PingPongTop + 0.085f, sign * ((netLength / 2f) + 0.015f)), new Vector3(0.03f, 0.17f, 0.03f), m.Steel);
                    }

                    PlaygroundBuilder.Legs(root, 1.2f, 0.65f, new Vector3(0.05f, PingPongTop - 0.03f, 0.05f), m.Steel);
                    Cube(root, "Brace", new Vector3(0f, 0.3f, 0f), new Vector3(2.4f, 0.04f, 0.04f), m.Steel);
                    Cylinder(root, "Paddle1", new Vector3(-0.8f, PingPongTop + 0.01f, 0.3f), 0.16f, 0.01f, m.Red);
                    Cube(root, "Paddle1Handle", new Vector3(-0.8f, PingPongTop + 0.01f, 0.42f), new Vector3(0.03f, 0.02f, 0.1f), m.Wood);
                    Cylinder(root, "Paddle2", new Vector3(0.8f, PingPongTop + 0.01f, -0.3f), 0.16f, 0.01f, m.Soot);
                    Cube(root, "Paddle2Handle", new Vector3(0.8f, PingPongTop + 0.01f, -0.42f), new Vector3(0.03f, 0.02f, 0.1f), m.Wood);
                    Sphere(root, "Ball", new Vector3(0.3f, PingPongTop + 0.02f, 0.1f), 0.04f, m.Frame);
                });

        /// <summary>
        /// One piece of the L sectional, its length along local x and its back at local +z: a plinth, an upholstered base, seat and
        /// back cushions, the back, and an arm at each end (local -x when <paramref name="armLow"/>, +x when <paramref name="armHigh"/>) that does not meet the other piece.
        /// </summary>
        private static GameObject SofaPrefab(string prefab, float length, bool armLow, bool armHigh, Palette m)
        {
            var arms = (armLow ? 1 : 0) + (armHigh ? 1 : 0);
            var seatLength = length - (arms * SofaArm);
            var seatX = ((armLow ? SofaArm : 0f) - (armHigh ? SofaArm : 0f)) / 2f;
            var seatDepth = SofaDepth - SofaBack;
            var seatZ = -SofaBack / 2f;
            return FurnitureAsset(
                prefab, FurnitureKind.GAME_SECTIONAL,
                (new Vector3(0f, SofaHeight / 2f, 0f), new Vector3(length, SofaHeight, SofaDepth)),
                (new Vector3(seatX, SofaSeat, seatZ), new Vector2(seatLength, seatDepth)),
                root =>
                {
                    Cube(root, "Plinth", new Vector3(0f, SofaPlinth / 2f, 0f), new Vector3(length - 0.04f, SofaPlinth, SofaDepth - 0.04f), m.Soot);
                    Cube(root, "Base", new Vector3(0f, (SofaPlinth + SofaBaseTop) / 2f, 0f), new Vector3(length, SofaBaseTop - SofaPlinth, SofaDepth), m.Fabric);
                    var backHeight = SofaHeight - SofaBaseTop;
                    Cube(root, "Back", new Vector3(0f, SofaBaseTop + (backHeight / 2f), (SofaDepth - SofaBack) / 2f), new Vector3(length, backHeight, SofaBack), m.Fabric);
                    var count = Mathf.Max(1, Mathf.RoundToInt(seatLength / 0.9f));
                    var each = seatLength / count;
                    for (var i = 0; i < count; i++)
                    {
                        var x = seatX - (seatLength / 2f) + (each * (i + 0.5f));
                        Cube(root, $"Seat{i + 1}", new Vector3(x, (SofaBaseTop + SofaSeat) / 2f, seatZ), new Vector3(each - 0.01f, SofaSeat - SofaBaseTop, seatDepth), m.Fabric);
                        Cube(root, $"Pillow{i + 1}", new Vector3(x, SofaSeat + 0.19f, (SofaDepth / 2f) - SofaBack - 0.075f), new Vector3(each - 0.04f, 0.38f, 0.15f), m.Leather);
                    }

                    var armHeight = SofaArmHeight - SofaPlinth;
                    var armX = (length - SofaArm) / 2f;
                    if (armLow)
                    {
                        Cube(root, "ArmLow", new Vector3(-armX, SofaPlinth + (armHeight / 2f), 0f), new Vector3(SofaArm, armHeight, SofaDepth), m.Fabric);
                    }

                    if (armHigh)
                    {
                        Cube(root, "ArmHigh", new Vector3(armX, SofaPlinth + (armHeight / 2f), 0f), new Vector3(SofaArm, armHeight, SofaDepth), m.Fabric);
                    }
                });
        }

        /// <summary>A bean bag in <paramref name="cover"/>: a squashed round body and a slumped back toward local +z.</summary>
        private static GameObject BeanBagPrefab(string prefab, Material cover) =>
            FurnitureAsset(
                prefab, FurnitureKind.GAME_BEAN_BAG,
                (new Vector3(0f, BeanBagHeight / 2f, 0f), new Vector3(BeanBagDiameter, BeanBagHeight, BeanBagDiameter)),
                (new Vector3(0f, 0.5f, -0.1f), new Vector2(0.6f, 0.6f)),
                root =>
                {
                    PlaygroundBuilder.Part(PrimitiveType.Sphere, "Body", root, new Vector3(0f, 0.275f, 0f), new Vector3(BeanBagDiameter, 0.55f, BeanBagDiameter), cover);
                    PlaygroundBuilder.Part(PrimitiveType.Sphere, "Back", root, new Vector3(0f, 0.42f, 0.25f), new Vector3(0.8f, 0.6f, 0.4f), cover);
                });

        /// <summary>The lounge's coffee table, its length along local x: a wood top, a lower shelf, four legs and a game controller.</summary>
        private static GameObject CoffeeTablePrefab(Palette m) =>
            FurnitureAsset(
                "GameCoffeeTable", FurnitureKind.COFFEE_TABLE,
                (new Vector3(0f, CoffeeTableHeight / 2f, 0f), new Vector3(CoffeeTableLength, CoffeeTableHeight, CoffeeTableDepth)),
                (new Vector3(0f, CoffeeTableHeight, 0f), new Vector2(CoffeeTableLength, CoffeeTableDepth)),
                root =>
                {
                    Cube(root, "Top", new Vector3(0f, CoffeeTableHeight - 0.025f, 0f), new Vector3(CoffeeTableLength, 0.05f, CoffeeTableDepth), m.Wood);
                    Cube(root, "Shelf", new Vector3(0f, 0.12f, 0f), new Vector3(CoffeeTableLength - 0.1f, 0.03f, CoffeeTableDepth - 0.1f), m.DarkWood);
                    PlaygroundBuilder.Legs(root, (CoffeeTableLength / 2f) - 0.05f, (CoffeeTableDepth / 2f) - 0.05f, new Vector3(0.06f, CoffeeTableHeight - 0.05f, 0.06f), m.DarkWood);
                    Controller(root, "Controller", new Vector3(0.3f, CoffeeTableHeight, 0.1f), m.Soot, m);
                });

        /// <summary>
        /// The long, low console stand under the TV, its length along local x and its back at local +z: a plinth, a wood body with four
        /// doors, a sound bar, three game consoles at the back of its top and two controllers at the front.
        /// </summary>
        private static GameObject ConsoleStandPrefab(Palette m) =>
            FurnitureAsset(
                "GameConsoleStand", FurnitureKind.GAME_CONSOLE_STAND,
                (new Vector3(0f, StandHeight / 2f, -0.01f), new Vector3(StandLength, StandHeight, StandDepth + 0.02f)),
                (new Vector3(0f, StandHeight, 0f), new Vector2(StandLength, StandDepth)),
                root =>
                {
                    Cube(root, "Plinth", new Vector3(0f, 0.03f, 0f), new Vector3(StandLength - 0.04f, 0.06f, StandDepth - 0.04f), m.Soot);
                    Cube(root, "Body", new Vector3(0f, (0.06f + StandHeight) / 2f, 0f), new Vector3(StandLength, StandHeight - 0.06f, StandDepth), m.DarkWood);
                    var door = StandLength / 4f;
                    for (var i = 0; i < 4; i++)
                    {
                        var x = (-StandLength / 2f) + (door * (i + 0.5f));
                        Cube(root, $"Door{i + 1}", new Vector3(x, 0.28f, (-StandDepth / 2f) - 0.006f), new Vector3(door - 0.02f, 0.36f, 0.012f), m.Wood);
                        Cube(root, $"Pull{i + 1}", new Vector3(x, 0.44f, (-StandDepth / 2f) - 0.016f), new Vector3(0.12f, 0.012f, 0.008f), m.Steel);
                    }

                    Cube(root, "SoundBar", new Vector3(0f, StandHeight + 0.035f, 0.08f), new Vector3(1.1f, 0.07f, 0.1f), m.Soot);
                    Cube(root, "ConsoleTower", new Vector3(-0.85f, StandHeight + 0.16f, 0.06f), new Vector3(0.1f, 0.32f, 0.26f), m.Frame);
                    PlaygroundBuilder.Glow(Cube(root, "ConsoleTowerLight", new Vector3(-0.85f, StandHeight + 0.16f, -0.075f), new Vector3(0.02f, 0.26f, 0.004f), m.Screen));
                    Cube(root, "ConsoleBox", new Vector3(0.8f, StandHeight + 0.04f, 0.06f), new Vector3(0.36f, 0.08f, 0.28f), m.Soot);
                    Cube(root, "HandheldDock", new Vector3(-0.55f, StandHeight + 0.05f, 0.1f), new Vector3(0.18f, 0.1f, 0.05f), m.Soot);
                    Cube(root, "Handheld", new Vector3(-0.55f, StandHeight + 0.1f, 0.08f), new Vector3(0.24f, 0.1f, 0.015f), m.Red);
                    Controller(root, "Controller1", new Vector3(0.25f, StandHeight, -0.15f), m.Soot, m);
                    Controller(root, "Controller2", new Vector3(0.5f, StandHeight, -0.15f), m.Frame, m);
                });

        /// <summary>
        /// The kitchenette's counter, its front at local -z: a recessed plinth, a wood body with six doors, a stone counter with a
        /// steel sink basin and a gooseneck faucet, and a microwave.
        /// </summary>
        private static GameObject KitchenettePrefab(Palette m)
        {
            var reach = CounterBodyDepth + CounterOverhang;
            var back = CounterBodyDepth / 2f;
            var front = -back;
            return FurnitureAsset(
                "GameKitchenette", FurnitureKind.GAME_KITCHENETTE,
                (new Vector3(0f, CounterHeight / 2f, -CounterOverhang / 2f), new Vector3(CounterLength, CounterHeight, reach)),
                (new Vector3(0f, CounterHeight, -CounterOverhang / 2f), new Vector2(CounterLength, reach)),
                root =>
                {
                    Cube(root, "Plinth", new Vector3(0f, 0.05f, 0.03f), new Vector3(CounterLength, 0.1f, CounterBodyDepth - 0.06f), m.Soot);
                    var bodyTop = CounterHeight - CounterThickness;
                    Cube(root, "Body", new Vector3(0f, (0.1f + bodyTop) / 2f, 0f), new Vector3(CounterLength, bodyTop - 0.1f, CounterBodyDepth), m.Wood);
                    Cube(root, "Counter", new Vector3(0f, CounterHeight - (CounterThickness / 2f), -CounterOverhang / 2f), new Vector3(CounterLength, CounterThickness, reach), m.Stone);
                    const int doors = 6;
                    var door = CounterLength / doors;
                    for (var i = 0; i < doors; i++)
                    {
                        var x = (-CounterLength / 2f) + (door * (i + 0.5f));
                        Cube(root, $"Door{i + 1}", new Vector3(x, 0.47f, front - 0.006f), new Vector3(door - 0.02f, 0.68f, 0.012f), m.DarkWood);
                        Cube(root, $"Pull{i + 1}", new Vector3(x, 0.7f, front - 0.016f), new Vector3(0.012f, 0.14f, 0.008f), m.Steel);
                    }

                    const float sinkX = -1.1f;
                    Cube(root, "Basin", new Vector3(sinkX, CounterHeight + 0.002f, -0.03f), new Vector3(0.6f, 0.004f, 0.42f), m.Steel);
                    Cylinder(root, "Drain", new Vector3(sinkX, CounterHeight + 0.005f, -0.03f), 0.06f, 0.002f, m.Soot);
                    Cylinder(root, "Faucet", new Vector3(sinkX, CounterHeight + 0.15f, back - 0.1f), 0.03f, 0.3f, m.Steel);
                    Cube(root, "Spout", new Vector3(sinkX, CounterHeight + 0.29f, back - 0.2f), new Vector3(0.03f, 0.03f, 0.2f), m.Steel);
                    Cube(root, "Microwave", new Vector3(1.2f, CounterHeight + 0.15f, 0.12f), new Vector3(0.5f, 0.3f, 0.38f), m.Steel);
                    Cube(root, "MicrowaveWindow", new Vector3(1.15f, CounterHeight + 0.15f, -0.0725f), new Vector3(0.3f, 0.2f, 0.005f), m.Soot);
                });
        }

        /// <summary>
        /// A glass-door drinks fridge, its front at local -z: a steel and black case, a glass door in a steel frame with a long handle,
        /// four glass shelves, a glowing strip inside the top, and five levels of drinks: rows of cans and rows of bottles.
        /// </summary>
        private static GameObject DrinksFridgePrefab(Palette m) =>
            FurnitureAsset(
                "GameDrinksFridge", FurnitureKind.GAME_DRINKS_FRIDGE,
                (new Vector3(0f, FridgeHeight / 2f, -(FridgeReach - FridgeBodyDepth) / 2f), new Vector3(FridgeWidth, FridgeHeight, FridgeReach)),
                (new Vector3(0f, FridgeHeight, 0f), new Vector2(FridgeWidth, FridgeBodyDepth)),
                root =>
                {
                    var half = FridgeBodyDepth / 2f;
                    Cube(root, "Back", new Vector3(0f, FridgeHeight / 2f, half - 0.02f), new Vector3(FridgeWidth, FridgeHeight, 0.04f), m.Soot);
                    foreach (var (name, sign) in new[] { ("West", -1f), ("East", 1f) })
                    {
                        Cube(root, $"Side{name}", new Vector3(sign * ((FridgeWidth / 2f) - 0.02f), FridgeHeight / 2f, 0f), new Vector3(0.04f, FridgeHeight, FridgeBodyDepth), m.Steel);
                    }

                    Cube(root, "Top", new Vector3(0f, FridgeHeight - 0.03f, 0f), new Vector3(FridgeWidth, 0.06f, FridgeBodyDepth), m.Steel);
                    Cube(root, "Base", new Vector3(0f, 0.06f, 0f), new Vector3(FridgeWidth, 0.12f, FridgeBodyDepth), m.Soot);
                    var doorZ = -half + 0.005f;
                    NoShadow(Cube(root, "DoorGlass", new Vector3(0f, 1.03f, doorZ), new Vector3(FridgeWidth - 0.08f, 1.8f, 0.01f), m.Glass));
                    Cube(root, "DoorFrameTop", new Vector3(0f, FridgeHeight - 0.08f, doorZ), new Vector3(FridgeWidth, 0.04f, 0.03f), m.Steel);
                    Cube(root, "DoorFrameBottom", new Vector3(0f, 0.11f, doorZ), new Vector3(FridgeWidth, 0.04f, 0.03f), m.Steel);
                    foreach (var (name, sign) in new[] { ("West", -1f), ("East", 1f) })
                    {
                        Cube(root, $"DoorFrame{name}", new Vector3(sign * ((FridgeWidth / 2f) - 0.02f), 1.03f, doorZ), new Vector3(0.04f, 1.8f, 0.03f), m.Steel);
                    }

                    Cube(root, "Handle", new Vector3((FridgeWidth / 2f) - 0.07f, 1.1f, -half - 0.03f), new Vector3(0.025f, 0.8f, 0.04f), m.Steel);
                    PlaygroundBuilder.Glow(Cube(root, "FridgeLight", new Vector3(0f, FridgeHeight - 0.075f, -half + 0.06f), new Vector3(FridgeWidth - 0.2f, 0.015f, 0.02f), m.Emissive));

                    // Five levels: on the base, then on four glass shelves; cans on the odd levels, bottles on the others.
                    var levels = new[] { 0.12f, 0.5f, 0.88f, 1.26f, 1.64f };
                    var cans = new[] { m.Red, m.Teal, m.Gold, m.Purple, m.Steel };
                    var bottles = new[] { m.Foliage, m.DarkWood, m.Gold };
                    var pitch = (FridgeWidth - 0.1f) / FridgeColumns;
                    for (var level = 0; level < levels.Length; level++)
                    {
                        var y = levels[level];
                        if (level > 0)
                        {
                            NoShadow(Cube(root, $"Shelf{level}", new Vector3(0f, y - 0.005f, 0.02f), new Vector3(FridgeWidth - 0.08f, 0.01f, FridgeBodyDepth - 0.1f), m.Glass));
                        }

                        var rowIndex = 0;
                        foreach (var z in new[] { -0.15f, 0.08f })
                        {
                            rowIndex++;
                            for (var i = 0; i < FridgeColumns; i++)
                            {
                                var x = (-FridgeWidth / 2f) + 0.05f + (pitch * (i + 0.5f));
                                if (level % 2 == 0)
                                {
                                    Cylinder(root, $"Can{level + 1}_{rowIndex}_{i + 1}", new Vector3(x, y + (CanHeight / 2f), z), CanDiameter, CanHeight, cans[(i + level) % cans.Length]);
                                }
                                else
                                {
                                    var material = bottles[(i + level) % bottles.Length];
                                    Cylinder(root, $"Bottle{level + 1}_{rowIndex}_{i + 1}", new Vector3(x, y + (BottleHeight / 2f), z), BottleDiameter, BottleHeight, material);
                                    Cylinder(root, $"Neck{level + 1}_{rowIndex}_{i + 1}", new Vector3(x, y + BottleHeight + (NeckHeight / 2f), z), NeckDiameter, NeckHeight, material);
                                }
                            }
                        }
                    }
                });

        /// <summary>
        /// The kitchenette's open shelves on the south wall over the counter, collider-less: three wood shelves between two end panels
        /// from 1.5 to 2.5 m, holding glasses, cocktail bottles and snack boxes. <paramref name="wallPoint"/> is on the wall's face at the floor.
        /// </summary>
        private static void KitchenetteShelves(Transform parent, Vector3 wallPoint, Palette m)
        {
            var piece = DecorPiece(parent, "KitchenetteShelves", DecorKind.GAME_SHELVES, wallPoint, Quaternion.LookRotation(Vector3.forward, Vector3.up));
            var z = ShelfDepth / 2f;
            foreach (var (name, sign) in new[] { ("West", -1f), ("East", 1f) })
            {
                Cube(piece, $"End{name}", new Vector3(sign * ((ShelfLength / 2f) + (ShelfThickness / 2f)), 2.0f, z), new Vector3(ShelfThickness, 1.0f, ShelfDepth), m.Wood);
            }

            var shelves = new[] { 1.55f, 2.0f, 2.45f };
            for (var s = 0; s < shelves.Length; s++)
            {
                var top = shelves[s] + (ShelfThickness / 2f);
                Cube(piece, $"Shelf{s + 1}", new Vector3(0f, shelves[s], z), new Vector3(ShelfLength, ShelfThickness, ShelfDepth), m.Wood);
                const int count = 10;
                var pitch = (ShelfLength - 0.2f) / count;
                for (var i = 0; i < count; i++)
                {
                    var x = (-ShelfLength / 2f) + 0.1f + (pitch * (i + 0.5f));
                    switch (s)
                    {
                        case 0:
                            NoShadow(Cylinder(piece, $"Glass{i + 1}", new Vector3(x, top + 0.07f, z), 0.08f, 0.14f, m.Glass));
                            break;
                        case 1:
                            var bottle = (i % 3) switch { 0 => m.Foliage, 1 => m.Gold, _ => m.DarkWood };
                            Cylinder(piece, $"Bottle{i + 1}", new Vector3(x, top + 0.12f, z), 0.08f, 0.24f, bottle);
                            Cylinder(piece, $"Neck{i + 1}", new Vector3(x, top + 0.28f, z), 0.03f, 0.08f, bottle);
                            break;
                        default:
                            var box = (i % 4) switch { 0 => m.Red, 1 => m.Teal, 2 => m.Gold, _ => m.Purple };
                            Cube(piece, $"Snack{i + 1}", new Vector3(x, top + 0.125f, z), new Vector3(0.18f, 0.25f, 0.12f), box);
                            break;
                    }
                }
            }
        }

        /// <summary>
        /// The pool rack on the wall: a dark wood board from 0.35 to 1.85 m, two holders and five cues standing in them, collider-less.
        /// <paramref name="wallPoint"/> is on the north wall's face at the floor.
        /// </summary>
        private static void CueRack(Transform parent, Vector3 wallPoint, Palette m)
        {
            var piece = DecorPiece(parent, "CueRack", DecorKind.GAME_CUE_RACK, wallPoint, Quaternion.LookRotation(Vector3.back, Vector3.up));
            Cube(piece, "Board", new Vector3(0f, 1.1f, 0.01f), new Vector3(0.8f, 1.5f, 0.02f), m.DarkWood);
            Cube(piece, "HolderBottom", new Vector3(0f, 0.4f, 0.06f), new Vector3(0.8f, 0.05f, 0.08f), m.Wood);
            Cube(piece, "HolderTop", new Vector3(0f, 1.7f, 0.06f), new Vector3(0.8f, 0.05f, 0.08f), m.Wood);
            for (var i = 0; i < 5; i++)
            {
                var x = -0.3f + (i * 0.15f);
                Cylinder(piece, $"Cue{i + 1}", new Vector3(x, 1.1f, 0.06f), 0.025f, 1.45f, m.Wood);
                Cylinder(piece, $"CueButt{i + 1}", new Vector3(x, 0.62f, 0.06f), 0.032f, 0.45f, m.DarkWood);
            }
        }

        /// <summary>
        /// The billiard lamp over the pool table, collider-less: a 1.8 m bar hung on two rods from the ceiling with three shades whose
        /// undersides glow; it gives no light. <paramref name="ceilingPoint"/> is the ceiling point over the table's center.
        /// </summary>
        private static void PoolTableLamp(Transform parent, Vector3 ceilingPoint, Palette m)
        {
            var piece = DecorPiece(parent, "PoolTableLamp", DecorKind.PENDANT, ceilingPoint, Quaternion.identity);
            var drop = ceilingPoint.y - LampBottom;
            Cube(piece, "Bar", new Vector3(0f, -drop + 0.22f, 0f), new Vector3(LampLength, 0.04f, 0.06f), m.DarkWood);
            foreach (var (name, sign) in new[] { ("West", -1f), ("East", 1f) })
            {
                var rodLength = drop - 0.24f;
                Cylinder(piece, $"Rod{name}", new Vector3(sign * 0.7f, -rodLength / 2f, 0f), 0.012f, rodLength, m.Steel);
            }

            for (var i = 0; i < 3; i++)
            {
                var x = (i - 1) * 0.6f;
                Cylinder(piece, $"Shade{i + 1}", new Vector3(x, -drop + 0.1f, 0f), 0.36f, 0.2f, m.Felt);
                PlaygroundBuilder.Glow(Cylinder(piece, $"Bulb{i + 1}", new Vector3(x, -drop + 0.005f, 0f), 0.3f, 0.01f, m.Emissive));
            }
        }

        /// <summary>
        /// The lounge's wall-mounted TV, about 2.0 m wide, collider-less: a bracket, a black panel and a glowing screen, centered at
        /// 1.55 m. <paramref name="wallPoint"/> is on the east wall's face at the floor.
        /// </summary>
        private static void Tv(Transform parent, Vector3 wallPoint, Palette m)
        {
            var piece = DecorPiece(parent, "LoungeTv", DecorKind.GAME_TV, wallPoint, Quaternion.LookRotation(Vector3.left, Vector3.up));
            Cube(piece, "Bracket", new Vector3(0f, TvCenterY, 0.02f), new Vector3(0.4f, 0.3f, 0.04f), m.Soot);
            Cube(piece, "Panel", new Vector3(0f, TvCenterY, 0.065f), new Vector3(TvWidth, TvHeight, 0.05f), m.Soot);
            PlaygroundBuilder.Glow(Cube(piece, "Screen", new Vector3(0f, TvCenterY, 0.092f), new Vector3(TvWidth - 0.06f, TvHeight - 0.06f, 0.004f), m.Screen));
        }

        /// <summary>The rug under the lounge, one thin collider-less slab on the floor.</summary>
        private static void Rug(Transform parent, Vector3 center, Palette m)
        {
            var piece = DecorPiece(parent, "LoungeRug", DecorKind.CARPET, center, Quaternion.identity);
            Cube(piece, "Rug", new Vector3(0f, RugThickness / 2f, 0f), new Vector3(4.4f, RugThickness, 4.2f), m.Rug);
        }

        /// <summary>A game controller lying flat on a top at <paramref name="at"/>: a body, two grips and two thumbsticks.</summary>
        private static void Controller(Transform root, string prefix, Vector3 at, Material body, Palette m)
        {
            Cube(root, $"{prefix}Body", at + new Vector3(0f, 0.015f, 0f), new Vector3(0.15f, 0.03f, 0.07f), body);
            foreach (var (name, sign) in new[] { ("West", -1f), ("East", 1f) })
            {
                Cube(root, $"{prefix}Grip{name}", at + new Vector3(sign * 0.06f, 0.015f, -0.04f), new Vector3(0.04f, 0.03f, 0.06f), body);
                Cylinder(root, $"{prefix}Stick{name}", at + new Vector3(sign * 0.03f, 0.035f, 0f), 0.02f, 0.01f, m.Steel);
            }
        }

        /// <summary>A collider-less piece root under <paramref name="parent"/> holding <see cref="DecorAuthoring"/> of its kind in the game room.</summary>
        private static Transform DecorPiece(Transform parent, string name, DecorKind kind, Vector3 position, Quaternion rotation)
        {
            var piece = new GameObject(name);
            piece.transform.SetParent(parent, false);
            piece.transform.SetLocalPositionAndRotation(position, rotation);
            piece.AddComponent<DecorAuthoring>().Configure(kind, Room);
            return piece.transform;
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
                return PrefabUtility.SaveAsPrefabAsset(root, $"{PrefabFolder}/{root.name}.prefab");
            }
            finally
            {
                Object.DestroyImmediate(root);
            }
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

        private static Renderer Sphere(Transform root, string name, Vector3 center, float diameter, Material material) =>
            PlaygroundBuilder.Part(PrimitiveType.Sphere, name, root, center, new Vector3(diameter, diameter, diameter), material);

        /// <summary>Glass casts no shadow, so the light behind it reaches the room.</summary>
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

        /// <summary>A flat color at <c>Assets/Art/Placeholder/&lt;name&gt;.mat</c>: an existing asset is loaded as it is; a missing one is created in <paramref name="rgb"/>.</summary>
        private static Material Flat(string name, int rgb)
        {
            var existing = AssetDatabase.LoadAssetAtPath<Material>($"{PlaygroundBuilder.ArtFolder}/{name}.mat");
            return existing != null ? existing : PlaygroundBuilder.LitMaterial(name, PlaygroundBuilder.Hex(rgb));
        }

        /// <summary>
        /// A glowing color for the screens and the backglasses: an existing asset is loaded as it is; a missing one is created in
        /// <paramref name="rgb"/> with HDR emission, its mode realtime direct so URP keeps <c>_EMISSION</c> on (agent lesson 28).
        /// </summary>
        private static Material Glowing(string name, int rgb)
        {
            var existing = AssetDatabase.LoadAssetAtPath<Material>($"{PlaygroundBuilder.ArtFolder}/{name}.mat");
            if (existing != null)
            {
                return existing;
            }

            var color = PlaygroundBuilder.Hex(rgb);
            var material = PlaygroundBuilder.LitMaterial(name, color);
            material.EnableKeyword("_EMISSION");
            material.SetColor("_EmissionColor", color * ScreenGlow);
            material.globalIlluminationFlags = MaterialGlobalIlluminationFlags.RealtimeDirectEmission;
            EditorUtility.SetDirty(material);
            return material;
        }

        /// <summary>The game room's materials, loaded once per build.</summary>
        private sealed class Palette
        {
            internal Palette()
            {
                Wood = Placeholder("Wood");
                DarkWood = Placeholder("DarkWood");
                Stone = Placeholder("Stone");
                Frame = Placeholder("Frame");
                Fabric = Placeholder("Fabric");
                Leather = Placeholder("Leather");
                Soot = Placeholder("Soot");
                Glass = Placeholder("Glass");
                Foliage = Placeholder("Foliage");
                Steel = Placeholder("Steel");
                Emissive = Placeholder(HouseLighting.EmissiveName);
                Felt = Flat("GameFelt", 0x1E6B3C);
                TableBlue = Flat("GameTableBlue", 0x1C3D7A);
                Rug = Flat("GameRug", 0x3A3F55);
                Red = Flat("GameRed", 0xB23A3A);
                Teal = Flat("GameTeal", 0x2D8790);
                Gold = Flat("GameGold", 0xD1A637);
                Purple = Flat("GamePurple", 0x5E3D93);
                Screen = Glowing("GameScreen", 0x46A8F0);
                Neon = Glowing("GameNeon", 0xFF4FB0);
            }

            internal Material Wood { get; }

            internal Material DarkWood { get; }

            internal Material Stone { get; }

            internal Material Frame { get; }

            internal Material Fabric { get; }

            internal Material Leather { get; }

            internal Material Soot { get; }

            internal Material Glass { get; }

            internal Material Foliage { get; }

            internal Material Steel { get; }

            /// <summary><c>HouseEmissive.mat</c>, for the score displays, the fridge's strip and the lamp's bulbs.</summary>
            internal Material Emissive { get; }

            internal Material Felt { get; }

            internal Material TableBlue { get; }

            internal Material Rug { get; }

            internal Material Red { get; }

            internal Material Teal { get; }

            internal Material Gold { get; }

            internal Material Purple { get; }

            /// <summary>The glowing blue of the TV and the arcade screens.</summary>
            internal Material Screen { get; }

            /// <summary>The glowing pink of the backglasses and the marquees.</summary>
            internal Material Neon { get; }
        }
    }
}
