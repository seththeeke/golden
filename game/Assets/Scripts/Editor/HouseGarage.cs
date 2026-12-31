using System.Linq;
using Golden.Runtime.Architecture;
using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.SceneManagement;

namespace Golden.Editor
{
    /// <summary>
    /// Builds the garage west of the kitchen (docs/specs/23-house-graybox.md rules 3.23 and 3.24): its shell under <c>House/Garage</c>
    /// with the closed 18 ft sectional garage door in the front wall, the empty opening to the garden in the north wall and the east
    /// wall north of the kitchen; its pieces under the root <c>GarageFurniture</c> (the sports car, the shelving and cabinet run on the
    /// west wall, the bins, shelving, cabinet, workbench and pegboard on the east wall, and two bikes hung on the north wall); and its recessed lights under
    /// <c>Lighting/Garage</c>. Every piece is a root holding <see cref="DecorAuthoring"/> of the garage, built of primitives a Blender
    /// skin replaces later; a piece the player could walk into holds one <c>BoxCollider</c> on its root, and every part is collider-less.
    /// </summary>
    /// <remarks>Runs after <see cref="HouseKitchen.Build"/>, whose west wall is the garage's east wall beside the kitchen.</remarks>
    internal static class HouseGarage
    {
        /// <summary>The garage's room id (rule 3.23.2).</summary>
        internal const string Room = "house-garage";

        /// <summary>The root that holds every garage piece.</summary>
        internal const string FurnitureRootName = "GarageFurniture";

        private const string HouseName = "House";
        private const string ShellName = "Garage";
        private const string LightingGroupName = "Garage";

        private const float Wall = 0.2f;

        // Rule 3.23.2: the interior bounds and the 12 ft ceiling.
        private const float West = -43.0f;
        private const float East = -30.68f;
        private const float South = -9.144f;
        private const float North = 2.5f;
        private const float Height = 3.6576f;

        /// <summary>The kitchen's north wall's outer face: the east wall north of the kitchen starts here (rule 3.18.1).</summary>
        private const float KitchenOuterNorth = -0.4096f;

        // Rule 3.23.5: the working doors' openings, to the kitchen in the kitchen's west wall and to the garden in this north wall.
        private const float KitchenDoorZ = -6.0f;
        private const float GardenDoorX = -39.0f;
        private const float CasingDepth = 0.02f;

        // Rule 3.24.1: the closed sectional garage door, 18 by 8 ft, centered at x -36.84, four rows of sections, the top row glazed.
        private const float DoorX = -36.84f;
        private const float DoorHalfWidth = 2.7432f;
        private const float DoorHeight = 2.4384f;
        private const int DoorRows = 4;
        private const int DoorColumns = 6;
        private const float SectionThickness = 0.04f;
        private const float JointHeight = 0.012f;
        private const float JointDepth = 0.046f;
        private const float PanelMargin = 0.06f;
        private const float PanelRaise = 0.01f;
        private const float GlazingBar = 0.06f;
        private const float GlassThickness = 0.01f;
        private const float TrackY = 2.6f;
        private const float TrackStart = 0.14f;
        private const float TrackLength = 2.8f;
        private const float RailY = 3.35f;
        private const float RailLength = 3.0f;
        private const float MotorY = 3.3f;

        // Rule 3.24.2: the sports car, a low wedge 4.5 by 2.0 by 1.15 m, its front toward local +z, parked facing the garage door
        // with 1.25 m clear between its nose and the door.
        private const float CarLength = 4.5f;
        private const float CarWidth = 2.0f;
        private const float CarHeight = 1.15f;
        private const float CarZ = -5.645f;
        private const float BodyWidth = 1.94f;
        private const float SillY = 0.12f;
        private const float BeltY = 0.45f;
        private const float DeckY = 0.75f;
        private const float RoofY = 1.1f;
        private const float BodyHalfLength = 2.2f;
        private const float CabinFront = 0.2f;
        private const float CabinRear = -1.0f;
        private const float HoodRear = 0.4f;
        private const float WheelDiameter = 0.68f;
        private const float WheelWidth = 0.3f;
        private const float WheelBase = 2.7f;
        private const float RimDiameter = 0.45f;
        private const float RimThickness = 0.015f;

        // Rule 3.24.2: the storage along the west wall, every unit 7 ft high and 0.6 m deep.
        private const float StorageHeight = 2.13f;
        private const float StorageDepth = 0.6f;
        private const float ShelvingWidth = 1.2f;
        private const float CabinetWidth = 0.9f;
        private const float BinWidth = 0.7f;
        private const float BinDepth = 0.45f;
        private const float BinHeight = 0.36f;
        private const float LidThickness = 0.02f;

        // Rule 3.24.2: the workbench on the east wall north of the kitchen door, and the pegboard above it.
        private const float BenchLength = 2.4f;
        private const float BenchDepth = 0.75f;
        private const float BenchHeight = 0.95f;
        private const float BenchZ = -1.4f;
        private const float PegboardBottom = 1.15f;
        private const float PegboardHeight = 1.2f;

        // Rule 3.24.2: the two bikes hung on the north wall, their wheels' centers 1.85 m up and their plane 0.3 m off the wall.
        private const float BikeHubY = 1.85f;
        private const float BikePlane = 0.3f;
        private const float WheelRadius = 0.34f;
        private const float TireTube = 0.035f;
        private const float RimRadius = 0.31f;
        private const float RimTube = 0.015f;
        private const int RingSegments = 20;
        private const int Spokes = 8;
        private const float HalfWheelBase = 0.52f;
        private const float TubeDiameter = 0.035f;
        private const float HandlebarHalfWidth = 0.25f;

        // Rule 3.18.5: recessed lights 0.02 m below the ceiling.
        private const float RecessDepth = 0.02f;

        /// <summary>Rules 3.23.2 and 3.23.5: the garage's plan, with the garage door, the garden door and the kitchen door in its walls.</summary>
        [Unity.Scripting.LifecycleManagement.NoAutoStaticsCleanup]
        internal static readonly RoomPlan Plan = new RoomPlan(
            Room,
            "Garage",
            ShellName,
            West,
            East,
            South,
            North,
            doors: new[]
            {
                new RoomDoorGap(WallSide.SOUTH, DoorX, DoorHalfWidth + HouseSideWalls.CasingWidth),
                new RoomDoorGap(WallSide.NORTH, GardenDoorX, HouseSideWalls.CasingHalfWidth),
                new RoomDoorGap(WallSide.EAST, KitchenDoorZ, HouseSideWalls.CasingHalfWidth),
            });

