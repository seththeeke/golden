using System.Collections;
using System.Linq;
using Golden.Runtime.Architecture;
using Golden.Runtime.Furniture;
using Golden.Runtime.Tests.Player;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.Rendering;
using UnityEngine.TestTools;

namespace Golden.Runtime.Tests.House
{
    /// <summary>docs/specs/23-house-graybox.md section 8 and legs HOUSE-11, HOUSE-15 and HOUSE-19: the grand kitchen of rule 3.18.</summary>
    public sealed class HouseKitchenTests : InputTestFixture
    {
        private const string Scene = "House";
        private const string Room = "house-kitchen";
        private const string ShellPath = "/House/Kitchen";
        private const string FurniturePath = "/KitchenFurniture";
        private const string LightsPath = "/Lighting/Kitchen";
        private const string ChandelierName = "IslandChandelier";
        private const int EnvironmentLayer = 6;
        private const float Tolerance = 0.002f;
        private const float SizeTolerance = 0.01f;
        private const float RayLength = 100f;

        // Rule 3.18.1: the interior bounds and the ceiling.
        private const float West = -30.48f;
        private const float East = -10.868f;
        private const float South = -9.144f;
        private const float North = -0.6096f;
        private const float Height = 3.6576f;

        // Rule 3.9.3 in a 12 ft room: the baseboard's top and the crown's bottom, the bands nothing on a wall may enter.
        private const float BaseboardTop = 0.1334f;
        private const float CrownBottom = 3.5576f;

        // Rule 3.18.2: the floor-to-ceiling windows, 12 ft wide from 0.15 to 3.45 m, in the south wall's center plane.
        private const float WindowHalfWidth = 1.8288f;
        private const float WindowSill = 0.15f;
        private const float WindowHead = 3.45f;
        private const float WindowZ = -9.244f;

        /// <summary>Where a ray south from the kitchen counts as outside: past the south wall's outer face at z -9.344.</summary>
        private const float OutsideZ = -9.4f;

        /// <summary>Where each window ray starts, south of the table's chairs and the island's stools.</summary>
        private const float WindowRayStartZ = -8.5f;

        // Rule 3.18.4.1: the base run, the uppers and the appliances.
        private const float BaseHeight = 0.9652f;
        private const float BaseDepth = 0.7112f;
        private const float BaseReach = BaseDepth + 0.05f;
        private const float UpperBottom = 1.5f;
        private const float TierSplit = 2.75f;
        private const float UpperTop = 3.45f;
        private const float UpperDepth = 0.4f;
        private const float TallWidth = 0.9144f;
        private const float TallHeight = 2.4384f;
        private const float FridgeWidth = 1.2192f;
        private const float FridgeDepth = 0.762f;
        private const float RangeWidth = 1.2192f;
        private const float HoodWidth = 1.6f;
        private const float DishwasherWidth = 0.6096f;
        private const float SinkWidth = 0.9144f;
        private const float RunWest = -30.2f;
        private const float RunEast = -16.0f;

        // Rule 3.18.4.3: the island.
        private const float IslandX = -21.5f;
        private const float IslandZ = -5.0f;
        private const float IslandLength = 4.8768f;
        private const float IslandDepth = 1.524f;
        private const float IslandOverhang = 0.35f;
        private const int StoolCount = 6;

        // Rule 3.18.4.4: the round table in the south-east corner, and the kitchen door's path its chairs keep clear of.
        private const float TableX = -13.2f;
        private const float TableZ = -7.5f;
        private const float TableDiameter = 1.524f;
        private const float TableHeight = 0.76f;
        private const float DoorPathSouth = -6.1f;

        // Rule 3.18.4.7: the chandelier.
        private const float ChandelierBottom = 2.3f;
        private const float ChandelierLength = 2.8f;
        private const float ChandelierWidth = 0.5f;
        private const int ChandelierLights = 3;
        private const int CrystalRows = 3;
        private const float ChandelierLightRange = 5f;
        private const float ChandelierLightIntensity = 2f;

        // Rule 3.18.4.8 and rule 3.14.9: the pictures.
        private const int LeastPictures = 4;
        private const float PictureCenterY = 1.9f;
        private const float PictureClearance = 0.3f;
        private const float DoorCasingHalfWidth = 0.5372f;
        private const float GarageZ = -6.0f;
        private const float KitchenDoorZ = -5.5f;

        // Rules 3.11.2 and 3.23.5: the garage opening, 3 by 8 ft in the 0.2 m west wall, with 0.08 m casings 0.02 m proud of both faces.
        private const float WallThickness = 0.2f;
        private const float OpeningHalfWidth = 0.4572f;
        private const float OpeningHeight = 2.4384f;
        private const float CasingWidth = 0.08f;
        private const float CasingDepth = 0.02f;

        // Rule 3.18.4.9: the wine cellar in the north-east corner, the kitchen door's opening it keeps 1.2 m clear in front of, and its renderer budget.
        private const string CellarName = "WineCellar";
        private const float CellarWest = -15.9f;
        private const float CellarSouth = -4.4f;
        private const float DoorClearance = 1.2f;
        private const int CellarRendererLimit = 600;
        private const float WalkSeconds = 2.5f;

        /// <summary>Rule 3.18.5: the downlights' height and their least distance from every wall.</summary>
        private const float DownlightY = 3.6376f;
        private const float WallClearance = 0.6f;
        private const int DownlightCount = 20;

        /// <summary>The height of the rays from each chair toward the table: inside the table's top, which spans y 0.71 to 0.76.</summary>
        private const float TopRayHeight = 0.74f;

