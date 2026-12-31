using System.Collections;
using System.Linq;
using Golden.Runtime.Architecture;
using Golden.Runtime.Tests.Player;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.Rendering;
using UnityEngine.TestTools;

namespace Golden.Runtime.Tests.House
{
    /// <summary>docs/specs/23-house-graybox.md section 8 and legs HOUSE-18 and HOUSE-19: the garage of rules 3.23 and 3.24.</summary>
    public sealed class HouseGarageTests : InputTestFixture
    {
        private const string Scene = "House";
        private const string Room = "house-garage";
        private const string ShellPath = "/House/Garage";
        private const string FurniturePath = "/GarageFurniture";
        private const string LightsPath = "/Lighting/Garage";
        private const int EnvironmentLayer = 6;
        private const float Tolerance = 0.002f;
        private const float SizeTolerance = 0.01f;
        private const float RayLength = 100f;

        // Rule 3.23.2: the interior bounds and the 12 ft ceiling.
        private const float West = -43.0f;
        private const float East = -30.68f;
        private const float South = -9.144f;
        private const float North = 2.5f;
        private const float Height = 3.6576f;
        private const float WallThickness = 0.2f;

        // Rule 3.9.3 in a 12 ft room: the baseboard's top and the crown's bottom, the bands nothing on a wall may enter.
        private const float BaseboardTop = 0.1334f;
        private const float CrownBottom = 3.5576f;

        // Rule 3.24.1: the closed sectional garage door, 18 by 8 ft, centered at x -36.84 in the south wall, four rows of sections.
        private const float DoorX = -36.84f;
        private const float DoorHalfWidth = 2.7432f;
        private const float DoorHeight = 2.4384f;
        private const float TopRowBottom = 1.8288f;
        private const int LeastLites = 4;

        // Rule 3.23.5: the openings of the working doors to the kitchen and the garden, 3 by 8 ft with casings on both faces.
        private const float KitchenDoorZ = -6.0f;
        private const float GardenDoorX = -39.0f;
        private const float OpeningHalfWidth = 0.4572f;
        private const float OpeningHeight = 2.4384f;
        private const float CasingWidth = 0.08f;
        private const float CasingDepth = 0.02f;
        private const float CasingHalfWidth = OpeningHalfWidth + CasingWidth;

        /// <summary>The clear depth every door keeps in front of it on both sides.</summary>
        private const float DoorClearance = 1.2f;

        // Rule 3.24.2: the sports car's full size, 4.5 by 2.0 by 1.15 m.
        private const float CarLength = 4.5f;
        private const float CarWidth = 2.0f;
        private const float CarHeight = 1.15f;

        /// <summary>Rule 3.18.5: the downlights' height and their least distance from every wall.</summary>
        private const float DownlightY = 3.6376f;
        private const float WallClearance = 0.6f;
        private const int DownlightCount = 15;

        /// <summary>A point under the ceiling clear of every piece, the car, the door's hardware and the garden opening.</summary>
        private static Vector3 Middle => new Vector3(-33.5f, 3.0f, 0.0f);

        private PlayerTestSupport _player = new PlayerTestSupport();

