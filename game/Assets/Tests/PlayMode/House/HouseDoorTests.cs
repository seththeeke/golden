using System.Collections;
using System.Linq;
using Golden.Runtime.Tests.Player;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.TestTools;

namespace Golden.Runtime.Tests.House
{
    /// <summary>docs/specs/23-house-graybox.md section 8: the four door placeholders of rule 3.11.</summary>
    public sealed class HouseDoorTests : InputTestFixture
    {
        private const string Scene = "House";
        private const int EnvironmentLayer = 6;
        private const float Tolerance = 0.002f;
        private const float RayLength = 50f;
        private const float RayHeight = 1.2f;

        // Rule 3.2 and 3.1.3: the Great Room's side walls stand 0.2 m outside the interior face.
        private const float GreatHalfX = 10.668f;
        private const float WallCenterX = 10.768f;

        /// <summary>How far from the room's center line the rays and the walk start, west of the dining chairs and east of every east-half piece.</summary>
        private const float ApproachX = 9.5f;

        // Rule 3.11.2.
        private const float OpeningHalfWidth = 0.4572f;
        private const float OpeningHeight = 2.4384f;
        private const float LeafThickness = 0.05f;
        private const float CasingWidth = 0.08f;
        private const float CasingDepth = 0.02f;

        /// <summary>Rule 3.11.1: <c>DoorKitchen</c>'s center along z, north of the pantry in the south-west corner (rule 3.12).</summary>
        private const float KitchenZ = -5.5f;

        /// <summary>Rule 3.11.1: each door's name, its wall's side (-1 west, +1 east) and its center along z.</summary>
        private static (string Name, float Side, float Z)[] Doors() => new[]
        {
            ("DoorKitchen", -1f, -5.5f),
            ("DoorWestHall", -1f, 2.57f),
            ("DoorMasterBedroom", 1f, -3.91f),
            ("DoorEastHall", 1f, 3.05f),
        };

        private Keyboard _keyboard = null!;
        private PlayerTestSupport _player = new PlayerTestSupport();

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

        [UnityTest]
        public IEnumerator EachDoorStandsInItsWallWithItsLeafCenteredInTheOpening()
        {
            yield return _player.Load(Scene);
            foreach (var (name, side, z) in Doors())
            {
                var door = Door(name);
                var expected = new Vector3(side * WallCenterX, 0f, z);
                Assert.AreEqual(0f, Vector3.Distance(expected, door.position), Tolerance, $"{name} at {door.position}");

                var leaf = Part(door, "Leaf");
                var bounds = leaf.GetComponent<Renderer>().bounds;
                Assert.AreEqual(side * WallCenterX, bounds.center.x, Tolerance, $"{name}'s leaf is not centered in the wall: {bounds}");
                Assert.AreEqual(LeafThickness, bounds.size.x, Tolerance, $"{name}'s leaf thickness");
                Assert.AreEqual(z - OpeningHalfWidth, bounds.min.z, Tolerance, $"{name}'s leaf south edge");
                Assert.AreEqual(z + OpeningHalfWidth, bounds.max.z, Tolerance, $"{name}'s leaf north edge");
                Assert.AreEqual(0f, bounds.min.y, Tolerance, $"{name}'s leaf bottom");
                Assert.AreEqual(OpeningHeight, bounds.max.y, Tolerance, $"{name}'s leaf top");
                Assert.AreEqual("Door", leaf.GetComponent<Renderer>().sharedMaterial.name, $"{name}'s leaf material");

                var collider = leaf.GetComponent<Collider>();
                Assert.IsNotNull(collider, $"{name}'s leaf has no collider");
                Assert.IsFalse(collider.isTrigger, $"{name}'s leaf collider is a trigger");
                Assert.AreEqual(EnvironmentLayer, leaf.gameObject.layer, $"{name}'s leaf layer");
                Assert.IsNull(door.GetComponent("DoorStation"), $"{name} is a DoorStation");
            }
        }

        [UnityTest]
        public IEnumerator EachLeafBlocksARayFromTheRoomAndTheWallClosesAboveIt()
        {
            yield return _player.Load(Scene);
            foreach (var (name, side, z) in Doors())
            {
                var inward = -side;
                var leafFace = side * (WallCenterX - (LeafThickness / 2f));
                var toward = new Vector3(side, 0f, 0f);
                var hit = FirstHit(new Vector3(side * ApproachX, RayHeight, z), toward);
                Assert.AreEqual(Part(Door(name), "Leaf").GetComponent<Collider>(), hit.collider, $"the ray toward {name} hit {hit.collider.name}");
                Assert.AreEqual(leafFace, hit.point.x, Tolerance, $"the ray toward {name} hit at {hit.point}");

                var header = FirstHit(new Vector3(side * ApproachX, OpeningHeight + 0.3f, z), toward);
                Assert.AreEqual(side * GreatHalfX, header.point.x, Tolerance, $"the wall above {name} is open: hit {header.collider.name} at {header.point}");
                Assert.Greater(inward * (header.point.x - leafFace), 0f, $"the header above {name} is not in front of the leaf");
            }
        }