        /// <summary>
        /// A point between the island and the wine cellar, above the cabinets' 3.45 m tops and under the ceiling, south of the cellar's
        /// front and north of the garage opening, so its rays meet every wall's face.
        /// </summary>
        private static Vector3 Middle => new Vector3(-17.0f, 3.55f, -5.0f);

        private PlayerTestSupport _player = new PlayerTestSupport();
        private Keyboard _keyboard = null!;

        /// <summary>Rule 3.18.2: each window's name and center along x.</summary>
        private static (string Name, float X)[] Windows() => new[]
        {
            ("KitchenWindow1", -27.0f),
            ("KitchenWindow2", -20.7f),
            ("KitchenWindow3", -14.4f),
        };

        /// <summary>Rule 3.18.4: every furniture piece, each with one collider on its root.</summary>
        private static (string Name, FurnitureKind Kind)[] FurniturePieces() => new[]
        {
            ("TallCabinet", FurnitureKind.TALL_CABINET),
            ("WallOvens", FurnitureKind.WALL_OVEN),
            ("Fridge", FurnitureKind.FRIDGE),
            ("BaseCabinetWest", FurnitureKind.BASE_CABINET),
            ("Sink", FurnitureKind.SINK),
            ("Dishwasher", FurnitureKind.DISHWASHER),
            ("BaseCabinetCoffee", FurnitureKind.BASE_CABINET),
            ("Range", FurnitureKind.RANGE),
            ("BaseCabinetEast", FurnitureKind.BASE_CABINET),
            ("UpperCabinetWest", FurnitureKind.UPPER_CABINET),
            ("UpperCabinetEast", FurnitureKind.UPPER_CABINET),
            ("Island", FurnitureKind.ISLAND),
            ("IslandStool1", FurnitureKind.STOOL),
            ("IslandStool2", FurnitureKind.STOOL),
            ("IslandStool3", FurnitureKind.STOOL),
            ("IslandStool4", FurnitureKind.STOOL),
            ("IslandStool5", FurnitureKind.STOOL),
            ("IslandStool6", FurnitureKind.STOOL),
            ("KitchenTable", FurnitureKind.ROUND_TABLE),
            ("KitchenChair1", FurnitureKind.DINING_CHAIR),
            ("KitchenChair2", FurnitureKind.DINING_CHAIR),
            ("KitchenChair3", FurnitureKind.DINING_CHAIR),
            ("KitchenChair4", FurnitureKind.DINING_CHAIR),
            ("KitchenChair5", FurnitureKind.DINING_CHAIR),
            ("KitchenChair6", FurnitureKind.DINING_CHAIR),
            (CellarName, FurnitureKind.KITCHEN_WINE_CELLAR),
        };

        /// <summary>Rules 3.18.4.5 to 3.18.4.8: the collider-less dressing pieces, the chandelier and the pictures.</summary>
        private static (string Name, DecorKind Kind)[] DecorPieces() => new[]
        {
            ("Pot", DecorKind.DISHWARE),
            ("Pan", DecorKind.DISHWARE),
            ("CoffeeMaker", DecorKind.COFFEE_MAKER),
            ("CanisterSet", DecorKind.CANISTER_SET),
            ("FruitBowl", DecorKind.FRUIT_BOWL),
            ("KitchenRunner", DecorKind.CARPET),
            (ChandelierName, DecorKind.KITCHEN_CHANDELIER),
            ("KitchenPicture1", DecorKind.PICTURE),
            ("KitchenPicture2", DecorKind.PICTURE),
            ("KitchenPicture3", DecorKind.PICTURE),
            ("KitchenPicture4", DecorKind.PICTURE),
            ("KitchenPicture5", DecorKind.PICTURE),
            ("KitchenPicture6", DecorKind.PICTURE),
        };

        /// <summary>The base run's pieces: each reaches 38 in high and from the north wall to the counter's front edge.</summary>
        private static string[] BasePieces() => new[] { "BaseCabinetWest", "Sink", "Dishwasher", "BaseCabinetCoffee", "Range", "BaseCabinetEast" };

        public override void Setup()
        {
            base.Setup();
            _keyboard = InputSystem.AddDevice<Keyboard>();
            InputSystem.AddDevice<Mouse>();
            _player = new PlayerTestSupport();
        }

        public override void TearDown()
        {
            PlayerTestSupport.RestoreTime();
            base.TearDown();
        }

        private static GameObject Find(string path)
        {
            var found = GameObject.Find(path);
            Assert.IsNotNull(found, $"the house has no {path}");
            return found;
        }

        private static Bounds ColliderBounds(string name) => Find($"{FurniturePath}/{name}").GetComponent<BoxCollider>().bounds;

        private static Bounds PartBounds(string piece, string part)
        {
            var child = Find($"{FurniturePath}/{piece}").transform.Find(part);
            Assert.IsNotNull(child, $"{piece} has no {part}");
            return child.GetComponent<Renderer>().bounds;
        }

        /// <summary>The nearest Environment hit from <paramref name="origin"/> along <paramref name="direction"/>.</summary>
        private static RaycastHit Nearest(Vector3 origin, Vector3 direction)
        {
            Assert.IsTrue(
                Physics.Raycast(origin, direction, out var hit, RayLength, 1 << EnvironmentLayer, QueryTriggerInteraction.Ignore),
                $"a ray from {origin} along {direction} meets nothing");
            return hit;
        }

        private static Bounds RendererBounds(GameObject piece)
        {
            var renderers = piece.GetComponentsInChildren<Renderer>();
            Assert.IsNotEmpty(renderers, $"{piece.name} has no renderer");
            var bounds = renderers[0].bounds;
            foreach (var renderer in renderers.Skip(1))
            {
                bounds.Encapsulate(renderer.bounds);
            }

            return bounds;
        }

