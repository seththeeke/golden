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
    /// <summary>
    /// docs/specs/23-house-graybox.md section 8 and leg HOUSE-12: the master suite's three shells, the bedroom's windows, the bedroom's
    /// furniture and pictures (rule 3.19.4), and the suite's downlights (rule 3.19.8).
    /// </summary>
    public sealed class HouseMasterSuiteTests : InputTestFixture
    {
        private const string Scene = "House";
        private const int EnvironmentLayer = 6;
        private const float Tolerance = 0.01f;
        private const float EyeHeight = 1.5f;
        private const float RayLength = 100f;
        private const string Room = "house-master-bedroom";

        // Rules 3.19.1 and 3.19.2.
        private const float Height = 3.6576f;
        private const float BedWestX = 10.868f;
        private const float BedEastX = 23.0f;
        private const float BedSouthZ = -9.144f;
        private const float BedNorthZ = -1.8288f;
        private const float SuiteWestX = 23.2f;
        private const float SuiteEastX = 32.3f;
        private const float BathSouthZ = -4.4f;
        private const float BathNorthZ = 0.7f;
        private const float ClosetSouthZ = -9.144f;
        private const float ClosetNorthZ = -5.2f;

        // Rules 3.19.3 and 3.19.7: the windows' centers along x and their sill and head; the doorways' centers along z and height.
        private const float WindowSill = 0.9144f;
        private const float WindowHead = 2.4384f;
        private const float BathDoorZ = -2.6f;
        private const float ClosetDoorZ = -7.0f;
        private const float OpeningHeight = 2.4384f;

        /// <summary>Where a ray south from the bedroom counts as outside: past the south wall's outer face at z -9.344.</summary>
        private const float OutsideZ = -9.4f;

        /// <summary>Rule 3.18.5: every downlight stands at least this far from each wall, 0.02 m below the ceiling.</summary>
        private const float WallClearance = 0.6f;
        private const float DownlightY = Height - 0.02f;

        private PlayerTestSupport _player = new PlayerTestSupport();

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

        [UnityTest]
        public IEnumerator EachRoomsWallsFloorAndCeilingSitAtItsInteriorBounds()
        {
            yield return _player.Load(Scene, false);

            // The bedroom: z -4.6 passes south of the Great Room door's opening and north of the east dresser's top; x 17.0 meets the pier between the windows.
            var bedroom = new Vector3(13.5f, EyeHeight, -4.6f);
            AssertShell(bedroom, Vector3.right, BedEastX, p => p.x, "bedroom east wall");
            AssertShell(bedroom, Vector3.left, BedWestX, p => p.x, "bedroom west wall");
            AssertShell(bedroom, Vector3.forward, BedNorthZ, p => p.z, "bedroom north wall");
            AssertShell(new Vector3(17.0f, EyeHeight, -5.0f), Vector3.back, BedSouthZ, p => p.z, "bedroom south wall between the windows");
            AssertShell(bedroom, Vector3.up, Height, p => p.y, "bedroom ceiling");
            AssertShell(bedroom, Vector3.down, 0f, p => p.y, "bedroom floor");

            var bath = new Vector3(27.75f, EyeHeight, -1.85f);
            AssertShell(bath, Vector3.right, SuiteEastX, p => p.x, "bath east wall");
            AssertShell(new Vector3(27.75f, EyeHeight, -0.5f), Vector3.left, SuiteWestX, p => p.x, "bath west wall");
            AssertShell(bath, Vector3.forward, BathNorthZ, p => p.z, "bath north wall");
            AssertShell(bath, Vector3.back, BathSouthZ, p => p.z, "bath south wall");
            AssertShell(bath, Vector3.up, Height, p => p.y, "bath ceiling");
            AssertShell(bath, Vector3.down, 0f, p => p.y, "bath floor");

            // z -8.3 passes south of the closet doorway, so the ray west meets the bedroom's east wall.
            var closet = new Vector3(27.75f, EyeHeight, -8.3f);
            AssertShell(closet, Vector3.right, SuiteEastX, p => p.x, "closet east wall");
            AssertShell(closet, Vector3.left, SuiteWestX, p => p.x, "closet west wall");
            AssertShell(closet, Vector3.forward, ClosetNorthZ, p => p.z, "closet north wall");
            AssertShell(closet, Vector3.back, ClosetSouthZ, p => p.z, "closet south wall");
            AssertShell(closet, Vector3.up, Height, p => p.y, "closet ceiling");
            AssertShell(closet, Vector3.down, 0f, p => p.y, "closet floor");
        }

        [UnityTest]
        public IEnumerator TheBathAndClosetDoorwaysAreOpenBelowTheirHeaders()
        {
            yield return _player.Load(Scene, false);
            foreach (var (name, z) in new[] { ("bath", BathDoorZ), ("closet", ClosetDoorZ) })
            {
                AssertShell(new Vector3(21.5f, 1.2f, z), Vector3.right, SuiteEastX, p => p.x, $"the ray east through the {name} doorway");
                AssertShell(new Vector3(21.5f, OpeningHeight + 0.5f, z), Vector3.right, BedEastX, p => p.x, $"the {name} doorway's header");
            }
        }

        [UnityTest]
        public IEnumerator ARaySouthThroughEachBedroomWindowReachesTheOutside()
        {
            yield return _player.Load(Scene, false);
            foreach (var (name, x) in new[] { ("MasterWindow1", 14.0f), ("MasterWindow2", 19.9f) })
            {
                var window = GameObject.Find($"/House/MasterBedroom/{name}");
                Assert.IsNotNull(window, $"no {name}");
                var glass = window.transform.Find("Glass").GetComponent<Renderer>().bounds;
                HouseWindowStops.AssertStop(window, glass);
                Assert.AreEqual(WindowSill, glass.min.y, Tolerance, $"{name}'s sill: {glass}");
                Assert.AreEqual(WindowHead, glass.max.y, Tolerance, $"{name}'s head: {glass}");
                Assert.AreEqual(x, glass.center.x, Tolerance, $"{name}'s center: {glass}");

                var origin = new Vector3(x, (WindowSill + WindowHead) / 2f, -5.0f);
                var hits = Physics.RaycastAll(origin, Vector3.back, RayLength, Physics.AllLayers, QueryTriggerInteraction.Ignore)
                    .Where(h => h.collider.GetComponent<CharacterController>() == null && h.collider.name != "Opening");
                foreach (var hit in hits)
                {
                    Assert.Less(hit.point.z, OutsideZ, $"the ray south through {name} hit {hit.collider.name} at {hit.point}");
                }
            }
        }

        [UnityTest]
        public IEnumerator EveryBedroomPieceStandsInTheBedroomWithOneColliderOnItsRoot()
        {
            yield return _player.Load(Scene, false);
            var pieces = new[]
            {
                ("KingBed", FurnitureKind.KING_BED),
                ("NightstandWest", FurnitureKind.NIGHTSTAND),
                ("NightstandEast", FurnitureKind.NIGHTSTAND),
                ("BedsideLampWest", FurnitureKind.LAMP),
                ("BedsideLampEast", FurnitureKind.LAMP),
                ("DresserWest", FurnitureKind.LONG_DRESSER),
                ("DresserEast", FurnitureKind.LONG_DRESSER),
                ("Loveseat", FurnitureKind.LOVESEAT),
                ("ArmchairWest", FurnitureKind.ARMCHAIR),
                ("ArmchairEast", FurnitureKind.ARMCHAIR),
                ("SideTable", FurnitureKind.SIDE_TABLE),
            };
            foreach (var (name, kind) in pieces)
            {
                var piece = GameObject.Find($"/MasterFurniture/{name}");
                Assert.IsNotNull(piece, $"no {name}");
                var authoring = piece.GetComponent<FurnitureAuthoring>();
                Assert.IsNotNull(authoring, $"{name} has no FurnitureAuthoring");
                Assert.AreEqual(kind, authoring.Kind, $"{name}'s kind");
                Assert.AreEqual(name, authoring.Label, $"{name}'s label");
                Assert.AreEqual(EnvironmentLayer, piece.layer, $"{name}'s layer");
                var colliders = piece.GetComponentsInChildren<Collider>();
                Assert.AreEqual(1, colliders.Length, $"{name}'s colliders");
                Assert.AreSame(piece, colliders[0].gameObject, $"{name}'s collider is not on its root");
                Assert.IsInstanceOf<BoxCollider>(colliders[0], $"{name}'s collider");
                AssertInsideBedroom(colliders[0].bounds, name);
            }

            // Rule 3.19.4: the king bed's 1.9304 by 2.1336 m mattress at 0.6 m, against the north wall, centered on x 16.9.
            var bed = GameObject.Find("/MasterFurniture/KingBed").GetComponent<FurnitureAuthoring>().Top;
            Assert.AreEqual(16.9f, bed.Center.x, Tolerance, "the bed's center");
            Assert.AreEqual(0.6f, bed.Center.y, Tolerance, "the mattress's top");
            Assert.AreEqual(1.9304f, bed.Size.x, Tolerance, "the mattress's width");
            Assert.AreEqual(2.1336f, bed.Size.y, Tolerance, "the mattress's length");
            var bedBounds = GameObject.Find("/MasterFurniture/KingBed").GetComponent<Collider>().bounds;
            Assert.AreEqual(BedNorthZ, bedBounds.max.z, 0.05f, $"the bed does not stand against the north wall: {bedBounds}");
            Assert.AreEqual(1.4f, bedBounds.max.y, Tolerance, "the headboard's height");
        }

        [UnityTest]
        public IEnumerator ThreePicturesHangOnTheBedroomWallsWithoutColliders()
        {
            yield return _player.Load(Scene, false);
            var pictures = GameObject.Find("/MasterFurniture").GetComponentsInChildren<DecorAuthoring>()
                .Where(d => d.Kind == DecorKind.PICTURE)
                .ToArray();
            Assert.AreEqual(3, pictures.Length, "pictures");
            foreach (var picture in pictures)
            {
                Assert.AreEqual(Room, picture.RoomId, $"{picture.name}'s room");
                Assert.AreEqual(0, picture.GetComponentsInChildren<Collider>().Length, $"{picture.name} holds colliders");
                var bounds = picture.GetComponentsInChildren<Renderer>().Select(r => r.bounds).Aggregate((a, b) =>
                {
                    a.Encapsulate(b);
                    return a;
                });
                Assert.AreEqual(1.9f, bounds.center.y, Tolerance, $"{picture.name}'s height");
                AssertInsideBedroom(bounds, picture.name);
            }
        }

        [UnityTest]
        public IEnumerator TheDownlightsStandInsideEachRoom()
        {
            yield return _player.Load(Scene, false);
            AssertDownlights("MasterBedroom", BedWestX, BedEastX, BedSouthZ, BedNorthZ);
            AssertDownlights("MasterBath", SuiteWestX, SuiteEastX, BathSouthZ, BathNorthZ);
            AssertDownlights("MasterCloset", SuiteWestX, SuiteEastX, ClosetSouthZ, ClosetNorthZ);
        }

        /// <summary>Every fixture under <c>Lighting/&lt;group&gt;</c> holds one downward spot light 0.02 m below the ceiling and 0.6 m or more inside each wall.</summary>
        private static void AssertDownlights(string group, float x0, float x1, float z0, float z1)
        {
            var root = GameObject.Find($"/Lighting/{group}");
            Assert.IsNotNull(root, $"no Lighting/{group}");
            Assert.Greater(root.transform.childCount, 0, $"Lighting/{group} has no downlights");
            foreach (Transform fixture in root.transform)
            {
                var lights = fixture.GetComponentsInChildren<Light>();
                Assert.AreEqual(1, lights.Length, $"{fixture.name}'s lights");
                var light = lights[0];
                Assert.AreEqual(LightType.Spot, light.type, $"{fixture.name}'s light type");
                Assert.Less(Vector3.Angle(Vector3.down, light.transform.forward), 0.1f, $"{fixture.name} does not point down");
                var p = fixture.position;
                Assert.AreEqual(DownlightY, p.y, Tolerance, $"{fixture.name}'s height");
                Assert.GreaterOrEqual(p.x, x0 + WallClearance - Tolerance, $"{fixture.name} at {p}");
                Assert.LessOrEqual(p.x, x1 - WallClearance + Tolerance, $"{fixture.name} at {p}");
                Assert.GreaterOrEqual(p.z, z0 + WallClearance - Tolerance, $"{fixture.name} at {p}");
                Assert.LessOrEqual(p.z, z1 - WallClearance + Tolerance, $"{fixture.name} at {p}");
            }
        }

        private static void AssertInsideBedroom(Bounds bounds, string name)
        {
            Assert.GreaterOrEqual(bounds.min.x, BedWestX - Tolerance, $"{name} crosses the west wall: {bounds}");
            Assert.LessOrEqual(bounds.max.x, BedEastX + Tolerance, $"{name} crosses the east wall: {bounds}");
            Assert.GreaterOrEqual(bounds.min.z, BedSouthZ - Tolerance, $"{name} crosses the south wall: {bounds}");
            Assert.LessOrEqual(bounds.max.z, BedNorthZ + Tolerance, $"{name} crosses the north wall: {bounds}");
            Assert.GreaterOrEqual(bounds.min.y, -Tolerance, $"{name} sinks below the floor: {bounds}");
            Assert.LessOrEqual(bounds.max.y, Height, $"{name} rises through the ceiling: {bounds}");
        }

        /// <summary>
        /// The nearest hit along the ray on the house's shell, the colliders under the root <c>House</c>, so furniture and doors in
        /// the rooms do not stand in for a wall.
        /// </summary>
        private static void AssertShell(Vector3 origin, Vector3 direction, float expected, System.Func<Vector3, float> axis, string what)
        {
            var house = GameObject.Find("/House").transform;
            var hits = Physics.RaycastAll(origin, direction, RayLength, Physics.AllLayers, QueryTriggerInteraction.Ignore)
                .Where(h => h.collider.transform.IsChildOf(house))
                .OrderBy(h => h.distance)
                .ToArray();
            Assert.Greater(hits.Length, 0, $"{what}: the ray from {origin} hits nothing");
            Assert.AreEqual(expected, axis(hits[0].point), Tolerance, $"{what}: hit {hits[0].collider.name} at {hits[0].point}");
        }
    }
}