        /// <summary>The west wall's run, south to north: each unit's kind and its center along z.</summary>
        [Unity.Scripting.LifecycleManagement.NoAutoStaticsCleanup]
        private static readonly (string Name, DecorKind Kind, float Z)[] WestRun =
        {
            ("Shelving1", DecorKind.GARAGE_SHELVING, -8.3f),
            ("Shelving2", DecorKind.GARAGE_SHELVING, -7.1f),
            ("Cabinet1", DecorKind.GARAGE_CABINET, -6.05f),
            ("Cabinet2", DecorKind.GARAGE_CABINET, -5.15f),
            ("Shelving3", DecorKind.GARAGE_SHELVING, -4.1f),
            ("Shelving4", DecorKind.GARAGE_SHELVING, -2.9f),
            ("Cabinet3", DecorKind.GARAGE_CABINET, -1.85f),
        };

        /// <summary>Rule 3.18.5: the downlights' columns on a 4 m pitch, centered on the room and 2.16 m from the side walls.</summary>
        [Unity.Scripting.LifecycleManagement.NoAutoStaticsCleanup]
        private static readonly float[] LightColumns = { -40.84f, -36.84f, -32.84f };

        /// <summary>Rule 3.18.5: the downlights' rows on a 2 m pitch, south first, centered on the room and 1.822 m from the north and south walls.</summary>
        [Unity.Scripting.LifecycleManagement.NoAutoStaticsCleanup]
        private static readonly float[] LightRows = { -7.322f, -5.322f, -3.322f, -1.322f, 0.678f };

        /// <summary>Replaces <c>House/Garage</c>, the root <c>GarageFurniture</c> and <c>Lighting/Garage</c> with rule 3.24's.</summary>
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

            var root = new GameObject(FurnitureRootName) { layer = PlaygroundBuilder.EnvironmentLayer };
            SceneManager.MoveGameObjectToScene(root, scene);
            BuildFurniture(root.transform, m);
            foreach (var t in root.GetComponentsInChildren<Transform>(true))
            {
                t.gameObject.isStatic = true;
            }

            BuildLights(lighting.transform, m);
        }

        /// <summary>
        /// Rules 3.23.3 and 3.24.1: the concrete floor, the ceiling, the west wall, the north wall around the garden opening, the east
        /// wall north of the kitchen, and the south wall around the garage door. Each slab covers the corners outside the interior.
        /// </summary>
        private static void BuildShell(Transform house, Palette m)
        {
            var room = new GameObject(ShellName).transform;
            room.SetParent(house, false);
            var outerWest = West - Wall;
            var outerSouth = South - Wall;
            var outerNorth = North + Wall;

            // The east side ends at the kitchen's west wall, which belongs to the kitchen, and the east wall north of it.
            Slab(room, "Floor", outerWest, East, -Wall, 0f, outerSouth, outerNorth, m.Concrete, false);
            Slab(room, "Ceiling", outerWest, East, Height, Height + Wall, outerSouth, outerNorth, m.Wall, true);
            Slab(room, "WallWest", outerWest, West, 0f, Height, outerSouth, outerNorth, m.Wall, true);
            Slab(room, "WallEast", East, East + Wall, 0f, Height, KitchenOuterNorth, outerNorth, m.Wall, true);

            var gardenWest = GardenDoorX - HouseSideWalls.OpeningHalfWidth;
            var gardenEast = GardenDoorX + HouseSideWalls.OpeningHalfWidth;
            Slab(room, "WallNorth1", West, gardenWest, 0f, Height, North, outerNorth, m.Wall, true);
            Slab(room, "WallNorthHeader", gardenWest, gardenEast, HouseSideWalls.OpeningHeight, Height, North, outerNorth, m.Wall, true);
            Slab(room, "WallNorth2", gardenEast, East, 0f, Height, North, outerNorth, m.Wall, true);
            BuildGardenOpening(room, new Vector3(GardenDoorX, 0f, North + (Wall / 2f)), m.Frame);

            var doorWest = DoorX - DoorHalfWidth;
            var doorEast = DoorX + DoorHalfWidth;
            Slab(room, "WallSouth1", West, doorWest, 0f, Height, outerSouth, South, m.Wall, true);
            Slab(room, "WallSouthHeader", doorWest, doorEast, DoorHeight, Height, outerSouth, South, m.Wall, true);
            Slab(room, "WallSouth2", doorEast, East, 0f, Height, outerSouth, South, m.Wall, true);
            BuildGarageDoor(room, new Vector3(DoorX, 0f, South - (Wall / 2f)), m);
        }

        /// <summary>
        /// Rule 3.23.5: <c>OpeningGarden</c>, the empty opening of the working door <c>house-door-garden</c> at the north wall's center
        /// plane: no leaf, and the three casing bars on both faces, <c>Casing*</c> on the garage face and <c>FarCasing*</c> on the garden face.
        /// </summary>
        private static void BuildGardenOpening(Transform room, Vector3 position, Material frame)
        {
            var root = new GameObject("OpeningGarden") { layer = PlaygroundBuilder.EnvironmentLayer };
            root.transform.SetParent(room, false);
            root.transform.localPosition = position;

            // The garage lies toward -z, the garden toward +z.
            Casing(root.transform, string.Empty, -1f, HouseSideWalls.OpeningHalfWidth, HouseSideWalls.OpeningHeight, frame);
            Casing(root.transform, "Far", 1f, HouseSideWalls.OpeningHalfWidth, HouseSideWalls.OpeningHeight, frame);
        }

        /// <summary>
        /// Three collider-less casing bars along x, <c>{prefix}CasingWest</c>, <c>East</c> and <c>Head</c>, 0.08 m wide and 0.02 m proud of
        /// the wall face toward <paramref name="facing"/> (+1 for +z), around an opening <paramref name="halfWidth"/> by <paramref name="height"/>.
        /// </summary>
        private static void Casing(Transform root, string prefix, float facing, float halfWidth, float height, Material frame)
        {
            var casing = HouseSideWalls.CasingWidth;
            var z = facing * ((Wall / 2f) + (CasingDepth / 2f));
            var sideX = halfWidth + (casing / 2f);
            var sideSize = new Vector3(casing, height, CasingDepth);
            Cube(root, prefix + "CasingWest", new Vector3(-sideX, height / 2f, z), sideSize, frame);
            Cube(root, prefix + "CasingEast", new Vector3(sideX, height / 2f, z), sideSize, frame);
            Cube(root, prefix + "CasingHead", new Vector3(0f, height + (casing / 2f), z), new Vector3(2f * (halfWidth + casing), casing, CasingDepth), frame);
        }