        private static void AssertInsideRoom(Bounds bounds, string name)
        {
            Assert.GreaterOrEqual(bounds.min.x, West - Tolerance, $"{name} reaches past the west wall: {bounds}");
            Assert.LessOrEqual(bounds.max.x, East + Tolerance, $"{name} reaches past the east wall: {bounds}");
            Assert.GreaterOrEqual(bounds.min.z, South - Tolerance, $"{name} reaches past the south wall: {bounds}");
            Assert.LessOrEqual(bounds.max.z, North + Tolerance, $"{name} reaches past the north wall: {bounds}");
            Assert.GreaterOrEqual(bounds.min.y, -Tolerance, $"{name} reaches under the floor: {bounds}");
            Assert.LessOrEqual(bounds.max.y, Height + Tolerance, $"{name} reaches over the ceiling: {bounds}");
        }

        /// <summary>Three collider-less <c>Frame.mat</c> bars named <paramref name="prefix"/><c>Casing*</c> on the wall face at <paramref name="face"/>, proud toward <paramref name="outward"/>.</summary>
        private static void AssertGarageCasing(Transform door, string prefix, float face, float outward)
        {
            var proud = face + (outward * CasingDepth);
            foreach (var bar in new[] { "CasingSouth", "CasingNorth", "CasingHead" })
            {
                var part = door.Find(prefix + bar);
                Assert.IsNotNull(part, $"DoorGarage has no {prefix}{bar}");
                Assert.AreEqual("Frame", part.GetComponent<Renderer>().sharedMaterial.name, $"DoorGarage/{prefix}{bar} material");
                var bounds = part.GetComponent<Renderer>().bounds;
                Assert.AreEqual(Mathf.Min(face, proud), bounds.min.x, Tolerance, $"DoorGarage/{prefix}{bar} is not 0.02 m proud of the wall: {bounds}");
                Assert.AreEqual(Mathf.Max(face, proud), bounds.max.x, Tolerance, $"DoorGarage/{prefix}{bar} is not 0.02 m proud of the wall: {bounds}");
            }

            var south = door.Find(prefix + "CasingSouth").GetComponent<Renderer>().bounds;
            var north = door.Find(prefix + "CasingNorth").GetComponent<Renderer>().bounds;
            var head = door.Find(prefix + "CasingHead").GetComponent<Renderer>().bounds;
            Assert.AreEqual(GarageZ - OpeningHalfWidth - CasingWidth, south.min.z, Tolerance, $"DoorGarage's {prefix}south casing");
            Assert.AreEqual(GarageZ - OpeningHalfWidth, south.max.z, Tolerance, $"DoorGarage's {prefix}south casing");
            Assert.AreEqual(GarageZ + OpeningHalfWidth, north.min.z, Tolerance, $"DoorGarage's {prefix}north casing");
            Assert.AreEqual(GarageZ + OpeningHalfWidth + CasingWidth, north.max.z, Tolerance, $"DoorGarage's {prefix}north casing");
            Assert.AreEqual(OpeningHeight, head.min.y, Tolerance, $"DoorGarage's {prefix}head casing bottom");
            Assert.AreEqual(OpeningHeight + CasingWidth, head.max.y, Tolerance, $"DoorGarage's {prefix}head casing top");
        }

        private static void AssertSize(Vector3 expected, Bounds bounds, string name)
        {
            Assert.AreEqual(expected.x, bounds.size.x, SizeTolerance, $"{name}'s width: {bounds}");
            Assert.AreEqual(expected.y, bounds.size.y, SizeTolerance, $"{name}'s height: {bounds}");
            Assert.AreEqual(expected.z, bounds.size.z, SizeTolerance, $"{name}'s depth: {bounds}");
        }

        [UnityTest]
        public IEnumerator RaysFromTheRoomMeetTheShellAtItsInteriorBounds()
        {
            yield return _player.Load(Scene, false);
            foreach (var part in new[] { "Floor", "Ceiling", "WallNorth", "WallWest1", "WallWestHeader", "WallWest2", "WallSouthBase", "WallSouthTop", "DoorGarage" })
            {
                Find($"{ShellPath}/{part}");
            }

            Assert.AreEqual(West, Nearest(Middle, Vector3.left).point.x, Tolerance, "the west wall's face");
            Assert.AreEqual(East, Nearest(Middle, Vector3.right).point.x, Tolerance, "the east wall's face");
            Assert.AreEqual(South, Nearest(Middle, Vector3.back).point.z, Tolerance, "the south wall's face");
            Assert.AreEqual(North, Nearest(Middle, Vector3.forward).point.z, Tolerance, "the north wall's face");
            Assert.AreEqual(Height, Nearest(Middle, Vector3.up).point.y, Tolerance, "the ceiling");
            Assert.AreEqual(0f, Nearest(Middle, Vector3.down).point.y, Tolerance, "the floor");
        }