        /// <summary>Rule 3.24.2: every piece a player could walk into, each with one collider on its root.</summary>
        private static string[] SolidPieces() => new[]
        {
            "SportsCar",
            "Shelving1", "Shelving2", "Shelving3", "Shelving4", "Shelving5",
            "Cabinet1", "Cabinet2", "Cabinet3", "Cabinet4",
            "StorageBins1", "StorageBins2", "StorageBins3", "StorageBins4",
            "Workbench",
            "Bike1", "Bike2",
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

        /// <summary>The names of the colliders under the house's shell that overlap the box at <paramref name="center"/>.</summary>
        private static string[] ShellBlockers(Vector3 center, Vector3 extents)
        {
            var house = Find("/House").transform;
            return Physics.OverlapBox(center, extents, Quaternion.identity, Physics.AllLayers, QueryTriggerInteraction.Ignore)
                .Where(c => c.transform.IsChildOf(house))
                .Select(c => c.name)
                .ToArray();
        }

        /// <summary>The names of the garage's pieces whose colliders overlap the box at <paramref name="center"/>.</summary>
        private static string[] PieceBlockers(Vector3 center, Vector3 extents)
        {
            var furniture = Find(FurniturePath).transform;
            return Physics.OverlapBox(center, extents, Quaternion.identity, Physics.AllLayers, QueryTriggerInteraction.Ignore)
                .Where(c => c.transform.IsChildOf(furniture))
                .Select(c => c.name)
                .ToArray();
        }

        [UnityTest]
        public IEnumerator RaysFromTheRoomMeetTheShellAtItsInteriorBounds()
        {
            yield return _player.Load(Scene, false);
            foreach (var part in new[] { "Floor", "Ceiling", "WallWest", "WallEast", "WallNorth1", "WallNorthHeader", "WallNorth2", "WallSouth1", "WallSouthHeader", "WallSouth2", "GarageDoor", "OpeningGarden" })
            {
                Find($"{ShellPath}/{part}");
            }

            Assert.AreEqual(West, Nearest(Middle, Vector3.left).point.x, Tolerance, "the west wall's face");
            Assert.AreEqual(East, Nearest(Middle, Vector3.right).point.x, Tolerance, "the east wall's face north of the kitchen");
            Assert.AreEqual(South, Nearest(Middle, Vector3.back).point.z, Tolerance, "the south wall's face above the garage door");
            Assert.AreEqual(North, Nearest(Middle, Vector3.forward).point.z, Tolerance, "the north wall's face");
            Assert.AreEqual(Height, Nearest(Middle, Vector3.up).point.y, Tolerance, "the ceiling");
            Assert.AreEqual(0f, Nearest(Middle, Vector3.down).point.y, Tolerance, "the floor");

            // Beside the kitchen, the garage's east side is the kitchen's west wall.
            Assert.AreEqual(East, Nearest(new Vector3(-33.0f, 3.0f, -3.0f), Vector3.right).point.x, Tolerance, "the kitchen's west wall face");
            Assert.AreEqual("Concrete", Find($"{ShellPath}/Floor").GetComponent<Renderer>().sharedMaterial.name, "the garage floor's material");
        }

        [UnityTest]
        public IEnumerator TheGarageDoorIsClosedAndSolidWithAGlazedTopRow()
        {
            yield return _player.Load(Scene, false);
            var door = Find($"{ShellPath}/GarageDoor");
            var colliders = door.GetComponentsInChildren<Collider>();
            Assert.AreEqual(1, colliders.Length, $"the garage door holds {colliders.Length} colliders");
            var stop = colliders[0];
            Assert.AreSame(door, stop.gameObject, "the garage door's collider is not on its root");
            Assert.IsFalse(stop.isTrigger, "the garage door's collider is a trigger");
            Assert.AreEqual(EnvironmentLayer, stop.gameObject.layer, "the garage door's layer");
            var bounds = stop.bounds;
            Assert.AreEqual(DoorX - DoorHalfWidth, bounds.min.x, Tolerance, $"the garage door's west edge: {bounds}");
            Assert.AreEqual(DoorX + DoorHalfWidth, bounds.max.x, Tolerance, $"the garage door's east edge: {bounds}");
            Assert.AreEqual(0f, bounds.min.y, Tolerance, $"the garage door's bottom: {bounds}");
            Assert.AreEqual(DoorHeight, bounds.max.y, Tolerance, $"the garage door's top: {bounds}");
            Assert.GreaterOrEqual(bounds.size.z, WallThickness - SizeTolerance, $"the garage door's depth: {bounds}");

            // Rays from inside and from the front yard meet the door at every height, the glazed row included.
            foreach (var x in new[] { DoorX - 2.2f, DoorX, DoorX + 2.2f })
            {
                foreach (var y in new[] { 0.4f, 1.2f, 2.1f })
                {
                    var inside = Nearest(new Vector3(x, y, South + 0.5f), Vector3.back);
                    Assert.AreSame(stop, inside.collider, $"a ray south at ({x}, {y}) meets {inside.collider.name}");
                    var outside = Nearest(new Vector3(x, y, South - 3.0f), Vector3.forward);
                    Assert.AreSame(stop, outside.collider, $"a ray north at ({x}, {y}) meets {outside.collider.name}");
                }
            }

            var glazed = door.transform.Find("GlazedRow");
            Assert.IsNotNull(glazed, "the garage door has no GlazedRow");
            var lites = glazed.GetComponentsInChildren<Renderer>().Where(r => r.name.StartsWith("Glass")).ToArray();
            Assert.GreaterOrEqual(lites.Length, LeastLites, "the glazed row's lites");
            foreach (var lite in lites)
            {
                Assert.AreEqual("Glass", lite.sharedMaterial.name, $"{lite.name}'s material");
                Assert.AreEqual(ShadowCastingMode.Off, lite.shadowCastingMode, $"{lite.name} casts a shadow");
                var b = lite.bounds;
                Assert.GreaterOrEqual(b.min.y, TopRowBottom - Tolerance, $"{lite.name} is below the top row: {b}");
                Assert.LessOrEqual(b.max.y, DoorHeight + Tolerance, $"{lite.name} is above the door: {b}");
                Assert.GreaterOrEqual(b.min.x, DoorX - DoorHalfWidth - Tolerance, $"{lite.name} is west of the door: {b}");
                Assert.LessOrEqual(b.max.x, DoorX + DoorHalfWidth + Tolerance, $"{lite.name} is east of the door: {b}");
            }

            // The lower rows hold no glass.
            var lower = door.GetComponentsInChildren<Renderer>()
                .Where(r => r.sharedMaterial.name == "Glass" && r.bounds.min.y < TopRowBottom - Tolerance)
                .Select(r => r.name)
                .ToArray();
            Assert.IsEmpty(lower, $"glass below the top row: {string.Join(", ", lower)}");
        }

        [UnityTest]
        public IEnumerator TheSportsCarIsFullSizeInsideTheGarageFacingTheDoor()
        {
            yield return _player.Load(Scene, false);
            var car = Find($"{FurniturePath}/SportsCar");
            var colliders = car.GetComponentsInChildren<Collider>();
            Assert.AreEqual(1, colliders.Length, $"the car holds {colliders.Length} colliders");
            Assert.AreSame(car, colliders[0].gameObject, "the car's collider is not on its root");
            var bounds = colliders[0].bounds;
            Assert.AreEqual(CarWidth, bounds.size.x, SizeTolerance, $"the car's width: {bounds}");
            Assert.AreEqual(CarHeight, bounds.size.y, SizeTolerance, $"the car's height: {bounds}");
            Assert.AreEqual(CarLength, bounds.size.z, SizeTolerance, $"the car's length: {bounds}");
            Assert.AreEqual(0f, bounds.min.y, Tolerance, $"the car does not stand on the floor: {bounds}");
            AssertInsideRoom(bounds, "SportsCar");
            Assert.Less(car.transform.forward.z, -0.99f, "the car does not face the garage door");
            Assert.GreaterOrEqual(bounds.min.z, South + DoorClearance, $"the car stands within 1.2 m of the garage door: {bounds}");
            Assert.Greater(bounds.min.x, DoorX - DoorHalfWidth, $"the car is not in front of the door: {bounds}");
            Assert.Less(bounds.max.x, DoorX + DoorHalfWidth, $"the car is not in front of the door: {bounds}");

            var parts = RendererBounds(car);
            parts.Expand(-2f * SizeTolerance);
            Assert.IsTrue(bounds.Contains(parts.min) && bounds.Contains(parts.max), $"the car's parts {parts} reach past its collider {bounds}");

            var renderers = car.GetComponentsInChildren<Renderer>();
            Assert.AreEqual(4, renderers.Count(r => r.name.StartsWith("Wheel")), "the car's wheels");
            Assert.AreEqual(4, renderers.Count(r => r.name.StartsWith("Rim")), "the car's rims");
            Assert.IsTrue(renderers.Any(r => r.name == "Splitter"), "the car has no splitter");
            Assert.IsTrue(renderers.Any(r => r.name == "Wing"), "the car has no wing");
            Assert.IsTrue(renderers.Any(r => r.name == "Canopy" && r.sharedMaterial.name == "Glass"), "the car has no glass canopy");
            foreach (var lights in new[] { "Headlight", "TailLight" })
            {
                var lamps = renderers.Where(r => r.name.StartsWith(lights)).ToArray();
                Assert.AreEqual(2, lamps.Length, $"the car's {lights}s");
                Assert.IsTrue(lamps.All(r => r.sharedMaterial.IsKeywordEnabled("_EMISSION")), $"the car's {lights}s do not glow");
            }
        }

        [UnityTest]
        public IEnumerator EveryPieceStandsInTheGarageAndEachSolidOneHasOneColliderOnItsRoot()
        {
            yield return _player.Load(Scene, false);
            var root = Find(FurniturePath);
            foreach (var decor in root.GetComponentsInChildren<DecorAuthoring>())
            {
                Assert.AreEqual(Room, decor.RoomId, $"{decor.name}'s room");
                AssertInsideRoom(RendererBounds(decor.gameObject), decor.name);
            }

            foreach (var name in SolidPieces())
            {
                var piece = Find($"{FurniturePath}/{name}");
                Assert.IsNotNull(piece.GetComponent<DecorAuthoring>(), $"{name} has no DecorAuthoring");
                var colliders = piece.GetComponentsInChildren<Collider>();
                Assert.AreEqual(1, colliders.Length, $"{name} holds {colliders.Length} colliders");
                Assert.AreSame(piece, colliders[0].gameObject, $"{name}'s collider is not on its root");
                Assert.AreEqual(EnvironmentLayer, piece.layer, $"{name}'s layer");
                AssertInsideRoom(colliders[0].bounds, name);
            }

            Assert.AreEqual(0, Find($"{FurniturePath}/Pegboard").GetComponentsInChildren<Collider>().Length, "the pegboard holds a collider");
        }

        [UnityTest]
        public IEnumerator TheStorageStandsAgainstTheWallsWithShelvesBinsAndTools()
        {
            yield return _player.Load(Scene, false);
            foreach (var name in new[] { "Shelving1", "Shelving2", "Shelving3", "Shelving4", "Cabinet1", "Cabinet2", "Cabinet3", "StorageBins1", "StorageBins2" })
            {
                var bounds = Find($"{FurniturePath}/{name}").GetComponent<Collider>().bounds;
                Assert.AreEqual(West, bounds.min.x, SizeTolerance, $"{name} does not stand on the west wall: {bounds}");
            }

            foreach (var name in new[] { "Shelving5", "Cabinet4", "Workbench", "StorageBins3", "StorageBins4" })
            {
                var bounds = Find($"{FurniturePath}/{name}").GetComponent<Collider>().bounds;
                Assert.AreEqual(East, bounds.max.x, SizeTolerance, $"{name} does not stand on the east wall: {bounds}");
            }

            for (var i = 1; i <= 5; i++)
            {
                var shelving = Find($"{FurniturePath}/Shelving{i}").GetComponentsInChildren<Renderer>();
                Assert.GreaterOrEqual(shelving.Count(r => r.name.StartsWith("Shelf")), 4, $"Shelving{i}'s shelves");
                Assert.GreaterOrEqual(shelving.Count(r => r.name.StartsWith("Bin") && !r.name.EndsWith("Lid")), 4, $"Shelving{i}'s bins");
            }

            var pegboard = Find($"{FurniturePath}/Pegboard");
            var board = RendererBounds(pegboard);
            Assert.Greater(board.min.y, BaseboardTop, $"the pegboard reaches into the baseboard: {board}");
            Assert.Less(board.max.y, CrownBottom, $"the pegboard reaches into the crown: {board}");
            Assert.AreEqual(East, board.max.x, SizeTolerance, $"the pegboard does not hang on the east wall: {board}");
            var bench = Find($"{FurniturePath}/Workbench").GetComponent<Collider>().bounds;
            Assert.GreaterOrEqual(board.min.z, bench.min.z - SizeTolerance, $"the pegboard is not over the workbench: {board}");
            Assert.LessOrEqual(board.max.z, bench.max.z + SizeTolerance, $"the pegboard is not over the workbench: {board}");
            Assert.GreaterOrEqual(pegboard.GetComponentsInChildren<Renderer>().Count(r => r.name != "Board"), 6, "the pegboard's tools");
        }

        [UnityTest]
        public IEnumerator TwoBikesHangOnTheNorthWallWithRingWheels()
        {
            yield return _player.Load(Scene, false);
            foreach (var name in new[] { "Bike1", "Bike2" })
            {
                var bike = Find($"{FurniturePath}/{name}");
                var bounds = bike.GetComponent<Collider>().bounds;
                Assert.AreEqual(North, bounds.max.z, SizeTolerance, $"{name} does not hang on the north wall: {bounds}");
                Assert.Greater(bounds.min.y, 1.0f, $"{name} does not hang off the floor: {bounds}");
                Assert.Less(bounds.max.y, CrownBottom, $"{name} reaches into the crown: {bounds}");
                Assert.IsTrue(
                    bounds.max.x < GardenDoorX - CasingHalfWidth - 0.3f || bounds.min.x > GardenDoorX + CasingHalfWidth + 0.3f,
                    $"{name} crowds the garden door: {bounds}");

                var renderers = bike.GetComponentsInChildren<Renderer>();
                foreach (var wheel in new[] { "FrontWheel", "RearWheel" })
                {
                    Assert.GreaterOrEqual(renderers.Count(r => r.name.StartsWith(wheel + "Tire")), 12, $"{name}'s {wheel} tire ring");
                    Assert.GreaterOrEqual(renderers.Count(r => r.name.StartsWith(wheel + "Rim")), 12, $"{name}'s {wheel} rim ring");
                }

                foreach (var tube in new[] { "TopTube", "DownTube", "SeatTube", "Handlebar", "Saddle" })
                {
                    Assert.IsTrue(renderers.Any(r => r.name == tube), $"{name} has no {tube}");
                }
            }
        }

        [UnityTest]
        public IEnumerator TheOpeningsToTheKitchenAndTheGardenAreEmptyAndClear()
        {
            yield return _player.Load(Scene, false);
            var garden = Find($"{ShellPath}/OpeningGarden").transform;
            Assert.AreEqual(0f, Vector3.Distance(new Vector3(GardenDoorX, 0f, North + (WallThickness / 2f)), garden.position), Tolerance, $"OpeningGarden at {garden.position}");
            Assert.IsNull(garden.Find("Leaf"), "OpeningGarden has a leaf");
            Assert.AreEqual(0, garden.GetComponentsInChildren<Collider>().Length, "OpeningGarden holds a collider");
            foreach (var (prefix, face, outward) in new[] { (string.Empty, North, -1f), ("Far", North + WallThickness, 1f) })
            {
                var proud = face + (outward * CasingDepth);
                foreach (var bar in new[] { "CasingWest", "CasingEast", "CasingHead" })
                {
                    var part = garden.Find(prefix + bar);
                    Assert.IsNotNull(part, $"OpeningGarden has no {prefix}{bar}");
                    Assert.AreEqual("Frame", part.GetComponent<Renderer>().sharedMaterial.name, $"OpeningGarden/{prefix}{bar} material");
                    var b = part.GetComponent<Renderer>().bounds;
                    Assert.AreEqual(Mathf.Min(face, proud), b.min.z, Tolerance, $"OpeningGarden/{prefix}{bar} is not 0.02 m proud of the wall: {b}");
                    Assert.AreEqual(Mathf.Max(face, proud), b.max.z, Tolerance, $"OpeningGarden/{prefix}{bar} is not 0.02 m proud of the wall: {b}");
                }

                var west = garden.Find(prefix + "CasingWest").GetComponent<Renderer>().bounds;
                var east = garden.Find(prefix + "CasingEast").GetComponent<Renderer>().bounds;
                var head = garden.Find(prefix + "CasingHead").GetComponent<Renderer>().bounds;
                Assert.AreEqual(GardenDoorX - CasingHalfWidth, west.min.x, Tolerance, $"OpeningGarden's {prefix}west casing");
                Assert.AreEqual(GardenDoorX - OpeningHalfWidth, west.max.x, Tolerance, $"OpeningGarden's {prefix}west casing");
                Assert.AreEqual(GardenDoorX + OpeningHalfWidth, east.min.x, Tolerance, $"OpeningGarden's {prefix}east casing");
                Assert.AreEqual(GardenDoorX + CasingHalfWidth, east.max.x, Tolerance, $"OpeningGarden's {prefix}east casing");
                Assert.AreEqual(OpeningHeight, head.min.y, Tolerance, $"OpeningGarden's {prefix}head casing bottom");
                Assert.AreEqual(OpeningHeight + CasingWidth, head.max.y, Tolerance, $"OpeningGarden's {prefix}head casing top");
            }

            // Nothing of the shell fills either opening (the working doors' panels live under Doors), and no piece stands within
            // 1.2 m of any of its three doors on the garage side.
            var openingExtents = new Vector3(OpeningHalfWidth - 0.05f, (OpeningHeight / 2f) - 0.05f, (WallThickness / 2f) - 0.01f);
            var gardenCenter = new Vector3(GardenDoorX, OpeningHeight / 2f, North + (WallThickness / 2f));
            var blockers = ShellBlockers(gardenCenter, openingExtents);
            Assert.IsEmpty(blockers, $"the garden opening is blocked by {string.Join(", ", blockers)}");
            var kitchenCenter = new Vector3(East + (WallThickness / 2f), OpeningHeight / 2f, KitchenDoorZ);
            blockers = ShellBlockers(kitchenCenter, new Vector3(openingExtents.z, openingExtents.y, openingExtents.x));
            Assert.IsEmpty(blockers, $"the kitchen opening is blocked by {string.Join(", ", blockers)}");

            var gardenApproach = PieceBlockers(new Vector3(GardenDoorX, 1.0f, North - (DoorClearance / 2f)), new Vector3(CasingHalfWidth, 0.9f, DoorClearance / 2f));
            Assert.IsEmpty(gardenApproach, $"in front of the garden door: {string.Join(", ", gardenApproach)}");
            var kitchenApproach = PieceBlockers(new Vector3(East - (DoorClearance / 2f), 1.0f, KitchenDoorZ), new Vector3(DoorClearance / 2f, 0.9f, CasingHalfWidth));
            Assert.IsEmpty(kitchenApproach, $"in front of the kitchen door: {string.Join(", ", kitchenApproach)}");
            var garageApproach = PieceBlockers(new Vector3(DoorX, 1.0f, South + (DoorClearance / 2f)), new Vector3(DoorHalfWidth, 0.9f, DoorClearance / 2f));
            Assert.IsEmpty(garageApproach, $"in front of the garage door: {string.Join(", ", garageApproach)}");
        }

        [UnityTest]
        public IEnumerator TheDownlightsStandInsideTheRoomPointingDown()
        {
            yield return _player.Load(Scene, false);
            var group = Find(LightsPath).transform;
            Assert.AreEqual(DownlightCount, group.childCount, "the garage's downlights");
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