        /// <summary>
        /// Rule 3.24.1: <c>GarageDoor</c> at the south wall's center plane, local +z into the garage. Its root holds the door's only
        /// collider, a box on layer Environment filling the opening through the wall's depth, so the closed door blocks everything. Its
        /// sections are four rows: three of raised panels on both faces, split by dark joints, and <c>GlazedRow</c> on top, a frame of
        /// rails and stiles around six <c>Glass.mat</c> lites that cast no shadow. A lift handle, the horizontal tracks, the opener's rail
        /// and its motor stand inside the garage, and casings frame the opening on both faces; it never opens.
        /// </summary>
        private static void BuildGarageDoor(Transform room, Vector3 position, Palette m)
        {
            var root = new GameObject("GarageDoor") { layer = PlaygroundBuilder.EnvironmentLayer };
            root.transform.SetParent(room, false);
            root.transform.localPosition = position;
            var door = root.transform;
            var width = 2f * DoorHalfWidth;
            var rowHeight = DoorHeight / DoorRows;
            var stop = root.AddComponent<BoxCollider>();
            stop.center = new Vector3(0f, DoorHeight / 2f, 0f);
            stop.size = new Vector3(width, DoorHeight, Wall);

            // The three panelled rows, each with a raised panel per column on both faces.
            var column = width / DoorColumns;
            var panelSize = new Vector3(column - (2f * PanelMargin), rowHeight - (2f * PanelMargin), PanelRaise);
            var panelZ = (SectionThickness + PanelRaise) / 2f;
            for (var r = 0; r < DoorRows - 1; r++)
            {
                var y = (r + 0.5f) * rowHeight;
                Cube(door, $"Section{r + 1}", new Vector3(0f, y, 0f), new Vector3(width, rowHeight, SectionThickness), m.Frame);
                for (var c = 0; c < DoorColumns; c++)
                {
                    var x = (-width / 2f) + ((c + 0.5f) * column);
                    Cube(door, $"Panel{r + 1}{c + 1}Outside", new Vector3(x, y, -panelZ), panelSize, m.Frame);
                    Cube(door, $"Panel{r + 1}{c + 1}Inside", new Vector3(x, y, panelZ), panelSize, m.Frame);
                }
            }

            for (var r = 1; r < DoorRows; r++)
            {
                Cube(door, $"Joint{r}", new Vector3(0f, r * rowHeight, 0f), new Vector3(width, JointHeight, JointDepth), m.Soot);
            }

            // The glazed top row: two rails, seven stiles and six lites between them.
            var glazed = new GameObject("GlazedRow") { layer = PlaygroundBuilder.EnvironmentLayer }.transform;
            glazed.SetParent(door, false);
            var rowBottom = (DoorRows - 1) * rowHeight;
            var half = GlazingBar / 2f;
            Cube(glazed, "RailBottom", new Vector3(0f, rowBottom + half, 0f), new Vector3(width, GlazingBar, SectionThickness), m.Frame);
            Cube(glazed, "RailTop", new Vector3(0f, DoorHeight - half, 0f), new Vector3(width, GlazingBar, SectionThickness), m.Frame);
            var step = (width - GlazingBar) / DoorColumns;
            for (var i = 0; i <= DoorColumns; i++)
            {
                Cube(glazed, $"Stile{i + 1}", new Vector3((-width / 2f) + half + (i * step), rowBottom + (rowHeight / 2f), 0f), new Vector3(GlazingBar, rowHeight, SectionThickness), m.Frame);
            }

            for (var i = 0; i < DoorColumns; i++)
            {
                var x = (-width / 2f) + half + ((i + 0.5f) * step);
                var lite = Cube(glazed, $"Glass{i + 1}", new Vector3(x, rowBottom + (rowHeight / 2f), 0f), new Vector3(step - GlazingBar, rowHeight - (2f * GlazingBar), GlassThickness), m.Glass);
                lite.shadowCastingMode = ShadowCastingMode.Off;
            }

            // Hardware inside the garage, all above head height but the handle and the seal.
            Cube(door, "BottomSeal", new Vector3(0f, 0.01f, 0f), new Vector3(width, 0.02f, 0.05f), m.Soot);
            Cube(door, "LiftHandle", new Vector3(0f, 0.35f, (SectionThickness / 2f) + PanelRaise + 0.015f), new Vector3(0.15f, 0.03f, 0.03f), m.Steel);
            var trackZ = (Wall / 2f) + TrackStart + (TrackLength / 2f);
            foreach (var (name, sign) in new[] { ("West", -1f), ("East", 1f) })
            {
                Cube(door, "Track" + name, new Vector3(sign * (DoorHalfWidth + 0.06f), TrackY, trackZ), new Vector3(0.05f, 0.08f, TrackLength), m.Steel);
            }

            var railZ = (Wall / 2f) + TrackStart + (RailLength / 2f);
            Cube(door, "OpenerRail", new Vector3(0f, RailY, railZ), new Vector3(0.05f, 0.04f, RailLength), m.Steel);
            var motorZ = (Wall / 2f) + TrackStart + RailLength + 0.25f;
            Cube(door, "OpenerMotor", new Vector3(0f, MotorY, motorZ), new Vector3(0.35f, 0.18f, 0.5f), m.CabinetMetal);
            var hangerBottom = MotorY + 0.09f;
            Cube(door, "OpenerHanger", new Vector3(0f, (hangerBottom + Height) / 2f, motorZ), new Vector3(0.03f, Height - hangerBottom, 0.03f), m.Steel);

            // The garage door's casing on both faces, local +z being the garage.
            Casing(door, string.Empty, 1f, DoorHalfWidth, DoorHeight, m.Frame);
            Casing(door, "Far", -1f, DoorHalfWidth, DoorHeight, m.Frame);
        }