        [UnityTest]
        public IEnumerator TheGarageOpeningIsEmptyWithACasingOnBothFaces()
        {
            yield return _player.Load(Scene, false);
            var door = Find($"{ShellPath}/DoorGarage");
            Assert.AreEqual(West - (WallThickness / 2f), door.transform.position.x, Tolerance, "the garage opening's wall plane");
            Assert.AreEqual(GarageZ, door.transform.position.z, Tolerance, "the garage opening's center");
            Assert.IsNull(door.transform.Find("Leaf"), "DoorGarage still has a leaf");
            Assert.IsNull(door.transform.Find("Pull"), "DoorGarage still has a pull");
            Assert.AreEqual(0, door.GetComponentsInChildren<Collider>().Length, "DoorGarage holds a collider");
            AssertGarageCasing(door.transform, string.Empty, West, 1f);
            AssertGarageCasing(door.transform, "Far", West - WallThickness, -1f);

            // Nothing of the house's shell fills the opening; the working door's panel lives under Doors.
            var house = Find("/House").transform;
            var center = new Vector3(West - (WallThickness / 2f), OpeningHeight / 2f, GarageZ);
            var extents = new Vector3(WallThickness / 2f, (OpeningHeight / 2f) - 0.05f, OpeningHalfWidth - 0.05f);
            var blockers = Physics.OverlapBox(center, extents, Quaternion.identity, Physics.AllLayers, QueryTriggerInteraction.Ignore)
                .Where(c => c.transform.IsChildOf(house))
                .Select(c => c.name)
                .ToArray();
            Assert.IsEmpty(blockers, $"the garage opening is blocked by {string.Join(", ", blockers)}");
        }

        [UnityTest]
        public IEnumerator EachFloorToCeilingWindowStandsAtItsBoundsWithItsStopAndARayThroughItReachesTheSky()
        {
            yield return _player.Load(Scene, false);
            foreach (var (name, x) in Windows())
            {
                var window = Find($"{ShellPath}/{name}");
                var glass = window.transform.Find("Glass");
                Assert.IsNotNull(glass, $"{name} has no Glass");
                var bounds = glass.GetComponent<Renderer>().bounds;
                Assert.AreEqual(x - WindowHalfWidth, bounds.min.x, Tolerance, $"{name}'s west edge: {bounds}");
                Assert.AreEqual(x + WindowHalfWidth, bounds.max.x, Tolerance, $"{name}'s east edge: {bounds}");
                Assert.AreEqual(WindowSill, bounds.min.y, Tolerance, $"{name}'s sill: {bounds}");
                Assert.AreEqual(WindowHead, bounds.max.y, Tolerance, $"{name}'s head: {bounds}");
                Assert.Greater(bounds.min.y, BaseboardTop, $"{name} reaches into the baseboard: {bounds}");
                Assert.Less(bounds.max.y, CrownBottom, $"{name} reaches into the crown: {bounds}");
                Assert.AreEqual(WindowZ, bounds.center.z, Tolerance, $"{name}'s plane: {bounds}");
                HouseWindowStops.AssertStop(window, bounds);

                // From the window's middle height, south and slightly up through the pane, out past the house.
                var origin = new Vector3(x, (WindowSill + WindowHead) / 2f, WindowRayStartZ);
                var direction = new Vector3(0f, 0.25f, -1f).normalized;
                var hits = Physics.RaycastAll(origin, direction, RayLength, Physics.AllLayers, QueryTriggerInteraction.Ignore)
                    .Where(h => h.collider.GetComponent<CharacterController>() == null && h.collider.name != "Opening");
                foreach (var hit in hits)
                {
                    Assert.Less(hit.point.z, OutsideZ, $"the ray through {name} hit {hit.collider.name} at {hit.point}");
                }
            }
        }

        [UnityTest]
        public IEnumerator EveryFurniturePieceStandsInTheKitchenWithOneColliderOnItsRoot()
        {
            yield return _player.Load(Scene, false);
            foreach (var (name, kind) in FurniturePieces())
            {
                var piece = Find($"{FurniturePath}/{name}");
                var authoring = piece.GetComponent<FurnitureAuthoring>();
                Assert.IsNotNull(authoring, $"{name} has no FurnitureAuthoring");
                Assert.AreEqual(kind, authoring.Kind, name);
                Assert.AreEqual(name, authoring.Label, name);
                Assert.IsTrue(piece.isStatic, $"{name} is not static");

                var colliders = piece.GetComponentsInChildren<Collider>(true);
                Assert.AreEqual(1, colliders.Length, $"{name} has {colliders.Length} colliders");
                Assert.IsInstanceOf<BoxCollider>(colliders[0], name);
                Assert.AreSame(piece, colliders[0].gameObject, $"{name}'s collider is not on its root");
                Assert.AreEqual(EnvironmentLayer, piece.layer, name);
                Assert.IsFalse(colliders[0].isTrigger, name);
                AssertInsideRoom(colliders[0].bounds, name);

                // Nothing in the kitchen reaches into the crown's band (rule 3.9.3) but the floor-to-ceiling wine cellar, checked on its own.
                foreach (var renderer in piece.GetComponentsInChildren<Renderer>().Where(_ => name != CellarName))
                {
                    Assert.LessOrEqual(renderer.bounds.max.y, UpperTop + Tolerance, $"{name}/{renderer.name} reaches into the crown: {renderer.bounds}");
                }
            }
        }

        [UnityTest]
        public IEnumerator EveryDressingPieceStandsInTheKitchenWithoutColliders()
        {
            yield return _player.Load(Scene, false);
            foreach (var (name, kind) in DecorPieces())
            {
                var piece = Find($"{FurniturePath}/{name}");
                var authoring = piece.GetComponent<DecorAuthoring>();
                Assert.IsNotNull(authoring, $"{name} has no DecorAuthoring");
                Assert.AreEqual(kind, authoring.Kind, name);
                Assert.AreEqual(Room, authoring.RoomId, name);
                var colliders = piece.GetComponentsInChildren<Collider>(true);
                Assert.AreEqual(0, colliders.Length, $"{name} holds colliders: {string.Join(", ", colliders.Select(c => c.name))}");
                AssertInsideRoom(RendererBounds(piece), name);
            }

            var root = Find(FurniturePath);
            Assert.AreEqual(FurniturePieces().Length + DecorPieces().Length, root.transform.childCount, "KitchenFurniture holds pieces rule 3.18.4 does not list");
            Assert.IsNull(GameObject.Find($"{FurniturePath}/PendantWest"), "the old west pendant is still built");
            Assert.IsNull(GameObject.Find($"{FurniturePath}/PendantEast"), "the old east pendant is still built");
        }

