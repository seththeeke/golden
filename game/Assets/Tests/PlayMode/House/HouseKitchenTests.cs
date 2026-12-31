using System.Collections;
using System.Linq;
using Golden.Runtime.Architecture;
using Golden.Runtime.Furniture;
using Golden.Runtime.Tests.Player;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.TestTools;

namespace Golden.Runtime.Tests.House
{
    /// <summary>docs/specs/23-house-graybox.md section 8 and leg HOUSE-11: the kitchen of rule 3.18.</summary>
    public sealed class HouseKitchenTests : InputTestFixture
    {
        private const string Scene = "House";
        private const string Room = "house-kitchen";
        private const string ShellPath = "/House/Kitchen";
        private const string FurniturePath = "/KitchenFurniture";
        private const string LightsPath = "/Lighting/Kitchen";
        private const int EnvironmentLayer = 6;
        private const float Tolerance = 0.002f;
        private const float RayLength = 100f;

        // Rule 3.18.1: the interior bounds and the ceiling.
        private const float West = -30.48f;
        private const float East = -10.868f;
        private const float South = -9.144f;
        private const float North = -0.6096f;
        private const float Height = 3.6576f;

        // Rule 3.18.2: the windows, 8 ft wide from 3.5 to 8.5 ft, in the south wall's center plane.
        private const float WindowHalfWidth = 1.2192f;
        private const float WindowSill = 1.0668f;
        private const float WindowHead = 2.5908f;
        private const float WindowZ = -9.244f;

        /// <summary>Where a ray south from the kitchen counts as outside: past the south wall's outer face at z -9.344.</summary>
        private const float OutsideZ = -9.4f;

        /// <summary>Where each window ray starts, south of the table's chairs and the island's stools.</summary>
        private const float WindowRayStartZ = -8.5f;

        /// <summary>Rule 3.18.5: the downlights' height and their least distance from every wall.</summary>
        private const float DownlightY = 3.6376f;
        private const float WallClearance = 0.6f;
        private const int DownlightCount = 20;

        /// <summary>The height of the rays from each chair toward the table: inside the table's 0.04 m top, which spans y 0.72 to 0.76.</summary>
        private const float TopRayHeight = 0.74f;

        /// <summary>A point in the room's open middle, above every piece but under the ceiling, east of the island and south of the cabinet run.</summary>
        private static Vector3 Middle => new Vector3(-20.0f, 3.0f, -4.0f);

        private PlayerTestSupport _player = new PlayerTestSupport();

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
            ("KitchenTable", FurnitureKind.ROUND_TABLE),
            ("KitchenChair1", FurnitureKind.DINING_CHAIR),
            ("KitchenChair2", FurnitureKind.DINING_CHAIR),
            ("KitchenChair3", FurnitureKind.DINING_CHAIR),
            ("KitchenChair4", FurnitureKind.DINING_CHAIR),
            ("KitchenChair5", FurnitureKind.DINING_CHAIR),
            ("KitchenChair6", FurnitureKind.DINING_CHAIR),
        };

        /// <summary>Rules 3.18.4.5 and 3.18.4.6: the collider-less dressing pieces.</summary>
        private static (string Name, DecorKind Kind)[] DecorPieces() => new[]
        {
            ("Pot", DecorKind.DISHWARE),
            ("Pan", DecorKind.DISHWARE),
            ("CoffeeMaker", DecorKind.COFFEE_MAKER),
            ("CanisterSet", DecorKind.CANISTER_SET),
            ("FruitBowl", DecorKind.FRUIT_BOWL),
            ("KitchenRunner", DecorKind.CARPET),
            ("PendantWest", DecorKind.PENDANT),
            ("PendantEast", DecorKind.PENDANT),
        };

        public override void Setup()
        {
            base.Setup();
            InputSystem.AddDevice<Keyboard>();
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
        public IEnumerator TheGarageDoorIsAFixedLeafInTheWestWall()
        {
            yield return _player.Load(Scene, false);
            var door = Find($"{ShellPath}/DoorGarage");
            var leaf = door.transform.Find("Leaf");
            Assert.IsNotNull(leaf, "DoorGarage has no Leaf");
            Assert.IsNotNull(leaf.GetComponent<Collider>(), "the garage door's leaf has no collider");
            Assert.AreEqual(-6.0f, door.transform.position.z, Tolerance, "the garage door's center");
            var hit = Nearest(new Vector3(West + 2f, 1.2f, -6.0f), Vector3.left);
            Assert.AreSame(leaf.GetComponent<Collider>(), hit.collider, $"a ray west at the garage door meets {hit.collider.name}");
        }

        [UnityTest]
        public IEnumerator EachWindowStandsAtItsBoundsAndARayThroughItReachesTheSky()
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
                Assert.AreEqual(WindowZ, bounds.center.z, Tolerance, $"{name}'s plane: {bounds}");
                HouseWindowStops.AssertStop(window, bounds);

                // From the room's middle height, south and slightly up through the pane, out past the house.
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
        }

        [UnityTest]
        public IEnumerator TheRangeAndThePendantsShowNoLight()
        {
            yield return _player.Load(Scene, false);
            var range = Find($"{FurniturePath}/Range");
            var top = range.GetComponent<BoxCollider>().bounds;
            foreach (var name in new[] { "Range", "Pot", "Pan", "PendantWest", "PendantEast" })
            {
                var piece = Find($"{FurniturePath}/{name}");
                Assert.IsEmpty(piece.GetComponentsInChildren<Light>(true), $"{name} holds a light");
                foreach (var renderer in piece.GetComponentsInChildren<Renderer>(true))
                {
                    var material = renderer.sharedMaterial;
                    Assert.IsFalse(material.IsKeywordEnabled("_EMISSION"), $"{name}/{renderer.name} glows in {material.name}");
                }
            }

            // The pot and the pan sit cold on the cooktop, inside the range's footprint.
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