        /// <summary>Rule 3.24.2: the car, the west wall's run, the workbench and pegboard, the bins and the two bikes.</summary>
        private static void BuildFurniture(Transform root, Palette m)
        {
            // The car's front is its local +z; turned 180 degrees it faces the garage door to the south.
            SportsCar(root, new Vector3(DoorX, 0f, CarZ), 180f, m);

            // The west wall's run faces east (local +z toward +x).
            foreach (var (name, kind, z) in WestRun)
            {
                var at = new Vector3(West, 0f, z);
                if (kind == DecorKind.GARAGE_SHELVING)
                {
                    Shelving(root, name, at, 90f, m);
                }
                else
                {
                    TallCabinet(root, name, at, 90f, m);
                }
            }

            StorageBins(root, "StorageBins1", new Vector3(West, 0f, -0.45f), 90f, m);
            StorageBins(root, "StorageBins2", new Vector3(West, 0f, 1.15f), 90f, m);

            // The east wall faces west (local +z toward -x): bins south of the kitchen door; shelving, a cabinet, the workbench and
            // bins north of it, every piece clear of the door's 1.2 m approach.
            StorageBins(root, "StorageBins3", new Vector3(East, 0f, -8.2f), -90f, m);
            Shelving(root, "Shelving5", new Vector3(East, 0f, -4.4f), -90f, m);
            TallCabinet(root, "Cabinet4", new Vector3(East, 0f, -3.35f), -90f, m);
            Workbench(root, new Vector3(East, 0f, BenchZ), -90f, m);
            Pegboard(root, new Vector3(East, 0f, BenchZ), -90f, m);
            StorageBins(root, "StorageBins4", new Vector3(East, 0f, 1.5f), -90f, m);

            // The bikes on the north wall face south (local +z toward -z), side by side east of the garden door.
            Bike(root, "Bike1", new Vector3(-37.0f, 0f, North), m.BikeFrame, m);
            Bike(root, "Bike2", new Vector3(-35.0f, 0f, North), m.Paint, m);
        }

        /// <summary>
        /// <c>SportsCar</c>: a low wedge supercar 4.5 by 2.0 by 1.15 m. A body and a rear deck under a sloping hood, a glass canopy with
        /// its windshield and rear screen under a roof, a front splitter, a rear wing on two struts, side intakes, twin exhausts, four
        /// wheels with rims, and glowing headlights and tail lights. One <c>BoxCollider</c> on its root fills its full size.
        /// </summary>
        private static void SportsCar(Transform parent, Vector3 position, float yaw, Palette m)
        {
            var car = Piece(parent, "SportsCar", DecorKind.GARAGE_CAR, position, yaw);
            var collider = car.gameObject.AddComponent<BoxCollider>();
            collider.center = new Vector3(0f, CarHeight / 2f, 0f);
            collider.size = new Vector3(CarWidth, CarHeight, CarLength);

            var front = CarLength / 2f;
            Cube(car, "Body", new Vector3(0f, (SillY + BeltY) / 2f, 0f), new Vector3(BodyWidth, BeltY - SillY, 2f * BodyHalfLength), m.Paint);
            Cube(car, "RearDeck", new Vector3(0f, (BeltY + DeckY) / 2f, (HoodRear - BodyHalfLength) / 2f), new Vector3(BodyWidth, DeckY - BeltY, HoodRear + BodyHalfLength), m.Paint);
            Sloped(car, "Hood", new Vector3(0f, DeckY, HoodRear), new Vector3(0f, BeltY, BodyHalfLength), BodyWidth, 0.3f, m.Paint);

            // The cabin: the hood line at the windshield's foot, so the glass meets the hood.
            var hoodSlope = (DeckY - BeltY) / (BodyHalfLength - HoodRear);
            var windshieldFoot = 1.0f;
            var footY = DeckY - ((windshieldFoot - HoodRear) * hoodSlope);
            var canopy = Cube(car, "Canopy", new Vector3(0f, (DeckY + RoofY) / 2f, (CabinFront + CabinRear) / 2f), new Vector3(1.4f, RoofY - DeckY, CabinFront - CabinRear), m.Glass);
            canopy.shadowCastingMode = ShadowCastingMode.Off;
            Sloped(car, "Windshield", new Vector3(0f, RoofY, CabinFront), new Vector3(0f, footY, windshieldFoot), 1.4f, 0.02f, m.Glass).shadowCastingMode = ShadowCastingMode.Off;
            Sloped(car, "RearScreen", new Vector3(0f, RoofY, CabinRear), new Vector3(0f, DeckY, -1.8f), 1.4f, 0.02f, m.Glass).shadowCastingMode = ShadowCastingMode.Off;
            Cube(car, "Roof", new Vector3(0f, RoofY + 0.015f, (CabinFront + CabinRear) / 2f), new Vector3(1.3f, 0.03f, CabinFront - CabinRear), m.Paint);

            // Aero: the splitter reaches the car's front, the wing its full height.
            Cube(car, "Splitter", new Vector3(0f, 0.08f, front - 0.15f), new Vector3(1.9f, 0.03f, 0.3f), m.Soot);
            foreach (var (side, sign) in new[] { ("West", -1f), ("East", 1f) })
            {
                Cube(car, "WingStrut" + side, new Vector3(sign * 0.6f, (DeckY + 1.13f) / 2f, -1.95f), new Vector3(0.04f, 1.13f - DeckY, 0.12f), m.Soot);
                Cube(car, "WingEndplate" + side, new Vector3(sign * 0.95f, 1.08f, -2.0f), new Vector3(0.02f, 0.14f, 0.32f), m.Soot);
                Cube(car, "Intake" + side, new Vector3(sign * ((BodyWidth / 2f) + 0.005f), 0.55f, -0.6f), new Vector3(0.01f, 0.2f, 0.7f), m.Soot);
                Cube(car, "Headlight" + side, new Vector3(sign * 0.62f, 0.38f, BodyHalfLength + 0.005f), new Vector3(0.45f, 0.07f, 0.01f), m.Emissive);
                Cube(car, "TailLight" + side, new Vector3(sign * 0.6f, 0.62f, -BodyHalfLength - 0.005f), new Vector3(0.5f, 0.06f, 0.01f), m.TailLight);
                var exhaust = Cylinder(car, "Exhaust" + side, new Vector3(sign * 0.25f, 0.25f, -front + 0.035f), 0.09f, 0.07f, m.Steel);
                exhaust.transform.localRotation = Quaternion.Euler(90f, 0f, 0f);
            }

            Cube(car, "Wing", new Vector3(0f, CarHeight - 0.015f, -2.0f), new Vector3(1.9f, 0.03f, 0.3f), m.Soot);

            // The wheels: tires whose outer faces sit 0.015 m inside the car's sides, and rims on those faces out to the full width.
            var wheelX = (CarWidth / 2f) - RimThickness - (WheelWidth / 2f);
            var rimX = (CarWidth / 2f) - (RimThickness / 2f);
            foreach (var (axle, z) in new[] { ("Front", WheelBase / 2f), ("Rear", -WheelBase / 2f) })
            {
                foreach (var (side, sign) in new[] { ("West", -1f), ("East", 1f) })
                {
                    var tire = Cylinder(car, $"Wheel{axle}{side}", new Vector3(sign * wheelX, WheelDiameter / 2f, z), WheelDiameter, WheelWidth, m.Soot);
                    tire.transform.localRotation = Quaternion.Euler(0f, 0f, 90f);
                    var rim = Cylinder(car, $"Rim{axle}{side}", new Vector3(sign * rimX, WheelDiameter / 2f, z), RimDiameter, RimThickness, m.Steel);
                    rim.transform.localRotation = Quaternion.Euler(0f, 0f, 90f);
                }
            }
        }