        [UnityTest]
        public IEnumerator TheCabinetRunAndTheAppliancesHoldTheirGrandSizes()
        {
            yield return _player.Load(Scene, false);
            foreach (var name in BasePieces())
            {
                var bounds = ColliderBounds(name);
                Assert.AreEqual(0f, bounds.min.y, Tolerance, $"{name} stands on the floor: {bounds}");
                Assert.AreEqual(BaseHeight, bounds.max.y, Tolerance, $"{name}'s counter height: {bounds}");
                Assert.AreEqual(North, bounds.max.z, Tolerance, $"{name}'s back against the north wall: {bounds}");
                Assert.AreEqual(North - BaseReach, bounds.min.z, Tolerance, $"{name}'s front with the counter overhang: {bounds}");
            }

            Assert.AreEqual(RangeWidth, ColliderBounds("Range").size.x, SizeTolerance, "the range's width");
            Assert.AreEqual(DishwasherWidth, ColliderBounds("Dishwasher").size.x, SizeTolerance, "the dishwasher's width");
            Assert.AreEqual(SinkWidth, ColliderBounds("Sink").size.x, SizeTolerance, "the sink's width");
            AssertSize(new Vector3(FridgeWidth, TallHeight, FridgeDepth), ColliderBounds("Fridge"), "Fridge");
            Assert.AreEqual(North, ColliderBounds("Fridge").max.z, Tolerance, "the fridge's back against the north wall");
            foreach (var name in new[] { "TallCabinet", "WallOvens" })
            {
                AssertSize(new Vector3(TallWidth, TallHeight, BaseDepth), ColliderBounds(name), name);
            }

            Assert.AreEqual(RunWest, ColliderBounds("TallCabinet").min.x, Tolerance, "the run's west end");
            Assert.AreEqual(RunEast, ColliderBounds("BaseCabinetEast").max.x, Tolerance, "the run's east end");

            foreach (var name in new[] { "UpperCabinetWest", "UpperCabinetEast" })
            {
                var bounds = ColliderBounds(name);
                Assert.AreEqual(UpperBottom, bounds.min.y, Tolerance, $"{name}'s bottom: {bounds}");
                Assert.AreEqual(UpperTop, bounds.max.y, Tolerance, $"{name}'s top: {bounds}");
                Assert.AreEqual(UpperDepth, bounds.size.z, SizeTolerance, $"{name}'s depth: {bounds}");
                Assert.AreEqual(North, bounds.max.z, Tolerance, $"{name} hangs on the north wall: {bounds}");
                var glass = Find($"{FurniturePath}/{name}").GetComponentsInChildren<Renderer>().Where(r => r.sharedMaterial.name == "Glass").ToArray();
                Assert.IsNotEmpty(glass, $"{name} has no glass fronts");
                foreach (var pane in glass)
                {
                    Assert.GreaterOrEqual(pane.bounds.min.y, TierSplit - Tolerance, $"{name}/{pane.name} is below the glass tier");
                }
            }

            // The range: six burners and a griddle under a canopy hood 1.6 m wide reaching the uppers' top.
            for (var i = 1; i <= 6; i++)
            {
                PartBounds("Range", $"Burner{i}");
            }

            PartBounds("Range", "Griddle");
            Assert.AreEqual(HoodWidth, PartBounds("Range", "HoodMantle").size.x, SizeTolerance, "the hood's width");
            Assert.AreEqual(UpperTop, PartBounds("Range", "HoodChimney").max.y, Tolerance, "the hood's top");
            Assert.AreEqual(IslandX, ColliderBounds("Range").center.x, Tolerance, "the range centers on the island");

            // The island: 16 by 5 ft at its spot, with its seating overhang on the south and a waterfall at each end.
            var island = ColliderBounds("Island");
            AssertSize(new Vector3(IslandLength, BaseHeight, IslandDepth), island, "Island");
            Assert.AreEqual(IslandX, island.center.x, Tolerance, "the island's x");
            Assert.AreEqual(IslandZ, island.center.z, Tolerance, "the island's z");
            Assert.AreEqual(island.min.z + IslandOverhang, PartBounds("Island", "Body").min.z, Tolerance, "the island's south overhang");
            foreach (var end in new[] { "WaterfallWest", "WaterfallEast" })
            {
                Assert.AreEqual(0f, PartBounds("Island", end).min.y, Tolerance, $"the island's {end} reaches the floor");
            }
        }

        [UnityTest]
        public IEnumerator SixStoolsLineTheIslandsSouthSideClearOfIt()
        {
            yield return _player.Load(Scene, false);
            var island = ColliderBounds("Island");
            var lastX = float.MinValue;
            for (var i = 1; i <= StoolCount; i++)
            {
                var name = $"IslandStool{i}";
                var bounds = ColliderBounds(name);
                Assert.LessOrEqual(bounds.max.z, island.min.z + Tolerance, $"{name} stands in the island: {bounds}");
                Assert.Greater(bounds.max.z, island.min.z - 0.1f, $"{name} stands too far from the island: {bounds}");
                Assert.GreaterOrEqual(bounds.min.x, island.min.x, $"{name} is past the island's west end: {bounds}");
                Assert.LessOrEqual(bounds.max.x, island.max.x, $"{name} is past the island's east end: {bounds}");
                Assert.Greater(bounds.center.x, lastX, $"{name} is out of order");
                lastX = bounds.center.x;
            }
        }