        [UnityTest]
        public IEnumerator TheCasingAndPullHaveNoCollidersAndSitOnTheRoomSide()
        {
            yield return _player.Load(Scene);
            foreach (var (name, side, z) in Doors())
            {
                var door = Door(name);
                var face = side * GreatHalfX;
                var inner = face - (side * CasingDepth);
                foreach (var bar in new[] { "CasingSouth", "CasingNorth", "CasingHead" })
                {
                    var part = Part(door, bar);
                    Assert.AreEqual(0, part.GetComponentsInChildren<Collider>().Length, $"{name}/{bar} has a collider");
                    Assert.AreEqual("Frame", part.GetComponent<Renderer>().sharedMaterial.name, $"{name}/{bar} material");
                    var bounds = part.GetComponent<Renderer>().bounds;
                    Assert.AreEqual(Mathf.Min(face, inner), bounds.min.x, Tolerance, $"{name}/{bar} is not 0.02 m proud of the wall: {bounds}");
                    Assert.AreEqual(Mathf.Max(face, inner), bounds.max.x, Tolerance, $"{name}/{bar} is not 0.02 m proud of the wall: {bounds}");
                }

                var south = Part(door, "CasingSouth").GetComponent<Renderer>().bounds;
                var north = Part(door, "CasingNorth").GetComponent<Renderer>().bounds;
                var head = Part(door, "CasingHead").GetComponent<Renderer>().bounds;
                Assert.AreEqual(z - OpeningHalfWidth - CasingWidth, south.min.z, Tolerance, $"{name}'s south casing");
                Assert.AreEqual(z - OpeningHalfWidth, south.max.z, Tolerance, $"{name}'s south casing");
                Assert.AreEqual(z + OpeningHalfWidth, north.min.z, Tolerance, $"{name}'s north casing");
                Assert.AreEqual(z + OpeningHalfWidth + CasingWidth, north.max.z, Tolerance, $"{name}'s north casing");
                Assert.AreEqual(OpeningHeight, head.min.y, Tolerance, $"{name}'s head casing bottom");
                Assert.AreEqual(OpeningHeight + CasingWidth, head.max.y, Tolerance, $"{name}'s head casing top");

                var pull = Part(door, "Pull");
                Assert.AreEqual(0, pull.GetComponentsInChildren<Collider>().Length, $"{name}'s pull has a collider");
                Assert.AreEqual("Frame", pull.GetComponent<Renderer>().sharedMaterial.name, $"{name}'s pull material");
                var leafFace = side * (WallCenterX - (LeafThickness / 2f));
                var pullBounds = pull.GetComponent<Renderer>().bounds;
                var (near, far) = side < 0f ? (pullBounds.min.x, pullBounds.max.x) : (pullBounds.max.x, pullBounds.min.x);
                Assert.AreEqual(leafFace, near, Tolerance, $"{name}'s pull does not touch the leaf's room face: {pullBounds}");
                Assert.Greater(-side * (far - leafFace), 0f, $"{name}'s pull is not on the room side: {pullBounds}");
            }
        }

        [UnityTest]
        public IEnumerator WalkingWestIntoTheKitchenDoorStopsThePlayerAtTheLeaf()
        {
            yield return _player.Load(Scene);
            yield return _player.Settle(new Vector3(-ApproachX, 0f, KitchenZ));
            _player.Look.LookAt(new Vector3(-GreatHalfX, 1.5f, KitchenZ));
            yield return null;
            Press(_keyboard.wKey);
            yield return PlayerTestSupport.Hold(3f, _ => { });
            Release(_keyboard.wKey);
            yield return PlayerTestSupport.Hold(0.3f, _ => { });

            var leafFace = -(WallCenterX - (LeafThickness / 2f));
            var position = _player.Motor.transform.position;
            var radius = _player.Motor.GetComponent<CharacterController>().radius;
            Assert.Greater(position.x, leafFace + (radius * 0.9f), $"the player went into the kitchen door: {position}");
            Assert.Less(position.x, leafFace + radius + 0.1f, $"the player did not reach the kitchen door: {position}");
        }

        private static Transform Door(string name)
        {
            var door = GameObject.Find($"/House/GreatRoom/{name}");
            Assert.IsNotNull(door, $"House/GreatRoom/{name} is missing");
            return door.transform;
        }

        private static Transform Part(Transform door, string name)
        {
            var part = door.Find(name);
            Assert.IsNotNull(part, $"{door.name}/{name} is missing");
            return part;
        }

        private static RaycastHit FirstHit(Vector3 origin, Vector3 direction)
        {
            var hits = Physics.RaycastAll(origin, direction, RayLength, Physics.AllLayers, QueryTriggerInteraction.Ignore)
                .Where(h => h.collider.GetComponent<CharacterController>() == null)
                .OrderBy(h => h.distance)
                .ToArray();
            Assert.Greater(hits.Length, 0, $"the ray from {origin} hits nothing");
            return hits[0];
        }
    }
}