        /// <summary>A metal shelving unit with its origin on the wall, local +z into the room: four posts, five shelves and lidded bins on the lower four.</summary>
        private static void Shelving(Transform parent, string name, Vector3 position, float yaw, Palette m)
        {
            var unit = Piece(parent, name, DecorKind.GARAGE_SHELVING, position, yaw);
            var halfWidth = ShelvingWidth / 2f;
            foreach (var x in new[] { -halfWidth + 0.02f, halfWidth - 0.02f })
            {
                foreach (var z in new[] { 0.02f, StorageDepth - 0.02f })
                {
                    Cube(unit, $"Post{(x < 0f ? "West" : "East")}{(z < 0.1f ? "Back" : "Front")}", new Vector3(x, StorageHeight / 2f, z), new Vector3(0.04f, StorageHeight, 0.04f), m.Steel);
                }
            }

            var shelves = new[] { 0.1f, 0.6f, 1.1f, 1.6f, 2.1f };
            for (var s = 0; s < shelves.Length; s++)
            {
                Cube(unit, $"Shelf{s + 1}", new Vector3(0f, shelves[s], StorageDepth / 2f), new Vector3(ShelvingWidth, 0.02f, StorageDepth), m.Steel);
            }

            for (var s = 0; s < shelves.Length - 1; s++)
            {
                var top = shelves[s] + 0.01f;
                foreach (var (side, x) in new[] { ("West", -0.29f), ("East", 0.29f) })
                {
                    Bin(unit, $"Bin{s + 1}{side}", new Vector3(x, top, StorageDepth / 2f), new Vector3(0.5f, 0.3f, 0.5f), m);
                }
            }

            Cube(unit, "Carton", new Vector3(0f, shelves[shelves.Length - 1] + 0.01f + 0.12f, StorageDepth / 2f), new Vector3(0.6f, 0.24f, 0.45f), m.Wood);
            Enclose(unit);
        }

        /// <summary>A tall metal cabinet with its origin on the wall, local +z into the room: a plinth, a body, two doors and two bar handles.</summary>
        private static void TallCabinet(Transform parent, string name, Vector3 position, float yaw, Palette m)
        {
            var cabinet = Piece(parent, name, DecorKind.GARAGE_CABINET, position, yaw);
            const float plinth = 0.08f;
            var bodyDepth = StorageDepth - 0.02f;
            Cube(cabinet, "Plinth", new Vector3(0f, plinth / 2f, (bodyDepth / 2f) - 0.02f), new Vector3(CabinetWidth - 0.04f, plinth, bodyDepth - 0.04f), m.Soot);
            var bodyY = plinth + ((StorageHeight - plinth) / 2f);
            Cube(cabinet, "Body", new Vector3(0f, bodyY, bodyDepth / 2f), new Vector3(CabinetWidth, StorageHeight - plinth, bodyDepth), m.CabinetMetal);
            foreach (var (side, sign) in new[] { ("West", -1f), ("East", 1f) })
            {
                Cube(cabinet, "Door" + side, new Vector3(sign * CabinetWidth / 4f, bodyY, bodyDepth + 0.01f), new Vector3((CabinetWidth / 2f) - 0.012f, StorageHeight - plinth - 0.04f, 0.02f), m.CabinetMetal);
                Cube(cabinet, "Handle" + side, new Vector3(sign * 0.04f, 1.1f, bodyDepth + 0.03f), new Vector3(0.02f, 0.3f, 0.02f), m.Steel);
            }

            Enclose(cabinet);
        }

        /// <summary>A stack of six large lidded totes, two along the wall and three high, its origin on the wall, local +z into the room.</summary>
        private static void StorageBins(Transform parent, string name, Vector3 position, float yaw, Palette m)
        {
            var stack = Piece(parent, name, DecorKind.GARAGE_BINS, position, yaw);
            for (var level = 0; level < 3; level++)
            {
                foreach (var (side, x) in new[] { ("West", -0.375f), ("East", 0.375f) })
                {
                    Bin(stack, $"Tote{level + 1}{side}", new Vector3(x, level * (BinHeight + LidThickness), (BinDepth / 2f) + 0.01f), new Vector3(BinWidth, BinHeight, BinDepth), m);
                }
            }

            Enclose(stack);
        }

        /// <summary>A lidded plastic bin standing on <paramref name="bottom"/>: a body of <paramref name="size"/> and a dark lid a little wider.</summary>
        private static void Bin(Transform parent, string name, Vector3 bottom, Vector3 size, Palette m)
        {
            Cube(parent, name, bottom + new Vector3(0f, size.y / 2f, 0f), size, m.Bin);
            Cube(parent, name + "Lid", bottom + new Vector3(0f, size.y + (LidThickness / 2f), 0f), new Vector3(size.x + 0.02f, LidThickness, size.z + 0.02f), m.Soot);
        }