        [UnityTest]
        public IEnumerator TheTableStandsInTheSouthEastCornerAndItsChairsKeepTheDoorPathClear()
        {
            yield return _player.Load(Scene, false);
            var table = Find($"{FurniturePath}/KitchenTable");
            Assert.AreEqual(TableX, table.transform.position.x, Tolerance, "the table's x");
            Assert.AreEqual(TableZ, table.transform.position.z, Tolerance, "the table's z");
            var top = table.GetComponent<BoxCollider>().bounds;
            Assert.AreEqual(TableDiameter, top.size.x, SizeTolerance, "the table's diameter");
            Assert.AreEqual(TableHeight, top.max.y, Tolerance, "the table's height");
            Assert.Less(top.max.z, DoorPathSouth, $"the table reaches the kitchen door's path: {top}");
            for (var i = 1; i <= 6; i++)
            {
                var name = $"KitchenChair{i}";
                var bounds = ColliderBounds(name);
                Assert.Less(bounds.max.z, DoorPathSouth, $"{name} reaches the kitchen door's path: {bounds}");
                AssertInsideRoom(bounds, name);
            }
        }

        [UnityTest]
        public IEnumerator TheRangeShowsNoLight()
        {
            yield return _player.Load(Scene, false);
            var range = Find($"{FurniturePath}/Range");
            var top = range.GetComponent<BoxCollider>().bounds;
            foreach (var name in new[] { "Range", "Pot", "Pan" })
            {
                var piece = Find($"{FurniturePath}/{name}");
                Assert.IsEmpty(piece.GetComponentsInChildren<Light>(true), $"{name} holds a light");
                foreach (var renderer in piece.GetComponentsInChildren<Renderer>(true))
                {
                    var material = renderer.sharedMaterial;
                    Assert.IsFalse(material.IsKeywordEnabled("_EMISSION"), $"{name}/{renderer.name} glows in {material.name}");
                }
            }

            // The pot and the pan sit cold on the grates, inside the range's footprint.
            foreach (var name in new[] { "Pot", "Pan" })
            {
                var body = Find($"{FurniturePath}/{name}").transform.Find("Body");
                Assert.IsNotNull(body, $"{name} has no Body");
                var bounds = body.GetComponent<Renderer>().bounds;
                Assert.GreaterOrEqual(bounds.min.x, top.min.x, $"{name} hangs off the range's west side: {bounds}");
                Assert.LessOrEqual(bounds.max.x, top.max.x, $"{name} hangs off the range's east side: {bounds}");
                Assert.GreaterOrEqual(bounds.min.z, top.min.z, $"{name} hangs off the range's front: {bounds}");
                Assert.LessOrEqual(bounds.max.z, top.max.z, $"{name} hangs off the range's back: {bounds}");
                Assert.GreaterOrEqual(bounds.min.y, top.max.y - Tolerance, $"{name} sinks into the range: {bounds}");
            }
        }

        [UnityTest]
        public IEnumerator TheChandelierHangsOverTheIslandWithThreeWarmLightsAndShadowlessCrystals()
        {
            yield return _player.Load(Scene, false);
            var chandelier = Find($"{FurniturePath}/{ChandelierName}");
            var bounds = RendererBounds(chandelier);
            Assert.AreEqual(ChandelierBottom, bounds.min.y, SizeTolerance, $"the chandelier's bottom: {bounds}");
            Assert.AreEqual(Height, bounds.max.y, SizeTolerance, $"the chandelier's rods reach the ceiling: {bounds}");
            Assert.AreEqual(ChandelierLength, bounds.size.x, SizeTolerance, $"the chandelier's length: {bounds}");
            Assert.AreEqual(ChandelierWidth, bounds.size.z, SizeTolerance, $"the chandelier's width: {bounds}");
            Assert.AreEqual(IslandX, bounds.center.x, Tolerance, "the chandelier centers on the island's x");
            Assert.AreEqual(IslandZ, bounds.center.z, Tolerance, "the chandelier centers on the island's z");

            var lights = chandelier.GetComponentsInChildren<Light>(true);
            Assert.AreEqual(ChandelierLights, lights.Length, "the chandelier's lights");
            foreach (var light in lights)
            {
                Assert.AreEqual(LightType.Point, light.type, light.name);
                Assert.AreEqual(ChandelierLightRange, light.range, Tolerance, "the chandelier light's range");
                Assert.AreEqual(ChandelierLightIntensity, light.intensity, Tolerance, "the chandelier light's intensity");
                Assert.AreEqual(LightShadows.None, light.shadows, "the chandelier light's shadows");
                Assert.IsTrue(bounds.Contains(light.transform.position), $"a chandelier light stands outside its frame at {light.transform.position}");
            }

            var crystals = chandelier.GetComponentsInChildren<Renderer>().Where(r => r.name.StartsWith("Crystal")).ToArray();
            Assert.IsNotEmpty(crystals, "the chandelier has no crystal drops");
            Assert.AreEqual(CrystalRows, crystals.Select(c => Mathf.Round(c.bounds.center.z * 100f)).Distinct().Count(), "the rows of crystal drops");
            foreach (var drop in chandelier.GetComponentsInChildren<Renderer>().Where(r => r.name.StartsWith("Crystal") || r.name.StartsWith("Strand")))
            {
                Assert.AreEqual(ShadowCastingMode.Off, drop.shadowCastingMode, $"{drop.name} casts a shadow");
                Assert.GreaterOrEqual(drop.bounds.min.y, ChandelierBottom, $"{drop.name} hangs below the frame");
            }
        }

