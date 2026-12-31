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
    /// Builds the weight room north of the game room (docs/specs/23-house-graybox.md rule 3.29): its shell under <c>House/Gym</c> with
    /// the south wall it shares with the game room (x -1.4 to 8.2, the game-room door at x 0.4), the exterior west and east walls, the
    /// east wall's two windows and the exterior north wall's three closed glass-and-metal sectional doors; its equipment, mirror and
    /// mats under the root <c>GymFurniture</c> from prefabs in <c>Assets/Prefabs/House</c>; and its downlights under <c>Lighting/Gym</c>.
    /// The south wall east of x 8.2 belongs to the north hall and holds the hall door at x 9.75.
    /// </summary>
    /// <remarks>Runs after the house shell and <see cref="HouseLighting.Build"/>, and before <see cref="HouseTrim.Build"/>.</remarks>
    [Unity.Scripting.LifecycleManagement.NoAutoStaticsCleanup]
    internal static class HouseGym
    {
        /// <summary>The weight room's room id (rule 3.23.2).</summary>
        internal const string Room = "house-gym";

        /// <summary>The root that holds every weight room piece.</summary>
        internal const string FurnitureRootName = "GymFurniture";

        private const string HouseName = "House";
        private const string ShellName = "Gym";
        private const string LightingGroupName = "Gym";
        private const string PrefabFolder = "Assets/Prefabs/House";
        private const string SteelName = "Steel";
        private const int SteelColor = 0xC4C8CC;
        private const string RubberName = "RubberFloor";
        private const int RubberColor = 0x2E3134;

        private const float Wall = 0.2f;

        // Rule 3.23.5: the game-room door in the gym's own south wall, and the hall door in the north hall's part of it.
        private const float GameDoorX = 0.4f;
        private const float HallDoorX = 9.75f;

        /// <summary>Rule 3.23.3: the gym's south wall ends here; the north hall owns the rest of it.</summary>
        private const float SouthWallEnd = 8.2f;

        private const float CasingDepth = 0.02f;

        // Rule 3.22.4: openings in the walls run from 0.15 to 3.45 m, so the trim passes them unbroken.
        private const float WindowSill = 0.15f;
        private const float WindowHead = 3.45f;
        private const float TransomHeight = 2.6f;
        private const float FrameBar = 0.06f;
        private const float FrameDepth = 0.1f;
        private const float GlassThickness = 0.02f;
        private const float EastWindowWidth = 2.0f;

        /// <summary>A window's local x runs along the east wall when the window is turned this far about y.</summary>
        private const float AlongZYaw = 90f;

        // Rule 3.29.1: the three sectional doors, four glazed sections of four panes each in a metal frame of rails and stiles.
        private const float GlassDoorWidth = 3.6f;
        private const int DoorSections = 4;
        private const int DoorColumns = 4;
        private const float DoorBar = 0.08f;
        private const float DoorBarDepth = 0.08f;
        private const float TrackSize = 0.05f;
        private const float HandleWidth = 0.3f;
        private const float HandleSize = 0.03f;

        // The squat rack: uprights 1.2 m apart each way, 2.3 m high, the barbell racked on the front hooks.
        private const float RackHalfSpan = 0.6f;
        private const float RackHeight = 2.3f;
        private const float RackUpright = 0.08f;
        private const float BarY = 1.425f;
        private const float BarZ = -0.66f;
        private const float BarLength = 2.2f;
        private const float PlateDiameter = 0.45f;
        private const float PlateThickness = 0.05f;

        // The dumbbell rack: 2.8 m long, two tiers of ten dumbbells each, light pairs on the upper tier.
        private const float DumbbellRackLength = 2.8f;
        private const float DumbbellRackDepth = 0.75f;
        private const float DumbbellRackHeight = 0.95f;
        private const int DumbbellPairs = 10;
        private const int PairsPerTier = 5;
        private const float DumbbellPitch = 0.26f;
        private const float LowerTierY = 0.42f;
        private const float LowerTierZ = -0.17f;
        private const float UpperTierY = 0.8f;
        private const float UpperTierZ = 0.17f;
        private const float HandleLength = 0.14f;
        private const float LightestHead = 0.09f;
        private const float HeadStep = 0.012f;
        private const float ShortestHead = 0.04f;
        private const float HeadLengthStep = 0.0065f;

        // The incline bench's back pad, tilted up from its pivot behind the seat.
        private const float BenchIncline = 30f;
        private const float BackPadLength = 0.85f;
        private const float BackPadThickness = 0.08f;

        // The cable machine: two towers 0.9 m wide, 4 m overall, 2.4 m high, each with a stack of fifteen plates.
        private const float CableLength = 4.0f;
        private const float CableDepth = 0.95f;
        private const float CableHeight = 2.4f;
        private const float TowerX = 1.55f;
        private const float TowerWidth = 0.9f;
        private const float TowerInnerX = 1.14f;
        private const float PostZ = 0.4f;
        private const int StackPlates = 15;
        private const float CableThickness = 0.008f;

        // Placement: every piece's center on the floor and its yaw; each prefab's front faces its local -z.
        private const float WallGap = 0.05f;
        private const float BaseboardGap = 0.02f;
        private const float CardioFrontZ = 20.9f;

        // The mirror on the west wall and the two floor mats.
        private const float MirrorZ = 17.8f;
        private const float MirrorWidth = 5.2f;
        private const float MirrorBottom = 0.3f;
        private const float MirrorTop = 2.4f;
        private const float MatThickness = 0.012f;

        // Rule 3.18.5: recessed lights 0.02 m below the ceiling.
        private const float RecessDepth = 0.02f;

        /// <summary>Rule 3.23.4: the weight room, with the game-room door in its own south wall and the north hall's door.</summary>
        internal static readonly RoomPlan Plan = new RoomPlan(
            Room, "Weight Room", ShellName, -1.4f, 12.0f, 13.6f, 21.2f,
            doors: new[]
            {
                new RoomDoorGap(WallSide.SOUTH, GameDoorX, HouseSideWalls.CasingHalfWidth),
                new RoomDoorGap(WallSide.SOUTH, HallDoorX, HouseSideWalls.CasingHalfWidth),
            });

        /// <summary>Rule 3.29.1: each glass door's center along x, west first, with piers between them and at the corners.</summary>
        private static readonly float[] GlassDoorCenters = { 0.9f, 5.3f, 9.7f };

        /// <summary>The east wall's two windows' centers along z, south first.</summary>
        private static readonly float[] EastWindowCenters = { 15.6f, 19.0f };

        /// <summary>Rule 3.18.5: the downlights' columns on a 4 m pitch, centered in the room and 0.7 m from the west and east walls.</summary>
        private static readonly float[] LightColumns = { -0.7f, 3.3f, 7.3f, 11.3f };

        /// <summary>Rule 3.18.5: the downlights' rows on a 2 m pitch, centered in the room and 0.8 m from the south and north walls.</summary>
        private static readonly float[] LightRows = { 14.4f, 16.4f, 18.4f, 20.4f };

        /// <summary>Replaces <c>House/Gym</c>, the root <c>GymFurniture</c> and <c>Lighting/Gym</c> with rule 3.29's.</summary>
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
            BuildFurniture(scene, m);
            BuildLights(lighting.transform, m.Emissive);
        }

        /// <summary>The rubber floor, the ceiling, the south wall around the game-room door, the west wall, the east wall around its windows and the north wall of glass doors.</summary>
        private static void BuildShell(Transform house, Palette m)
        {
            var room = new GameObject(ShellName).transform;
            room.SetParent(house, false);
            var west = Plan.MinX;
            var east = Plan.MaxX;
            var south = Plan.MinZ;
            var north = Plan.MaxZ;
            var height = Plan.Ceiling;
            var outerWest = west - Wall;
            var outerEast = east + Wall;
            var outerSouth = south - Wall;
            var outerNorth = north + Wall;

            // The floor meets the game room's and the north hall's at the south wall's center line.
            Slab(room, "Floor", outerWest, outerEast, -Wall, 0f, south - (Wall / 2f), outerNorth, m.Rubber, false);
            Slab(room, "Ceiling", outerWest, outerEast, height, height + Wall, outerSouth, outerNorth, m.Wall, true);

            // Rule 3.23.3: the south wall from x -1.4 to 8.2 with the game-room door; its corners belong to the game room's and the hall's walls.
            var doorWest = GameDoorX - HouseSideWalls.OpeningHalfWidth;
            var doorEast = GameDoorX + HouseSideWalls.OpeningHalfWidth;
            Slab(room, "WallSouth1", west, doorWest, 0f, height, outerSouth, south, m.Wall, true);
            Slab(room, "WallSouthHeader", doorWest, doorEast, HouseSideWalls.OpeningHeight, height, outerSouth, south, m.Wall, true);
            Slab(room, "WallSouth2", doorEast, SouthWallEnd, 0f, height, outerSouth, south, m.Wall, true);
            BuildOpening(room, "OpeningGameRoom", new Vector3(GameDoorX, 0f, south - (Wall / 2f)), m.Frame);

            Slab(room, "WallWest", outerWest, west, 0f, height, south, north, m.Wall, true);

            Slab(room, "WallEastBase", east, outerEast, 0f, WindowSill, south, north, m.Wall, true);
            Slab(room, "WallEastTop", east, outerEast, WindowHead, height, south, north, m.Wall, true);
            var from = south;
            for (var i = 0; i < EastWindowCenters.Length; i++)
            {
                Slab(room, $"WallEast{i + 1}", east, outerEast, WindowSill, WindowHead, from, EastWindowCenters[i] - (EastWindowWidth / 2f), m.Wall, true);
                from = EastWindowCenters[i] + (EastWindowWidth / 2f);
            }

            Slab(room, $"WallEast{EastWindowCenters.Length + 1}", east, outerEast, WindowSill, WindowHead, from, north, m.Wall, true);
            var middle = (WindowSill + WindowHead) / 2f;
            for (var i = 0; i < EastWindowCenters.Length; i++)
            {
                Window(room, $"GymWindowEast{i + 1}", new Vector3(east + (Wall / 2f), middle, EastWindowCenters[i]), EastWindowWidth, m);
            }

            // Rule 3.29.1: the north wall is a sill, a head and piers around the three glass doors, which fill it between the piers.
            Slab(room, "WallNorthBase", outerWest, outerEast, 0f, WindowSill, north, outerNorth, m.Wall, true);
            Slab(room, "WallNorthTop", outerWest, outerEast, WindowHead, height, north, outerNorth, m.Wall, true);
            from = outerWest;
            for (var i = 0; i < GlassDoorCenters.Length; i++)
            {
                Slab(room, $"WallNorth{i + 1}", from, GlassDoorCenters[i] - (GlassDoorWidth / 2f), WindowSill, WindowHead, north, outerNorth, m.Wall, true);
                from = GlassDoorCenters[i] + (GlassDoorWidth / 2f);
            }

            Slab(room, $"WallNorth{GlassDoorCenters.Length + 1}", from, outerEast, WindowSill, WindowHead, north, outerNorth, m.Wall, true);
            for (var i = 0; i < GlassDoorCenters.Length; i++)
            {
                GlassDoor(room, $"GymWindowDoor{i + 1}", new Vector3(GlassDoorCenters[i], middle, north + (Wall / 2f)), m);
            }
        }

        /// <summary>
        /// Rule 3.23.5: the empty game-room opening at the south wall's center plane with three casing bars on the gym's face
        /// (<c>CasingWest</c>, <c>CasingEast</c>, <c>CasingHead</c>) and three on the game room's (<c>FarCasing...</c>), none with a collider.
        /// </summary>
        private static void BuildOpening(Transform room, string name, Vector3 position, Material frame)
        {
            var root = new GameObject(name) { layer = PlaygroundBuilder.EnvironmentLayer };
            root.transform.SetParent(room, false);
            root.transform.localPosition = position;
            Casing(root.transform, string.Empty, 1f, frame);
            Casing(root.transform, "Far", -1f, frame);
        }

        /// <summary>Three casing bars 0.02 m proud of the wall face toward <paramref name="facing"/> (+1 north into the gym).</summary>
        private static void Casing(Transform root, string prefix, float facing, Material frame)
        {
            var z = facing * ((Wall / 2f) + (CasingDepth / 2f));
            var height = HouseSideWalls.OpeningHeight;
            var width = HouseSideWalls.CasingWidth;
            var sideX = HouseSideWalls.OpeningHalfWidth + (width / 2f);
            var sideSize = new Vector3(width, height, CasingDepth);
            Cube(root, prefix + "CasingWest", new Vector3(-sideX, height / 2f, z), sideSize, frame);
            Cube(root, prefix + "CasingEast", new Vector3(sideX, height / 2f, z), sideSize, frame);
            Cube(root, prefix + "CasingHead", new Vector3(0f, height + (width / 2f), z), new Vector3(HouseSideWalls.CasingHalfWidth * 2f, width, CasingDepth), frame);
        }

        /// <summary>
        /// A floor-to-ceiling window in the east wall's center plane at <paramref name="center"/>, turned so its local x runs along the
        /// wall: a glass pane with no collider or shadow, the solid <c>Opening</c> stop, and a frame of sill, head, two jambs, a mullion
        /// and a transom, casting shadows with no collider (rule 3.4.4).
        /// </summary>
        private static void Window(Transform parent, string name, Vector3 center, float width, Palette m)
        {
            var window = new GameObject(name) { layer = PlaygroundBuilder.EnvironmentLayer };
            window.transform.SetParent(parent, false);
            window.transform.SetLocalPositionAndRotation(center, Quaternion.Euler(0f, AlongZYaw, 0f));
            var height = WindowHead - WindowSill;
            NoShadow(Cube(window.transform, "Glass", Vector3.zero, new Vector3(width, height, GlassThickness), m.Glass));
            PlaygroundBuilder.WindowStop(window.transform, width, height);

            var half = FrameBar / 2f;
            Cube(window.transform, "Sill", new Vector3(0f, (-height / 2f) + half, 0f), new Vector3(width, FrameBar, FrameDepth), m.Frame);
            Cube(window.transform, "Head", new Vector3(0f, (height / 2f) - half, 0f), new Vector3(width, FrameBar, FrameDepth), m.Frame);
            Cube(window.transform, "JambLeft", new Vector3((-width / 2f) + half, 0f, 0f), new Vector3(FrameBar, height, FrameDepth), m.Frame);
            Cube(window.transform, "JambRight", new Vector3((width / 2f) - half, 0f, 0f), new Vector3(FrameBar, height, FrameDepth), m.Frame);
            Cube(window.transform, "Mullion1", Vector3.zero, new Vector3(FrameBar, height, FrameDepth), m.Frame);
            Cube(window.transform, "Transom", new Vector3(0f, TransomHeight - center.y, 0f), new Vector3(width, FrameBar, FrameDepth), m.Frame);
        }

        /// <summary>
        /// Rule 3.29.1: one closed sectional door in the north wall's center plane at <paramref name="center"/>, 3.6 m wide from 0.15 to
        /// 3.45 m. Steel rails (<c>Rail1..5</c>, the inner three at the section joints) and stiles (<c>Stile1..5</c>) frame sixteen panes
        /// each named <c>Glass</c> (Glass.mat, no collider, no shadow); a track runs up each jamb and a lift handle sits on the bottom
        /// section's room face. The only collider is the <c>Opening</c> stop of rule 3.4.4, so the door is see-through and solid, and
        /// it holds nothing that opens it.
        /// </summary>
        private static void GlassDoor(Transform parent, string name, Vector3 center, Palette m)
        {
            var door = new GameObject(name) { layer = PlaygroundBuilder.EnvironmentLayer };
            door.transform.SetParent(parent, false);
            door.transform.localPosition = center;
            var width = GlassDoorWidth;
            var height = WindowHead - WindowSill;
            PlaygroundBuilder.WindowStop(door.transform, width, height);

            var cellWidth = width / DoorColumns;
            var cellHeight = height / DoorSections;
            var half = DoorBar / 2f;
            for (var i = 0; i <= DoorSections; i++)
            {
                var y = Mathf.Clamp((-height / 2f) + (i * cellHeight), (-height / 2f) + half, (height / 2f) - half);
                Cube(door.transform, $"Rail{i + 1}", new Vector3(0f, y, 0f), new Vector3(width, DoorBar, DoorBarDepth), m.Steel);
            }

            for (var j = 0; j <= DoorColumns; j++)
            {
                var x = Mathf.Clamp((-width / 2f) + (j * cellWidth), (-width / 2f) + half, (width / 2f) - half);
                Cube(door.transform, $"Stile{j + 1}", new Vector3(x, 0f, 0f), new Vector3(DoorBar, height, DoorBarDepth), m.Steel);
            }

            var paneSize = new Vector3(cellWidth - DoorBar, cellHeight - DoorBar, GlassThickness);
            for (var i = 0; i < DoorSections; i++)
            {
                for (var j = 0; j < DoorColumns; j++)
                {
                    var paneCenter = new Vector3((-width / 2f) + ((j + 0.5f) * cellWidth), (-height / 2f) + ((i + 0.5f) * cellHeight), 0f);
                    NoShadow(Cube(door.transform, "Glass", paneCenter, paneSize, m.Glass));
                }
            }

            // The room lies toward -z; the tracks stand in the jambs and the handle on the bottom section's middle stile.
            var inside = -((DoorBarDepth / 2f) + (TrackSize / 2f));
            var trackSize = new Vector3(TrackSize, height, TrackSize);
            Cube(door.transform, "TrackLeft", new Vector3((-width / 2f) + (TrackSize / 2f), 0f, inside), trackSize, m.Steel);
            Cube(door.transform, "TrackRight", new Vector3((width / 2f) - (TrackSize / 2f), 0f, inside), trackSize, m.Steel);
            Cube(door.transform, "Handle", new Vector3(0f, (-height / 2f) + (cellHeight / 2f), -((DoorBarDepth / 2f) + (HandleSize / 2f))), new Vector3(HandleWidth, HandleSize, HandleSize), m.Steel);
        }

        /// <summary>Rule 3.29.1: writes every gym prefab and places the equipment, the mirror and the mats under the root <c>GymFurniture</c>.</summary>
        private static void BuildFurniture(Scene scene, Palette m)
        {
            var root = new GameObject(FurnitureRootName);
            SceneManager.MoveGameObjectToScene(root, scene);
            var parent = root.transform;
            var west = Plan.MinX;
            var south = Plan.MinZ;

            // The lifting corner: the rack faces south into the room, the plate tree beside it, the bench before the dumbbell rack.
            Place(SquatRackPrefab(m), "GymSquatRack", parent, scene, new Vector3(0.9f, 0f, 19.65f), 0f);
            Place(PlateTreePrefab(m), "GymPlateTree", parent, scene, new Vector3(3.0f, 0f, 20.4f), 0f);
            Place(DumbbellRackPrefab(m), "GymDumbbellRack", parent, scene, new Vector3(west + WallGap + (DumbbellRackDepth / 2f), 0f, 16.8f), -90f);
            Place(BenchPrefab(m), "GymBench", parent, scene, new Vector3(0.6f, 0f, 16.8f), 0f);

            // The cardio row faces the glass doors, each console 0.3 m from the north wall.
            var treadmill = TreadmillPrefab(m);
            Place(treadmill, "GymTreadmill1", parent, scene, new Vector3(4.4f, 0f, CardioFrontZ - 1.05f), 0f);
            Place(treadmill, "GymTreadmill2", parent, scene, new Vector3(5.8f, 0f, CardioFrontZ - 1.05f), 0f);
            Place(EllipticalPrefab(m), "GymElliptical", parent, scene, new Vector3(7.2f, 0f, CardioFrontZ - 1.0f), 0f);
            Place(ExerciseBikePrefab(m), "GymExerciseBike", parent, scene, new Vector3(8.4f, 0f, CardioFrontZ - 0.6f), 0f);
            Place(RowerPrefab(m), "GymRower", parent, scene, new Vector3(9.6f, 0f, CardioFrontZ - 1.2f), 0f);

            // Against the south wall between the two doors, turned to face north into the room.
            Place(TowelShelfPrefab(m), "GymTowelShelf", parent, scene, new Vector3(1.85f, 0f, south + BaseboardGap + 0.2f), 180f);
            Place(CableMachinePrefab(m), "GymCableMachine", parent, scene, new Vector3(4.6f, 0f, south + WallGap + (CableDepth / 2f)), 180f);
            Place(WaterFountainPrefab(m), "GymWaterFountain", parent, scene, new Vector3(7.6f, 0f, south + 0.2f), 180f);

            // The frameless mirror on the west wall behind the dumbbell rack, and two mats in the stretching corner.
            var mirror = DecorPiece(parent, "GymMirror", DecorKind.MIRROR, new Vector3(west, 0f, MirrorZ), Quaternion.LookRotation(Vector3.right, Vector3.up));
            var mirrorHeight = MirrorTop - MirrorBottom;
            NoShadow(Cube(mirror, "Face", new Vector3(0f, MirrorBottom + (mirrorHeight / 2f), 0.01f), new Vector3(MirrorWidth, mirrorHeight, 0.02f), m.Mirror));
            Cube(mirror, "Channel", new Vector3(0f, MirrorBottom, 0.02f), new Vector3(MirrorWidth, 0.03f, 0.04f), m.Steel);
            foreach (var (name, x) in new[] { ("GymMat1", 10.4f), ("GymMat2", 11.4f) })
            {
                var mat = DecorPiece(parent, name, DecorKind.CARPET, new Vector3(x, 0f, 16.15f), Quaternion.identity);
                Cube(mat, "Mat", new Vector3(0f, MatThickness / 2f, 0f), new Vector3(0.9f, MatThickness, 1.9f), m.Fabric);
            }
        }

        /// <summary>Rule 3.18.5: the downlights on a 4 by 2 m grid under <c>Lighting/Gym</c>, south row first and west first in each row.</summary>
        private static void BuildLights(Transform lighting, Material trim)
        {
            var group = new GameObject(LightingGroupName).transform;
            group.SetParent(lighting, false);
            var index = 1;
            foreach (var z in LightRows)
            {
                foreach (var x in LightColumns)
                {
                    HouseLighting.Downlight(group, $"GymDownlight{index++:00}", new Vector3(x, Plan.Ceiling - RecessDepth, z), trim);
                }
            }
        }

        /// <summary>
        /// A power rack: four uprights on two feet, top rails, two safety arms, front hooks and a pull-up bar, with a barbell racked
        /// on the hooks loaded with two plates and a collar a side. Its front faces local -z; the collider covers the barbell's plates.
        /// </summary>
        private static GameObject SquatRackPrefab(Palette m) =>
            FurnitureAsset(
                "GymSquatRack", FurnitureKind.GYM_SQUAT_RACK,
                (new Vector3(0f, RackHeight / 2f, -0.1f), new Vector3(BarLength, RackHeight, 1.6f)),
                (new Vector3(0f, RackHeight, 0f), new Vector2(2f * RackHalfSpan, 2f * RackHalfSpan)),
                root =>
                {
                    var span = (2f * RackHalfSpan) + RackUpright;
                    var index = 1;
                    foreach (var sx in new[] { -1f, 1f })
                    {
                        foreach (var sz in new[] { -1f, 1f })
                        {
                            Cube(root, $"Upright{index++}", new Vector3(sx * RackHalfSpan, RackHeight / 2f, sz * RackHalfSpan), new Vector3(RackUpright, RackHeight, RackUpright), m.Soot);
                        }
                    }

                    foreach (var (side, sx) in new[] { ("West", -1f), ("East", 1f) })
                    {
                        Cube(root, $"Foot{side}", new Vector3(sx * RackHalfSpan, 0.025f, 0f), new Vector3(0.1f, 0.05f, 1.4f), m.Soot);
                        Cube(root, $"TopSide{side}", new Vector3(sx * RackHalfSpan, RackHeight - 0.04f, 0f), new Vector3(RackUpright, RackUpright, span), m.Soot);
                        Cube(root, $"Safety{side}", new Vector3(sx * (RackHalfSpan - 0.07f), 0.65f, 0f), new Vector3(0.06f, 0.06f, 1.36f), m.Steel);
                        Cube(root, $"Hook{side}", new Vector3(sx * RackHalfSpan, BarY - 0.065f, -RackHalfSpan - 0.06f), new Vector3(RackUpright, 0.1f, 0.06f), m.Steel);
                    }

                    Cube(root, "TopFront", new Vector3(0f, RackHeight - 0.04f, -RackHalfSpan), new Vector3(span, RackUpright, RackUpright), m.Soot);
                    Cube(root, "TopBack", new Vector3(0f, RackHeight - 0.04f, RackHalfSpan), new Vector3(span, RackUpright, RackUpright), m.Soot);
                    Cube(root, "BaseBack", new Vector3(0f, 0.04f, RackHalfSpan), new Vector3(span, RackUpright, RackUpright), m.Soot);
                    XCylinder(root, "PullUpBar", new Vector3(0f, RackHeight - 0.14f, -RackHalfSpan - 0.04f), 0.035f, span, m.Steel);

                    // The barbell: a 2.2 m bar with sleeves at its ends, a 20 kg plate and a 15 kg plate on each sleeve, and collars.
                    XCylinder(root, "BarbellShaft", new Vector3(0f, BarY, BarZ), 0.028f, 1.31f, m.Steel);
                    foreach (var (side, sx) in new[] { ("West", -1f), ("East", 1f) })
                    {
                        XCylinder(root, $"BarbellSleeve{side}", new Vector3(sx * 0.875f, BarY, BarZ), 0.05f, 0.45f, m.Steel);
                        XCylinder(root, $"BarbellPlate{side}1", new Vector3(sx * 0.72f, BarY, BarZ), PlateDiameter, PlateThickness, m.Soot);
                        XCylinder(root, $"BarbellPlate{side}2", new Vector3(sx * 0.775f, BarY, BarZ), PlateDiameter - 0.05f, PlateThickness, m.Soot);
                        XCylinder(root, $"BarbellCollar{side}", new Vector3(sx * 0.825f, BarY, BarZ), 0.07f, 0.03f, m.Steel);
                    }
                });

        /// <summary>A plate tree: a base, a post and three pairs of horns, each pair holding two plates, the largest lowest.</summary>
        private static GameObject PlateTreePrefab(Palette m) =>
            FurnitureAsset("GymPlateTree", FurnitureKind.GYM_PLATE_TREE, Floor(0.6f, 1.25f, 0.6f), Top(1.25f, 0.1f, 0.1f), root =>
            {
                Cube(root, "Base", new Vector3(0f, 0.025f, 0f), new Vector3(0.6f, 0.05f, 0.6f), m.Soot);
                Cube(root, "Post", new Vector3(0f, 0.625f, 0f), new Vector3(0.08f, 1.15f, 0.08f), m.Steel);
                Cube(root, "Cap", new Vector3(0f, 1.225f, 0f), new Vector3(0.1f, 0.05f, 0.1f), m.Steel);
                var levels = new[] { (Y: 0.3f, Diameter: PlateDiameter), (Y: 0.72f, Diameter: 0.35f), (Y: 1.05f, Diameter: 0.25f) };
                for (var level = 0; level < levels.Length; level++)
                {
                    var (y, diameter) = levels[level];
                    foreach (var (side, sx) in new[] { ("West", -1f), ("East", 1f) })
                    {
                        XCylinder(root, $"Horn{level + 1}{side}", new Vector3(sx * 0.13f, y, 0f), 0.05f, 0.18f, m.Steel);
                        for (var k = 0; k < 2; k++)
                        {
                            XCylinder(root, $"Plate{level + 1}{side}{k + 1}", new Vector3(sx * (0.075f + (k * 0.055f)), y, 0f), diameter, PlateThickness, m.Soot);
                        }
                    }
                }
            });

        /// <summary>
        /// An adjustable bench: a steel rail on two feet and posts, a seat pad at the front (local -z), and a back pad raised to a
        /// 30 degree incline on a strut behind it.
        /// </summary>
        private static GameObject BenchPrefab(Palette m) =>
            FurnitureAsset("GymBench", FurnitureKind.GYM_BENCH, Floor(0.6f, 0.95f, 1.35f), Top(0.49f, 0.3f, 0.5f), root =>
            {
                Cube(root, "Rail", new Vector3(0f, 0.3f, 0f), new Vector3(0.08f, 0.08f, 1.2f), m.Steel);
                Cube(root, "FrontFoot", new Vector3(0f, 0.03f, -0.6f), new Vector3(0.6f, 0.06f, 0.08f), m.Soot);
                Cube(root, "RearFoot", new Vector3(0f, 0.03f, 0.6f), new Vector3(0.6f, 0.06f, 0.08f), m.Soot);
                Cube(root, "FrontPost", new Vector3(0f, 0.18f, -0.55f), new Vector3(0.06f, 0.3f, 0.06f), m.Steel);
                Cube(root, "RearPost", new Vector3(0f, 0.18f, 0.55f), new Vector3(0.06f, 0.3f, 0.06f), m.Steel);
                Cube(root, "Seat", new Vector3(0f, 0.45f, -0.35f), new Vector3(0.3f, 0.08f, 0.5f), m.Leather);
                Cube(root, "BackStrut", new Vector3(0f, 0.48f, 0.3f), new Vector3(0.05f, 0.28f, 0.05f), m.Steel);

                // Euler -30 about x tips the pad's +z end up; its lower end rests at the pivot behind the seat.
                var radians = BenchIncline * Mathf.Deg2Rad;
                var pivot = new Vector3(0f, 0.45f, -0.09f);
                var along = new Vector3(0f, Mathf.Sin(radians), Mathf.Cos(radians));
                var back = Cube(root, "Back", pivot + (along * (BackPadLength / 2f)), new Vector3(0.3f, BackPadThickness, BackPadLength), m.Leather);
                back.transform.localRotation = Quaternion.Euler(-BenchIncline, 0f, 0f);
            });

        /// <summary>
        /// A two-tier dumbbell rack 2.8 m long along local x with its front at local -z: two end frames, a pair of rails per tier, and
        /// ten graded pairs, <c>Dumbbell1A</c>/<c>B</c> (lightest) to <c>Dumbbell10A</c>/<c>B</c>, each a handle between two heads whose
        /// diameter and length grow with the pair. Pairs 1 to 5 lie on the upper back tier, 6 to 10 on the lower front tier.
        /// </summary>
        private static GameObject DumbbellRackPrefab(Palette m) =>
            FurnitureAsset(
                "GymDumbbellRack", FurnitureKind.GYM_DUMBBELL_RACK,
                Floor(DumbbellRackLength, DumbbellRackHeight, DumbbellRackDepth),
                Top(DumbbellRackHeight, DumbbellRackLength, DumbbellRackDepth),
                root =>
                {
                    var endX = (DumbbellRackLength / 2f) - 0.04f;
                    Cube(root, "EndWest", new Vector3(-endX, DumbbellRackHeight / 2f, 0f), new Vector3(0.08f, DumbbellRackHeight, DumbbellRackDepth), m.Soot);
                    Cube(root, "EndEast", new Vector3(endX, DumbbellRackHeight / 2f, 0f), new Vector3(0.08f, DumbbellRackHeight, DumbbellRackDepth), m.Soot);
                    var railLength = DumbbellRackLength - 0.16f;
                    foreach (var (tier, y, z) in new[] { ("Upper", UpperTierY, UpperTierZ), ("Lower", LowerTierY, LowerTierZ) })
                    {
                        Cube(root, $"{tier}RailFront", new Vector3(0f, y - 0.015f, z - 0.08f), new Vector3(railLength, 0.03f, 0.03f), m.Steel);
                        Cube(root, $"{tier}RailBack", new Vector3(0f, y - 0.015f, z + 0.08f), new Vector3(railLength, 0.03f, 0.03f), m.Steel);
                    }

                    var firstX = (-DumbbellPitch * PairsPerTier) + (DumbbellPitch / 2f);
                    for (var pair = 0; pair < DumbbellPairs; pair++)
                    {
                        var upper = pair < PairsPerTier;
                        var (y, z) = upper ? (UpperTierY, UpperTierZ) : (LowerTierY, LowerTierZ);
                        var slot = pair % PairsPerTier;
                        var diameter = LightestHead + (pair * HeadStep);
                        var headLength = ShortestHead + (pair * HeadLengthStep);
                        for (var k = 0; k < 2; k++)
                        {
                            var x = firstX + (((slot * 2) + k) * DumbbellPitch);
                            Dumbbell(root, $"Dumbbell{pair + 1}{(k == 0 ? "A" : "B")}", new Vector3(x, y + (diameter / 2f), z), diameter, headLength, m);
                        }
                    }
                });

        /// <summary>One dumbbell lying across its tier along local z: a steel handle between two black heads.</summary>
        private static void Dumbbell(Transform root, string name, Vector3 center, float diameter, float headLength, Palette m)
        {
            var dumbbell = new GameObject(name) { layer = root.gameObject.layer };
            dumbbell.transform.SetParent(root, false);
            dumbbell.transform.localPosition = center;
            ZCylinder(dumbbell.transform, "Handle", Vector3.zero, 0.032f, HandleLength, m.Steel);
            var headZ = (HandleLength / 2f) + (headLength / 2f);
            ZCylinder(dumbbell.transform, "HeadFront", new Vector3(0f, 0f, -headZ), diameter, headLength, m.Soot);
            ZCylinder(dumbbell.transform, "HeadBack", new Vector3(0f, 0f, headZ), diameter, headLength, m.Soot);
        }

        /// <summary>A treadmill 2.1 m long with its motor hood, uprights, handrails and console at local +z.</summary>
        private static GameObject TreadmillPrefab(Palette m) =>
            FurnitureAsset("GymTreadmill", FurnitureKind.GYM_TREADMILL, Floor(0.95f, 1.55f, 2.1f), Top(1.55f, 0.9f, 0.25f, 0.9f), root =>
            {
                Cube(root, "Deck", new Vector3(0f, 0.1f, -0.05f), new Vector3(0.95f, 0.2f, 1.95f), m.Steel);
                Cube(root, "Belt", new Vector3(0f, 0.206f, -0.15f), new Vector3(0.56f, 0.012f, 1.6f), m.Soot);
                Cube(root, "MotorHood", new Vector3(0f, 0.2f, 0.875f), new Vector3(0.95f, 0.4f, 0.35f), m.Soot);
                foreach (var (side, sx) in new[] { ("West", -1f), ("East", 1f) })
                {
                    Cube(root, $"Upright{side}", new Vector3(sx * 0.43f, 0.85f, 0.95f), new Vector3(0.06f, 1.3f, 0.06f), m.Steel);
                    Cube(root, $"Handrail{side}", new Vector3(sx * 0.43f, 1.1f, 0.6f), new Vector3(0.05f, 0.05f, 0.7f), m.Steel);
                }

                Cube(root, "Console", new Vector3(0f, 1.45f, 0.9f), new Vector3(0.9f, 0.2f, 0.25f), m.Soot);
                Cube(root, "Screen", new Vector3(0f, 1.47f, 0.77f), new Vector3(0.4f, 0.12f, 0.01f), m.Frame);
            });

        /// <summary>An elliptical trainer 2.0 m long: a rail on two feet, the flywheel housing at the back, pedals on arms, moving handles and a console at local +z.</summary>
        private static GameObject EllipticalPrefab(Palette m) =>
            FurnitureAsset("GymElliptical", FurnitureKind.GYM_ELLIPTICAL, Floor(0.8f, 1.75f, 2.0f), Top(1.64f, 0.45f, 0.14f, 0.78f), root =>
            {
                Cube(root, "Rail", new Vector3(0f, 0.1f, 0f), new Vector3(0.16f, 0.12f, 1.9f), m.Steel);
                Cube(root, "FrontFoot", new Vector3(0f, 0.03f, 0.95f), new Vector3(0.8f, 0.06f, 0.1f), m.Soot);
                Cube(root, "RearFoot", new Vector3(0f, 0.03f, -0.95f), new Vector3(0.8f, 0.06f, 0.1f), m.Soot);
                Cube(root, "Housing", new Vector3(0f, 0.35f, -0.75f), new Vector3(0.4f, 0.5f, 0.45f), m.Soot);
                Cube(root, "Column", new Vector3(0f, 0.8f, 0.8f), new Vector3(0.1f, 1.4f, 0.1f), m.Steel);
                Cube(root, "Console", new Vector3(0f, 1.55f, 0.78f), new Vector3(0.45f, 0.18f, 0.14f), m.Soot);
                foreach (var (side, sx) in new[] { ("West", -1f), ("East", 1f) })
                {
                    Cube(root, $"Pedal{side}", new Vector3(sx * 0.17f, 0.4f, -0.1f), new Vector3(0.16f, 0.04f, 0.42f), m.Soot);
                    Cube(root, $"PedalArm{side}", new Vector3(sx * 0.17f, 0.33f, 0.35f), new Vector3(0.04f, 0.04f, 0.9f), m.Steel);
                    Cube(root, $"HandleArm{side}", new Vector3(sx * 0.3f, 1.05f, 0.7f), new Vector3(0.04f, 1.4f, 0.04f), m.Steel);
                }
            });

        /// <summary>An upright exercise bike 1.2 m long: feet, a beam, the flywheel at the front, a seat post and seat, a handlebar and a console at local +z.</summary>
        private static GameObject ExerciseBikePrefab(Palette m) =>
            FurnitureAsset("GymExerciseBike", FurnitureKind.GYM_EXERCISE_BIKE, Floor(0.6f, 1.3f, 1.2f), Top(1.065f, 0.24f, 0.3f, -0.32f), root =>
            {
                Cube(root, "FrontFoot", new Vector3(0f, 0.03f, 0.55f), new Vector3(0.6f, 0.06f, 0.1f), m.Soot);
                Cube(root, "RearFoot", new Vector3(0f, 0.03f, -0.55f), new Vector3(0.6f, 0.06f, 0.1f), m.Soot);
                Cube(root, "Beam", new Vector3(0f, 0.1f, 0f), new Vector3(0.08f, 0.08f, 1.1f), m.Steel);
                XCylinder(root, "Flywheel", new Vector3(0f, 0.4f, 0.3f), 0.5f, 0.06f, m.Soot);
                Cube(root, "SeatPost", new Vector3(0f, 0.55f, -0.3f), new Vector3(0.05f, 0.9f, 0.05f), m.Steel);
                Cube(root, "Seat", new Vector3(0f, 1.03f, -0.32f), new Vector3(0.24f, 0.07f, 0.3f), m.Leather);
                Cube(root, "HandlebarPost", new Vector3(0f, 0.65f, 0.42f), new Vector3(0.05f, 1.1f, 0.05f), m.Steel);
                Cube(root, "Handlebar", new Vector3(0f, 1.2f, 0.45f), new Vector3(0.5f, 0.04f, 0.04f), m.Steel);
                Cube(root, "Console", new Vector3(0f, 1.25f, 0.5f), new Vector3(0.24f, 0.1f, 0.1f), m.Soot);
                foreach (var (side, sx) in new[] { ("West", -1f), ("East", 1f) })
                {
                    Cube(root, $"Crank{side}", new Vector3(sx * 0.06f, 0.35f, 0.25f), new Vector3(0.03f, 0.12f, 0.03f), m.Steel);
                    Cube(root, $"Pedal{side}", new Vector3(sx * 0.15f, 0.3f, 0.2f), new Vector3(0.1f, 0.03f, 0.06f), m.Soot);
                }
            });

        /// <summary>A rowing machine 2.4 m long: a monorail on a rear leg, a seat, footrests, the flywheel at the front, a handle and a monitor at local +z.</summary>
        private static GameObject RowerPrefab(Palette m) =>
            FurnitureAsset("GymRower", FurnitureKind.GYM_ROWER, Floor(0.6f, 0.96f, 2.4f), Top(0.5f, 0.3f, 0.3f, -0.4f), root =>
            {
                Cube(root, "Rail", new Vector3(0f, 0.38f, -0.2f), new Vector3(0.1f, 0.06f, 2.0f), m.Steel);
                Cube(root, "RearLeg", new Vector3(0f, 0.175f, -1.15f), new Vector3(0.5f, 0.35f, 0.08f), m.Soot);
                Cube(root, "FrontFoot", new Vector3(0f, 0.03f, 1.1f), new Vector3(0.55f, 0.06f, 0.12f), m.Soot);
                XCylinder(root, "Flywheel", new Vector3(0f, 0.36f, 0.9f), 0.5f, 0.26f, m.Soot);
                Cube(root, "Seat", new Vector3(0f, 0.46f, -0.4f), new Vector3(0.3f, 0.08f, 0.3f), m.Leather);
                foreach (var (side, sx) in new[] { ("West", -1f), ("East", 1f) })
                {
                    Cube(root, $"Footrest{side}", new Vector3(sx * 0.12f, 0.43f, 0.5f), new Vector3(0.14f, 0.03f, 0.28f), m.Soot);
                }

                Cube(root, "Handle", new Vector3(0f, 0.6f, 0.62f), new Vector3(0.5f, 0.03f, 0.03f), m.Steel);
                Cube(root, "MonitorArm", new Vector3(0f, 0.75f, 0.82f), new Vector3(0.04f, 0.35f, 0.04f), m.Steel);
                Cube(root, "Monitor", new Vector3(0f, 0.875f, 0.78f), new Vector3(0.22f, 0.15f, 0.04f), m.Soot);
            });

        /// <summary>
        /// A cable machine 4 m long with its front at local -z: two towers (<c>West</c>, <c>East</c>) of four posts, a base and a top,
        /// each with a stack of fifteen plates on two guide rods, a cable up from the stack over a top pulley and a corner pulley and
        /// down the inner front post to a carriage pulley with a handle; two crossbars join the towers' tops.
        /// </summary>
        private static GameObject CableMachinePrefab(Palette m) =>
            FurnitureAsset("GymCableMachine", FurnitureKind.GYM_CABLE_MACHINE, Floor(CableLength, CableHeight, CableDepth), Top(CableHeight, CableLength, CableDepth), root =>
            {
                var postHeight = CableHeight - 0.08f;
                foreach (var (side, sx) in new[] { ("West", -1f), ("East", 1f) })
                {
                    var cx = sx * TowerX;
                    var ix = sx * TowerInnerX;
                    Cube(root, $"{side}Base", new Vector3(cx, 0.025f, 0f), new Vector3(TowerWidth, 0.05f, CableDepth), m.Soot);
                    Cube(root, $"{side}Top", new Vector3(cx, CableHeight - 0.04f, 0f), new Vector3(TowerWidth, 0.08f, CableDepth), m.Soot);
                    var post = 1;
                    foreach (var px in new[] { -0.41f, 0.41f })
                    {
                        foreach (var pz in new[] { -PostZ, PostZ })
                        {
                            Cube(root, $"{side}Post{post++}", new Vector3(cx + px, 0.04f + (postHeight / 2f), pz), new Vector3(0.08f, postHeight, 0.08f), m.Soot);
                        }
                    }

                    for (var s = 0; s < StackPlates; s++)
                    {
                        Cube(root, $"{side}Plate{s + 1}", new Vector3(cx, 0.1225f + (s * 0.05f), 0.15f), new Vector3(0.4f, 0.045f, 0.25f), m.Steel);
                    }

                    Cube(root, $"{side}RodFront", new Vector3(cx - 0.17f, 1.225f, 0.15f), new Vector3(0.02f, 2.25f, 0.02f), m.Steel);
                    Cube(root, $"{side}RodBack", new Vector3(cx + 0.17f, 1.225f, 0.15f), new Vector3(0.02f, 2.25f, 0.02f), m.Steel);

                    // The cable: up from the stack, across the top to the inner front corner, and down the inner front post.
                    ZCylinder(root, $"{side}TopPulley", new Vector3(cx, 2.26f, 0.15f), 0.12f, 0.03f, m.Steel);
                    ZCylinder(root, $"{side}CornerPulley", new Vector3(ix, 2.26f, -PostZ), 0.12f, 0.03f, m.Steel);
                    Cube(root, $"{side}StackCable", new Vector3(cx, 1.6f, 0.15f), new Vector3(CableThickness, 1.5f, CableThickness), m.Soot);
                    Cube(root, $"{side}TopCableAcross", new Vector3((cx + ix) / 2f, 2.32f, 0.15f), new Vector3(TowerX - TowerInnerX, CableThickness, CableThickness), m.Soot);
                    Cube(root, $"{side}TopCableForward", new Vector3(ix, 2.32f, (0.15f - PostZ) / 2f), new Vector3(CableThickness, CableThickness, 0.15f + PostZ), m.Soot);
                    Cube(root, $"{side}PostCable", new Vector3(ix, 1.83f, -0.455f), new Vector3(CableThickness, 0.86f, CableThickness), m.Soot);
                    Cube(root, $"{side}Carriage", new Vector3(ix, 1.4f, -0.44f), new Vector3(0.12f, 0.2f, 0.06f), m.Soot);
                    ZCylinder(root, $"{side}Pulley", new Vector3(ix, 1.26f, -0.455f), 0.1f, 0.03f, m.Steel);
                    Cube(root, $"{side}Strap", new Vector3(ix, 1.13f, -0.455f), new Vector3(0.01f, 0.16f, 0.01f), m.Soot);
                    Cube(root, $"{side}Handle", new Vector3(ix, 1.04f, -0.455f), new Vector3(0.14f, 0.03f, 0.03f), m.Steel);
                }

                var crossbar = 2f * (TowerX - (TowerWidth / 2f));
                Cube(root, "Crossbar", new Vector3(0f, CableHeight - 0.04f, -PostZ), new Vector3(crossbar, 0.08f, 0.08f), m.Soot);
                Cube(root, "CrossbarBack", new Vector3(0f, CableHeight - 0.04f, PostZ), new Vector3(crossbar, 0.08f, 0.08f), m.Soot);
            });

        /// <summary>
        /// A wall-mounted drinking fountain with its back at local +z: a back plate, a steel body and basin with a spout and a push
        /// button, and a drain pipe into the wall. Its collider starts at 0.15 m, above the baseboard's band.
        /// </summary>
        private static GameObject WaterFountainPrefab(Palette m) =>
            FurnitureAsset(
                "GymWaterFountain", FurnitureKind.GYM_WATER_FOUNTAIN,
                (new Vector3(0f, 0.675f, 0f), new Vector3(0.45f, 1.05f, 0.4f)),
                (new Vector3(0f, 0.95f, -0.02f), new Vector2(0.36f, 0.28f)),
                root =>
                {
                    Cube(root, "BackPlate", new Vector3(0f, 0.9f, 0.185f), new Vector3(0.45f, 0.6f, 0.03f), m.Steel);
                    Cube(root, "Body", new Vector3(0f, 0.775f, -0.015f), new Vector3(0.45f, 0.35f, 0.37f), m.Steel);
                    Cube(root, "Basin", new Vector3(0f, 0.945f, -0.02f), new Vector3(0.36f, 0.012f, 0.28f), m.Soot);
                    Cube(root, "Spout", new Vector3(0f, 0.985f, 0.06f), new Vector3(0.03f, 0.07f, 0.03f), m.Steel);
                    Cube(root, "Button", new Vector3(0f, 0.86f, -0.194f), new Vector3(0.07f, 0.04f, 0.012f), m.Soot);
                    Cylinder(root, "Pipe", new Vector3(0f, 0.4f, 0.12f), 0.04f, 0.4f, m.Steel);
                });

        /// <summary>A towel shelf 1.0 m wide and 1.8 m high: rolled towels on its three lower shelves and folded stacks on the fourth.</summary>
        private static GameObject TowelShelfPrefab(Palette m) =>
            FurnitureAsset("GymTowelShelf", FurnitureKind.GYM_TOWEL_SHELF, Floor(1.0f, 1.8f, 0.4f), Top(1.8f, 1.0f, 0.4f), root =>
            {
                Cube(root, "SideWest", new Vector3(-0.485f, 0.9f, 0f), new Vector3(0.03f, 1.8f, 0.4f), m.DarkWood);
                Cube(root, "SideEast", new Vector3(0.485f, 0.9f, 0f), new Vector3(0.03f, 1.8f, 0.4f), m.DarkWood);
                Cube(root, "Back", new Vector3(0f, 0.9f, 0.19f), new Vector3(0.94f, 1.8f, 0.02f), m.DarkWood);
                var shelves = new[] { 0.08f, 0.5f, 0.92f, 1.34f, 1.785f };
                for (var s = 0; s < shelves.Length; s++)
                {
                    Cube(root, $"Shelf{s + 1}", new Vector3(0f, shelves[s], -0.01f), new Vector3(0.94f, 0.03f, 0.38f), m.DarkWood);
                }

                for (var s = 0; s < 3; s++)
                {
                    for (var k = 0; k < 6; k++)
                    {
                        var towel = k % 2 == 0 ? m.Roller : m.Fabric;
                        ZCylinder(root, $"Towel{s + 1}{k + 1}", new Vector3(-0.375f + (k * 0.15f), shelves[s] + 0.075f, -0.02f), 0.12f, 0.32f, towel);
                    }
                }

                for (var k = 0; k < 3; k++)
                {
                    Cube(root, $"TowelStack{k + 1}", new Vector3(-0.3f + (k * 0.3f), shelves[3] + 0.105f, -0.02f), new Vector3(0.26f, 0.18f, 0.3f), k == 1 ? m.Fabric : m.Roller);
                }
            });

        /// <summary>A collider spanning <paramref name="width"/>, <paramref name="height"/> and <paramref name="depth"/> up from the floor.</summary>
        private static (Vector3 Center, Vector3 Size) Floor(float width, float height, float depth) =>
            (new Vector3(0f, height / 2f, 0f), new Vector3(width, height, depth));

        /// <summary>A top surface at <paramref name="height"/>, <paramref name="width"/> by <paramref name="depth"/>, centered at local z <paramref name="z"/>.</summary>
        private static (Vector3 Center, Vector2 Size) Top(float height, float width, float depth, float z = 0f) =>
            (new Vector3(0f, height, z), new Vector2(width, depth));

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

        /// <summary>A collider-less, static dressing piece under <paramref name="parent"/> holding <see cref="DecorAuthoring"/> of its kind in the gym.</summary>
        private static Transform DecorPiece(Transform parent, string name, DecorKind kind, Vector3 position, Quaternion rotation)
        {
            var piece = new GameObject(name) { isStatic = true };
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

        private static Renderer Cube(Transform root, string name, Vector3 center, Vector3 size, Material material) =>
            PlaygroundBuilder.Part(PrimitiveType.Cube, name, root, center, size, material);

        /// <summary>An upright cylinder of <paramref name="diameter"/> and <paramref name="height"/>; the primitive is 2 units tall, so its y scale is half the height.</summary>
        private static Renderer Cylinder(Transform root, string name, Vector3 center, float diameter, float height, Material material) =>
            PlaygroundBuilder.Part(PrimitiveType.Cylinder, name, root, center, new Vector3(diameter, height / 2f, diameter), material);

        /// <summary>A cylinder of <paramref name="diameter"/> and <paramref name="length"/> lying along local x.</summary>
        private static void XCylinder(Transform root, string name, Vector3 center, float diameter, float length, Material material) =>
            Cylinder(root, name, center, diameter, length, material).transform.localRotation = Quaternion.Euler(0f, 0f, 90f);

        /// <summary>A cylinder of <paramref name="diameter"/> and <paramref name="length"/> lying along local z.</summary>
        private static void ZCylinder(Transform root, string name, Vector3 center, float diameter, float length, Material material) =>
            Cylinder(root, name, center, diameter, length, material).transform.localRotation = Quaternion.Euler(90f, 0f, 0f);

        /// <summary>Glass and the mirror's face cast no shadow.</summary>
        private static void NoShadow(Renderer renderer) => renderer.shadowCastingMode = ShadowCastingMode.Off;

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

        /// <summary>The material <paramref name="name"/> as it is, or a new URP Lit one in <paramref name="rgb"/> when its asset is missing.</summary>
        private static Material EnsureMaterial(string name, int rgb, float metallic, float smoothness)
        {
            var existing = AssetDatabase.LoadAssetAtPath<Material>($"{PlaygroundBuilder.ArtFolder}/{name}.mat");
            if (existing != null)
            {
                return existing;
            }

            var material = PlaygroundBuilder.LitMaterial(name, PlaygroundBuilder.Hex(rgb));
            material.SetFloat("_Metallic", metallic);
            material.SetFloat("_Smoothness", smoothness);
            EditorUtility.SetDirty(material);
            return material;
        }

        /// <summary>The weight room's materials, loaded once per build.</summary>
        private sealed class Palette
        {
            internal Palette()
            {
                Wall = Placeholder("Wall");
                Glass = Placeholder("Glass");
                Frame = Placeholder("Frame");
                Mirror = Placeholder("Mirror");
                Soot = Placeholder("Soot");
                Leather = Placeholder("Leather");
                Fabric = Placeholder("Fabric");
                Roller = Placeholder("Roller");
                DarkWood = Placeholder("DarkWood");
                Emissive = Placeholder(HouseLighting.EmissiveName);
                Steel = EnsureMaterial(SteelName, SteelColor, 0.8f, 0.6f);
                Rubber = EnsureMaterial(RubberName, RubberColor, 0f, 0.2f);
            }

            internal Material Wall { get; }

            internal Material Glass { get; }

            internal Material Frame { get; }

            internal Material Mirror { get; }

            /// <summary><c>Soot.mat</c>'s near black, for iron plates, dumbbell heads, frames and belts.</summary>
            internal Material Soot { get; }

            /// <summary><c>Leather.mat</c>, for the pads and seats.</summary>
            internal Material Leather { get; }

            /// <summary><c>Fabric.mat</c>'s blue, for the mats and the colored towels.</summary>
            internal Material Fabric { get; }

            /// <summary><c>Roller.mat</c>'s off-white, for the white towels.</summary>
            internal Material Roller { get; }

            internal Material DarkWood { get; }

            /// <summary><c>HouseEmissive.mat</c>, for the downlights' trim.</summary>
            internal Material Emissive { get; }

            internal Material Steel { get; }

            /// <summary><c>RubberFloor.mat</c>, a dark grey URP Lit material created only when its asset is missing.</summary>
            internal Material Rubber { get; }
        }
    }
}