        /// <summary>The workbench on the east wall, local +z into the room: a wood top on steel legs, a lower shelf, a drawer bank, a vise and a toolbox.</summary>
        private static void Workbench(Transform parent, Vector3 position, float yaw, Palette m)
        {
            var bench = Piece(parent, "Workbench", DecorKind.GARAGE_WORKBENCH, position, yaw);
            const float top = 0.05f;
            var halfLength = BenchLength / 2f;
            Cube(bench, "Top", new Vector3(0f, BenchHeight - (top / 2f), BenchDepth / 2f), new Vector3(BenchLength, top, BenchDepth), m.DarkWood);
            foreach (var x in new[] { -halfLength + 0.05f, halfLength - 0.05f })
            {
                foreach (var z in new[] { 0.05f, BenchDepth - 0.05f })
                {
                    Cube(bench, $"Leg{(x < 0f ? "West" : "East")}{(z < 0.1f ? "Back" : "Front")}", new Vector3(x, (BenchHeight - top) / 2f, z), new Vector3(0.05f, BenchHeight - top, 0.05f), m.Steel);
                }
            }

            Cube(bench, "LowerShelf", new Vector3(0f, 0.15f, BenchDepth / 2f), new Vector3(BenchLength - 0.1f, 0.02f, BenchDepth - 0.1f), m.Wood);
            var drawerY = (0.16f + BenchHeight - top) / 2f;
            var drawerHeight = BenchHeight - top - 0.16f;
            Cube(bench, "DrawerBank", new Vector3(0.75f, drawerY, BenchDepth / 2f), new Vector3(0.6f, drawerHeight, BenchDepth - 0.08f), m.CabinetMetal);
            for (var i = 0; i < 3; i++)
            {
                var y = 0.16f + ((i + 0.5f) * drawerHeight / 3f);
                Cube(bench, $"DrawerPull{i + 1}", new Vector3(0.75f, y, BenchDepth - 0.03f), new Vector3(0.2f, 0.02f, 0.02f), m.Steel);
            }

            Cube(bench, "ViseBase", new Vector3(-0.95f, BenchHeight + 0.04f, BenchDepth - 0.12f), new Vector3(0.14f, 0.08f, 0.2f), m.Steel);
            Cube(bench, "ViseJaw", new Vector3(-0.95f, BenchHeight + 0.12f, BenchDepth - 0.06f), new Vector3(0.18f, 0.08f, 0.06f), m.Steel);
            Cube(bench, "Toolbox", new Vector3(0.2f, BenchHeight + 0.125f, 0.25f), new Vector3(0.5f, 0.25f, 0.25f), m.Paint);
            Cube(bench, "ToolboxHandle", new Vector3(0.2f, BenchHeight + 0.265f, 0.25f), new Vector3(0.25f, 0.03f, 0.03f), m.Soot);
            Enclose(bench);
        }

        /// <summary>
        /// The pegboard on the east wall above the workbench, local +z into the room, collider-less: a board from 1.15 to 2.35 m and its
        /// tools, a hammer, three wrenches, three screwdrivers, pliers, a saw, and a small shelf of cans.
        /// </summary>
        private static void Pegboard(Transform parent, Vector3 position, float yaw, Palette m)
        {
            var board = Piece(parent, "Pegboard", DecorKind.GARAGE_PEGBOARD, position, yaw);
            const float face = 0.02f;
            const float tool = 0.04f;
            Cube(board, "Board", new Vector3(0f, PegboardBottom + (PegboardHeight / 2f), face / 2f), new Vector3(BenchLength, PegboardHeight, face), m.Wood);

            Cube(board, "HammerHandle", new Vector3(-0.95f, 1.72f, tool), new Vector3(0.03f, 0.3f, 0.03f), m.Wood);
            Cube(board, "HammerHead", new Vector3(-0.95f, 1.89f, tool), new Vector3(0.13f, 0.04f, 0.04f), m.Steel);
            for (var i = 0; i < 3; i++)
            {
                var length = 0.2f + (0.05f * i);
                Cube(board, $"Wrench{i + 1}", new Vector3(-0.7f + (0.1f * i), 2.0f - (length / 2f), tool), new Vector3(0.025f, length, 0.01f), m.Steel);
            }

            for (var i = 0; i < 3; i++)
            {
                var x = -0.3f + (0.1f * i);
                Cylinder(board, $"ScrewdriverHandle{i + 1}", new Vector3(x, 1.95f, tool), 0.03f, 0.1f, m.Soot);
                Cylinder(board, $"ScrewdriverShaft{i + 1}", new Vector3(x, 1.82f, tool), 0.006f, 0.16f, m.Steel);
            }

            Cube(board, "PliersWest", new Vector3(0.05f, 1.82f, tool), new Vector3(0.02f, 0.2f, 0.01f), m.Soot);
            Cube(board, "PliersEast", new Vector3(0.09f, 1.82f, tool), new Vector3(0.02f, 0.2f, 0.01f), m.Soot);
            Cube(board, "SawBlade", new Vector3(0.6f, 2.12f, tool), new Vector3(0.5f, 0.12f, 0.004f), m.Steel);
            Cube(board, "SawHandle", new Vector3(0.9f, 2.12f, tool), new Vector3(0.12f, 0.11f, 0.025f), m.Wood);
            Cube(board, "Shelf", new Vector3(0.6f, 1.45f, face + 0.075f), new Vector3(0.7f, 0.02f, 0.15f), m.Steel);
            for (var i = 0; i < 4; i++)
            {
                Cylinder(board, $"Can{i + 1}", new Vector3(0.35f + (0.16f * i), 1.53f, face + 0.075f), 0.08f, 0.14f, i % 2 == 0 ? m.Paint : m.Bin);
            }
        }