        [UnityTest]
        public IEnumerator AtLeastFourPicturesHangOnTheKitchensBareWalls()
        {
            yield return _player.Load(Scene, false);
            var pictures = Find(FurniturePath).GetComponentsInChildren<DecorAuthoring>()
                .Where(d => d.Kind == DecorKind.PICTURE && d.RoomId == Room)
                .ToArray();
            Assert.GreaterOrEqual(pictures.Length, LeastPictures, "the kitchen's pictures");

            var windows = Windows().Select(w => Find($"{ShellPath}/{w.Name}/Glass").GetComponent<Renderer>().bounds).ToArray();
            var furniture = FurniturePieces().Select(p => (p.Name, Bounds: ColliderBounds(p.Name))).ToArray();
            var doors = new[]
            {
                ("DoorGarage", new Bounds(new Vector3(West, Height / 2f, GarageZ), new Vector3(1f, 2f * Height, 2f * (DoorCasingHalfWidth + PictureClearance)))),
                ("KitchenDoor", new Bounds(new Vector3(East, Height / 2f, KitchenDoorZ), new Vector3(1f, 2f * Height, 2f * (DoorCasingHalfWidth + PictureClearance)))),
            };

            foreach (var picture in pictures)
            {
                var name = picture.name;
                Assert.IsTrue(name.StartsWith("KitchenPicture"), $"{name} is not named KitchenPicture<n>");
                var bounds = RendererBounds(picture.gameObject);
                Assert.AreEqual(PictureCenterY, bounds.center.y, SizeTolerance, $"{name}'s height: {bounds}");
                Assert.Greater(bounds.min.y, BaseboardTop, $"{name} reaches into the baseboard: {bounds}");
                Assert.Less(bounds.max.y, CrownBottom, $"{name} reaches into the crown: {bounds}");
                var onWall = Mathf.Abs(bounds.min.x - West) < SizeTolerance || Mathf.Abs(bounds.max.x - East) < SizeTolerance
                    || Mathf.Abs(bounds.min.z - South) < SizeTolerance || Mathf.Abs(bounds.max.z - North) < SizeTolerance;
                Assert.IsTrue(onWall, $"{name} does not hang on a wall face: {bounds}");

                foreach (var window in windows)
                {
                    var clear = window;
                    clear.Expand(new Vector3(2f * PictureClearance, 0f, 2f * PictureClearance));
                    Assert.IsFalse(clear.Intersects(bounds), $"{name} is within {PictureClearance} m of a window: {bounds}");
                }

                foreach (var (pieceName, pieceBounds) in furniture)
                {
                    Assert.IsFalse(pieceBounds.Intersects(bounds), $"{name} overlaps {pieceName}: {bounds}");
                }

                foreach (var (doorName, door) in doors)
                {
                    Assert.IsFalse(door.Intersects(bounds), $"{name} is within {PictureClearance} m of {doorName}'s casing: {bounds}");
                }
            }
        }

        [UnityTest]
        public IEnumerator TheSixChairsFaceTheTable()
        {
            yield return _player.Load(Scene, false);
            var table = Find($"{FurniturePath}/KitchenTable").GetComponent<Collider>();
            for (var i = 1; i <= 6; i++)
            {
                var name = $"KitchenChair{i}";
                var chair = Find($"{FurniturePath}/{name}").transform;

                // A chair's front faces its local -z, away from its back (docs/specs/14-furniture.md).
                var front = -chair.forward;
                var toTable = table.bounds.center - chair.position;
                toTable.y = 0f;
                Assert.Greater(Vector3.Dot(front, toTable.normalized), 0.999f, $"{name} faces {front}, not the table's center");

                // The chair's own collider holds the origin, so the ray ignores it and meets the table first.
                var origin = new Vector3(chair.position.x, TopRayHeight, chair.position.z);
                Assert.IsTrue(Physics.Raycast(origin, front, out var hit, 2f, 1 << EnvironmentLayer, QueryTriggerInteraction.Ignore), $"a ray along {name}'s front meets nothing");
                Assert.AreSame(table, hit.collider, $"a ray along {name}'s front meets {hit.collider.name}, not the table");
            }
        }

        [UnityTest]
        public IEnumerator TheWineCellarFillsTheNorthEastCornerClearOfTheCabinetsTheIslandAndTheDoorway()
        {
            yield return _player.Load(Scene, false);
            var cellar = ColliderBounds(CellarName);
            AssertInsideRoom(cellar, CellarName);
            Assert.AreEqual(North, cellar.max.z, Tolerance, $"the cellar does not touch the north wall: {cellar}");
            Assert.AreEqual(East, cellar.max.x, Tolerance, $"the cellar does not touch the east wall: {cellar}");
            Assert.AreEqual(CellarWest, cellar.min.x, Tolerance, $"the cellar's west front: {cellar}");
            Assert.AreEqual(CellarSouth, cellar.min.z, Tolerance, $"the cellar's south front: {cellar}");
            Assert.AreEqual(0f, cellar.min.y, Tolerance, $"the cellar stands on the floor: {cellar}");
            Assert.AreEqual(Height, cellar.max.y, Tolerance, $"the cellar reaches the ceiling: {cellar}");
            Assert.Greater(cellar.min.x, RunEast, $"the cellar reaches the cabinet run: {cellar}");
            foreach (var (name, _) in FurniturePieces().Where(p => p.Name != CellarName))
            {
                Assert.IsFalse(cellar.Intersects(ColliderBounds(name)), $"the cellar overlaps {name}: {cellar}");
            }

            // The 1.2 m in front of the kitchen door's opening and casing stays clear.
            var doorway = new Bounds(
                new Vector3(East - (DoorClearance / 2f), OpeningHeight / 2f, KitchenDoorZ),
                new Vector3(DoorClearance, OpeningHeight, 2f * DoorCasingHalfWidth));
            Assert.IsFalse(cellar.Intersects(doorway), $"the cellar reaches the kitchen door's clearance: {cellar}");

            // Glass in a black frame on its open sides, dark-wood racks, bottles of three glasses, and no collider but the root's.
            var piece = Find($"{FurniturePath}/{CellarName}");
            var renderers = piece.GetComponentsInChildren<Renderer>();
            Assert.Less(renderers.Length, CellarRendererLimit, "the cellar's renderers");
            var materials = renderers.Select(r => r.sharedMaterial.name).Distinct().ToArray();
            foreach (var material in new[] { "Glass", "Soot", "DarkWood", "Steel", "BottleGreen", "BottleAmber", "BottleRed" })
            {
                Assert.Contains(material, materials, $"the cellar has no {material} part");
            }

            foreach (var pane in renderers.Where(r => r.sharedMaterial.name == "Glass"))
            {
                Assert.AreEqual(ShadowCastingMode.Off, pane.shadowCastingMode, $"{pane.name} casts a shadow");
            }

            foreach (var bottles in renderers.Where(r => r.sharedMaterial.name.StartsWith("Bottle")))
            {
                Assert.IsTrue(cellar.Contains(bottles.bounds.min) && cellar.Contains(bottles.bounds.max), $"{bottles.name} stands outside the cellar: {bottles.bounds}");
                Assert.Greater(bottles.GetComponent<MeshFilter>().sharedMesh.vertexCount, 0, $"{bottles.name} holds no bottles");
            }

            Assert.AreEqual(1, piece.GetComponentsInChildren<Collider>(true).Length, "the cellar's colliders");

            // Only the glass front reaches the ceiling; the racks and bottles top out under the crown on the walls behind them.
            foreach (var renderer in renderers.Where(r => !r.name.StartsWith("Front")))
            {
                Assert.LessOrEqual(renderer.bounds.max.y, CrownBottom + Tolerance, $"{renderer.name} reaches into the crown: {renderer.bounds}");
            }

            // No downlight or picture ends up inside it.
            foreach (Transform fixture in Find(LightsPath).transform)
            {
                var spot = fixture.position;
                Assert.IsFalse(spot.x > cellar.min.x && spot.z > cellar.min.z, $"{fixture.name} hangs inside the wine cellar at {spot}");
            }

            foreach (var picture in Find(FurniturePath).GetComponentsInChildren<DecorAuthoring>().Where(d => d.Kind == DecorKind.PICTURE))
            {
                Assert.IsFalse(cellar.Intersects(RendererBounds(picture.gameObject)), $"{picture.name} hangs inside the wine cellar");
            }
        }

        [UnityTest]
        public IEnumerator WalkingNorthIntoTheWineCellarsGlassStopsThePlayer()
        {
            yield return _player.Load(Scene, false);
            var start = new Vector3(-14.6f, 0f, -5.6f);
            yield return _player.Settle(start);
            _player.Look.LookAt(new Vector3(start.x, 1.5f, North));
            yield return null;
            Press(_keyboard.wKey);
            yield return PlayerTestSupport.Hold(WalkSeconds, _ => { });
            Release(_keyboard.wKey);
            yield return PlayerTestSupport.Hold(0.3f, _ => { });

            var position = _player.Motor.transform.position;
            var radius = _player.Motor.GetComponent<CharacterController>().radius;
            Assert.Less(position.z, CellarSouth - (radius * 0.9f), $"the player walked into the wine cellar's glass: {position}");
            Assert.Greater(position.z, CellarSouth - radius - 0.1f, $"the player did not reach the wine cellar: {position}");
        }

        [UnityTest]
        public IEnumerator TheDownlightsStandInsideTheRoomPointingDown()
        {
            yield return _player.Load(Scene, false);
            var group = Find(LightsPath).transform;
            Assert.AreEqual(DownlightCount, group.childCount, "the kitchen's downlights");
            foreach (Transform fixture in group)
            {
                var position = fixture.position;
                Assert.GreaterOrEqual(position.x, West + WallClearance, $"{fixture.name} is near the west wall at {position}");
                Assert.LessOrEqual(position.x, East - WallClearance, $"{fixture.name} is near the east wall at {position}");
                Assert.GreaterOrEqual(position.z, South + WallClearance, $"{fixture.name} is near the south wall at {position}");
                Assert.LessOrEqual(position.z, North - WallClearance, $"{fixture.name} is near the north wall at {position}");
                Assert.AreEqual(DownlightY, position.y, Tolerance, $"{fixture.name}'s height");
                var light = fixture.GetComponentInChildren<Light>();
                Assert.IsNotNull(light, $"{fixture.name} has no Light");
                Assert.AreEqual(LightType.Spot, light.type, fixture.name);
                Assert.Less(Vector3.Angle(Vector3.down, light.transform.forward), 0.1f, $"{fixture.name} does not point straight down");
                Assert.AreEqual(LightShadows.None, light.shadows, $"{fixture.name} shadows");
            }
        }
    }
}