        /// <summary>
        /// A bike hung flat against the north wall on two hooks, its origin on the wall and its plane 0.3 m out (local +z): two wheels,
        /// each a tire ring and a rim ring of short cylinders with a hub and eight spokes, a diamond frame of thin cylinders, a fork,
        /// a handlebar, a saddle and a crank with pedals. One <c>BoxCollider</c> on its root encloses it.
        /// </summary>
        private static void Bike(Transform parent, string name, Vector3 position, Material frame, Palette m)
        {
            var bike = Piece(parent, name, DecorKind.GARAGE_BIKE, position, 180f);
            var rear = new Vector3(-HalfWheelBase, BikeHubY, BikePlane);
            var front = new Vector3(HalfWheelBase, BikeHubY, BikePlane);
            Wheel(bike, "RearWheel", rear, m);
            Wheel(bike, "FrontWheel", front, m);

            var bracket = new Vector3(-0.08f, BikeHubY - 0.05f, BikePlane);
            var seatJoint = new Vector3(-0.18f, BikeHubY + 0.45f, BikePlane);
            var seatTop = new Vector3(-0.21f, BikeHubY + 0.57f, BikePlane);
            var headTop = new Vector3(0.38f, BikeHubY + 0.45f, BikePlane);
            var headBottom = new Vector3(0.42f, BikeHubY + 0.32f, BikePlane);
            Rod(bike, "SeatTube", bracket, seatJoint, TubeDiameter, frame);
            Rod(bike, "TopTube", seatJoint, headTop, TubeDiameter, frame);
            Rod(bike, "DownTube", bracket, headBottom, TubeDiameter * 1.2f, frame);
            Rod(bike, "HeadTube", headBottom, headTop, TubeDiameter * 1.3f, frame);
            foreach (var (side, dz) in new[] { ("Left", -0.04f), ("Right", 0.04f) })
            {
                var offset = new Vector3(0f, 0f, dz);
                Rod(bike, "ChainStay" + side, bracket, rear + offset, TubeDiameter * 0.7f, frame);
                Rod(bike, "SeatStay" + side, seatJoint, rear + offset, TubeDiameter * 0.6f, frame);
                Rod(bike, "Fork" + side, headBottom, front + offset, TubeDiameter * 0.7f, frame);
            }

            Rod(bike, "SeatPost", seatJoint, seatTop, 0.025f, m.Steel);
            Cube(bike, "Saddle", seatTop + new Vector3(-0.03f, 0.03f, 0f), new Vector3(0.26f, 0.05f, 0.12f), m.Soot);
            var stemTop = headTop + new Vector3(-0.02f, 0.1f, 0f);
            Rod(bike, "Stem", headTop, stemTop, 0.025f, m.Steel);
            Rod(bike, "Handlebar", stemTop + new Vector3(0f, 0f, -HandlebarHalfWidth), stemTop + new Vector3(0f, 0f, HandlebarHalfWidth), 0.025f, m.Steel);
            foreach (var (side, dz) in new[] { ("Left", -1f), ("Right", 1f) })
            {
                Rod(bike, "Grip" + side, stemTop + new Vector3(0f, 0f, dz * (HandlebarHalfWidth - 0.12f)), stemTop + new Vector3(0f, 0f, dz * HandlebarHalfWidth), 0.032f, m.Soot);
            }

            Rod(bike, "Chainring", bracket + new Vector3(0f, 0f, 0.03f), bracket + new Vector3(0f, 0f, 0.04f), 0.18f, m.Steel);
            var crankEnd = bracket + new Vector3(0.12f, -0.12f, 0f);
            Rod(bike, "Crank", bracket + new Vector3(0f, 0f, 0.06f), crankEnd + new Vector3(0f, 0f, 0.06f), 0.025f, m.Steel);
            Cube(bike, "Pedal", crankEnd + new Vector3(0f, 0f, 0.11f), new Vector3(0.09f, 0.02f, 0.09f), m.Soot);

            // Two hooks from the wall hold the wheels at their tops.
            foreach (var (hook, hub) in new[] { ("HookRear", rear), ("HookFront", front) })
            {
                var y = hub.y + WheelRadius + TireTube;
                Rod(bike, hook, new Vector3(hub.x, y, 0f), new Vector3(hub.x, y, BikePlane + 0.03f), 0.015f, m.Steel);
                Rod(bike, hook + "Tip", new Vector3(hub.x, y, BikePlane + 0.03f), new Vector3(hub.x, y + 0.06f, BikePlane + 0.03f), 0.015f, m.Steel);
            }

            Enclose(bike);
        }

        /// <summary>A bike wheel in its piece's x-y plane at <paramref name="hub"/>: a tire ring, a rim ring, a hub along z and eight spokes.</summary>
        private static void Wheel(Transform bike, string name, Vector3 hub, Palette m)
        {
            Ring(bike, name + "Tire", hub, WheelRadius, TireTube, m.Soot);
            Ring(bike, name + "Rim", hub, RimRadius, RimTube, m.Steel);
            Rod(bike, name + "Hub", hub + new Vector3(0f, 0f, -0.05f), hub + new Vector3(0f, 0f, 0.05f), 0.04f, m.Steel);
            for (var i = 0; i < Spokes; i++)
            {
                var angle = 2f * Mathf.PI * i / Spokes;
                var direction = new Vector3(Mathf.Cos(angle), Mathf.Sin(angle), 0f);
                Rod(bike, $"{name}Spoke{i + 1}", hub, hub + (direction * RimRadius), 0.004f, m.Steel);
            }
        }

        /// <summary>A torus-like ring of short cylinders in the x-y plane around <paramref name="center"/>, each chord a little long so the ring closes.</summary>
        private static void Ring(Transform parent, string name, Vector3 center, float radius, float tube, Material material)
        {
            for (var i = 0; i < RingSegments; i++)
            {
                var a0 = 2f * Mathf.PI * i / RingSegments;
                var a1 = 2f * Mathf.PI * (i + 1) / RingSegments;
                var p0 = center + (new Vector3(Mathf.Cos(a0), Mathf.Sin(a0), 0f) * radius);
                var p1 = center + (new Vector3(Mathf.Cos(a1), Mathf.Sin(a1), 0f) * radius);
                var mid = (p0 + p1) / 2f;
                var along = (p1 - p0).normalized * ((Vector3.Distance(p0, p1) + tube) / 2f);
                Rod(parent, $"{name}{i + 1}", mid - along, mid + along, tube, material);
            }
        }

        /// <summary>Rule 3.18.5: the downlights on a 4 by 2 m grid under <c>Lighting/Garage</c>, south row first and west first in each row.</summary>
        private static void BuildLights(Transform lighting, Palette m)
        {
            var group = new GameObject(LightingGroupName).transform;
            group.SetParent(lighting, false);
            var index = 1;
            foreach (var z in LightRows)
            {
                foreach (var x in LightColumns)
                {
                    HouseLighting.Downlight(group, $"GarageDownlight{index++:00}", new Vector3(x, Height - RecessDepth, z), m.Emissive);
                }
            }
        }

        /// <summary>A collider-less root on layer Environment holding <see cref="DecorAuthoring"/> of <paramref name="kind"/> in the garage.</summary>
        private static Transform Piece(Transform parent, string name, DecorKind kind, Vector3 position, float yaw)
        {
            var piece = new GameObject(name) { layer = PlaygroundBuilder.EnvironmentLayer };
            piece.transform.SetParent(parent, false);
            piece.transform.SetPositionAndRotation(position, Quaternion.Euler(0f, yaw, 0f));
            var authoring = new SerializedObject(piece.AddComponent<DecorAuthoring>());
            authoring.FindProperty("kind").enumValueIndex = (int)kind;
            authoring.FindProperty("roomId").stringValue = Room;
            authoring.ApplyModifiedPropertiesWithoutUndo();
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

        /// <summary>An upright cylinder of <paramref name="diameter"/> and <paramref name="height"/>; the primitive is 2 units tall, so its y scale is half the height.</summary>
        private static Renderer Cylinder(Transform parent, string name, Vector3 center, float diameter, float height, Material material) =>
            PlaygroundBuilder.Part(PrimitiveType.Cylinder, name, parent, center, new Vector3(diameter, height / 2f, diameter), material);

        /// <summary>A collider-less cylinder of <paramref name="diameter"/> from <paramref name="from"/> to <paramref name="to"/> in the parent's space.</summary>
        private static Renderer Rod(Transform parent, string name, Vector3 from, Vector3 to, float diameter, Material material)
        {
            var rod = Cylinder(parent, name, (from + to) / 2f, diameter, Vector3.Distance(from, to), material);
            rod.transform.localRotation = Quaternion.FromToRotation(Vector3.up, to - from);
            return rod;
        }

        /// <summary>
        /// A collider-less slab of <paramref name="width"/> along x whose top face runs from <paramref name="topFrom"/> to
        /// <paramref name="topTo"/> in the y-z plane, <paramref name="thickness"/> deep below that face.
        /// </summary>
        private static Renderer Sloped(Transform parent, string name, Vector3 topFrom, Vector3 topTo, float width, float thickness, Material material)
        {
            var along = topTo - topFrom;
            var normal = Vector3.Cross(along, Vector3.right).normalized;
            if (normal.y < 0f)
            {
                normal = -normal;
            }

            var center = ((topFrom + topTo) / 2f) - (normal * (thickness / 2f));
            var slab = Cube(parent, name, center, new Vector3(width, thickness, along.magnitude), material);
            slab.transform.localRotation = Quaternion.LookRotation(along, normal);
            return slab;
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

        /// <summary>The material at <c>Assets/Art/Placeholder/&lt;name&gt;.mat</c>, loaded as it is, or created in <paramref name="rgb"/> when missing.</summary>
        private static Material Ensure(string name, int rgb, float smoothness, float metallic)
        {
            var existing = AssetDatabase.LoadAssetAtPath<Material>($"{PlaygroundBuilder.ArtFolder}/{name}.mat");
            if (existing != null)
            {
                return existing;
            }

            var material = PlaygroundBuilder.LitMaterial(name, PlaygroundBuilder.Hex(rgb));
            material.SetFloat("_Smoothness", smoothness);
            material.SetFloat("_Metallic", metallic);
            EditorUtility.SetDirty(material);
            return material;
        }

        /// <summary>A glowing material at <c>Assets/Art/Placeholder/&lt;name&gt;.mat</c>, loaded as it is, or created in <paramref name="rgb"/> when missing.</summary>
        private static Material EnsureEmissive(string name, int rgb)
        {
            var existing = AssetDatabase.LoadAssetAtPath<Material>($"{PlaygroundBuilder.ArtFolder}/{name}.mat");
            if (existing != null)
            {
                return existing;
            }

            var material = PlaygroundBuilder.LitMaterial(name, PlaygroundBuilder.Hex(rgb));
            material.EnableKeyword("_EMISSION");
            material.SetColor("_EmissionColor", PlaygroundBuilder.Hex(rgb) * 2f);
            material.globalIlluminationFlags = MaterialGlobalIlluminationFlags.RealtimeDirectEmission;
            EditorUtility.SetDirty(material);
            return material;
        }

        /// <summary>The garage's materials, loaded once per build; the garage's own colors are created only when their assets are missing.</summary>
        private sealed class Palette
        {
            internal Palette()
            {
                Wall = Placeholder("Wall");
                Concrete = Ensure("Concrete", 0xA8A49C, 0.1f, 0f);
                Frame = Placeholder("Frame");
                Glass = Placeholder("Glass");
                Soot = Placeholder("Soot");
                Steel = Placeholder("Steel");
                Wood = Placeholder("Wood");
                DarkWood = Placeholder("DarkWood");
                Emissive = Placeholder(HouseLighting.EmissiveName);
                Paint = Ensure("CarPaint", 0xE3A21A, 0.75f, 0.4f);
                TailLight = EnsureEmissive("TailLight", 0xC8102E);
                Bin = Ensure("StorageBin", 0x3A5F8F, 0.3f, 0f);
                CabinetMetal = Ensure("CabinetMetal", 0x3B4046, 0.5f, 0.6f);
                BikeFrame = Ensure("BikeFrame", 0x1F5FA8, 0.6f, 0.3f);
            }

            internal Material Wall { get; }

            /// <summary><c>Concrete.mat</c>, the garage floor's concrete gray (rule 3.24.2).</summary>
            internal Material Concrete { get; }

            internal Material Frame { get; }

            internal Material Glass { get; }

            internal Material Soot { get; }

            internal Material Steel { get; }

            internal Material Wood { get; }

            internal Material DarkWood { get; }

            /// <summary><c>HouseEmissive.mat</c>, for the downlights' trims and the car's headlights.</summary>
            internal Material Emissive { get; }

            /// <summary><c>CarPaint.mat</c>, the sports car's glossy yellow.</summary>
            internal Material Paint { get; }

            /// <summary><c>TailLight.mat</c>, a glowing red.</summary>
            internal Material TailLight { get; }

            /// <summary><c>StorageBin.mat</c>, blue plastic.</summary>
            internal Material Bin { get; }

            /// <summary><c>CabinetMetal.mat</c>, charcoal powder-coated steel.</summary>
            internal Material CabinetMetal { get; }

            /// <summary><c>BikeFrame.mat</c>, a blue frame for one of the bikes.</summary>
            internal Material BikeFrame { get; }
        }
    }
}
