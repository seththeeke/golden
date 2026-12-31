using System.Collections;
using System.Linq;
using Golden.Core.Doors;
using Golden.Core.Ids;
using Golden.Presentation.Doors;
using Golden.Runtime.Doors;
using Golden.Runtime.Hud;
using Golden.Runtime.Root;
using Golden.Runtime.Tests.Player;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.TestTools;

namespace Golden.Runtime.Tests.House
{
    /// <summary>
    /// docs/specs/23-house-graybox.md section 8: the two door placeholders of rule 3.11 and the four working doors of rule 3.20. Every
    /// test loads the house with hair off, so its rays and walks cross the Great Room unblocked.
    /// </summary>
    public sealed class HouseDoorTests : InputTestFixture
    {
        private const string Scene = "House";
        private const int EnvironmentLayer = 6;
        private const int StationLayer = 7;
        private const float Tolerance = 0.002f;
        private const float RayLength = 50f;
        private const float RayHeight = 1.2f;

        // Rule 3.2 and 3.1.3: the Great Room's side walls stand 0.2 m outside the interior face.
        private const float GreatHalfX = 10.668f;
        private const float WallCenterX = 10.768f;
        private const float WallThickness = 0.2f;

        /// <summary>How far from the room's center line the rays and the walks start, west of the dining chairs and east of every east-half piece.</summary>
        private const float ApproachX = 9.5f;

        // Rule 3.11.2.
        private const float OpeningHalfWidth = 0.4572f;
        private const float OpeningHeight = 2.4384f;
        private const float LeafThickness = 0.05f;
        private const float CasingWidth = 0.08f;
        private const float CasingDepth = 0.02f;

        // Rule 3.20.1: the panel, and the bedroom's east wall (rule 3.19.2) that holds the bath and closet doors.
        private const float PanelThickness = 0.05f;
        private const float SuiteWallX = 23.1f;

        /// <summary>Rule 3.19.1: the bedroom side of its east wall, and where the bath and closet walks start, 1.2 m in front of it.</summary>
        private const float SuiteApproachX = 21.8f;

        /// <summary>How far past a wall's far face the player's center must get to count as through the doorway.</summary>
        private const float ThroughMeters = 0.75f;

        private const string Prompt = "E  Open door";

        /// <summary>Rule 3.11.1: each closed placeholder's name, its wall's side (-1 west, +1 east) and its center along z.</summary>
        private static (string Name, float Side, float Z)[] Placeholders() => new[]
        {
            ("DoorWestHall", -1f, 2.57f),
            ("DoorEastHall", 1f, 3.05f),
        };

        /// <summary>Rules 3.11.1 and 3.20.2: each working door's leafless opening in the Great Room's side walls.</summary>
        private static (string Name, float Side, float Z)[] Openings() => new[]
        {
            ("OpeningKitchen", -1f, -5.5f),
            ("OpeningMasterBedroom", 1f, -3.91f),
        };

        /// <summary>Rule 3.20.1: each working door's id, name, rooms, center, and the world z direction its panel slides.</summary>
        private static (string Id, string Name, string From, string To, Vector3 Center, float SlideZ)[] WorkingDoors() => new[]
        {
            ("house-door-kitchen", "Kitchen Door", "house-great-room", "house-kitchen", new Vector3(-10.768f, 0f, -5.5f), 1f),
            ("house-door-master", "Master Bedroom Door", "house-great-room", "house-master-bedroom", new Vector3(10.768f, 0f, -3.91f), -1f),
            ("house-door-master-bath", "Bathroom Door", "house-master-bedroom", "house-master-bath", new Vector3(23.1f, 0f, -2.6f), -1f),
            ("house-door-master-closet", "Closet Door", "house-master-bedroom", "house-master-closet", new Vector3(23.1f, 0f, -7.0f), 1f),
        };

        private Keyboard _keyboard = null!;
        private PlayerTestSupport _player = new PlayerTestSupport();
        private HudController _hud = null!;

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

        private IEnumerator LoadHouse()
        {
            yield return _player.Load(Scene, false);
            _hud = Object.FindAnyObjectByType<HudController>();
            Assert.IsNotNull(_hud, "the house has no Hud");
        }

        [UnityTest]
        public IEnumerator EachPlaceholderStandsInItsWallWithItsLeafCenteredInTheOpening()
        {
            yield return LoadHouse();
            foreach (var (name, side, z) in Placeholders())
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
        public IEnumerator EachPlaceholderLeafBlocksARayFromTheRoomAndTheWallClosesAboveIt()
        {
            yield return LoadHouse();
            foreach (var (name, side, z) in Placeholders())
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
        public IEnumerator ThePlaceholderCasingAndPullHaveNoCollidersAndSitOnTheRoomSide()
        {
            yield return LoadHouse();
            foreach (var (name, side, z) in Placeholders())
            {
                var door = Door(name);
                AssertCasing(door, string.Empty, side * GreatHalfX, -side, z);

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
        public IEnumerator TheWorkingDoorOpeningsHaveNoLeafAndACasingOnBothFaces()
        {
            yield return LoadHouse();
            foreach (var (name, side, z) in Openings())
            {
                var opening = Door(name);
                Assert.AreEqual(0f, Vector3.Distance(new Vector3(side * WallCenterX, 0f, z), opening.position), Tolerance, $"{name} at {opening.position}");
                Assert.IsNull(opening.Find("Leaf"), $"{name} still has a leaf");
                Assert.IsNull(opening.Find("Pull"), $"{name} still has a pull");
                AssertCasing(opening, string.Empty, side * GreatHalfX, -side, z);
                AssertCasing(opening, "Far", side * (GreatHalfX + WallThickness), side, z);
            }

            Assert.IsNull(GameObject.Find("/House/GreatRoom/DoorKitchen"), "the old kitchen placeholder is still built");
            Assert.IsNull(GameObject.Find("/House/GreatRoom/DoorMasterBedroom"), "the old master bedroom placeholder is still built");
        }

        [UnityTest]
        public IEnumerator TheHouseHoldsItsFourWorkingDoorsClosedInTheirOpenings()
        {
            yield return LoadHouse();
            var level = _player.Session.Definition.Level;
            Assert.AreEqual(4, level.Doors.Count, "the house's door count");
            var registry = Object.FindAnyObjectByType<GameRoot>().DoorRegistry;
            Assert.IsNotNull(registry, "GameRoot.doorRegistry is not set");
            Assert.AreEqual(4, registry!.Doors.Count);

            foreach (var (id, name, from, to, center, _) in WorkingDoors())
            {
                var definition = level.Doors[new DoorId(id)];
                Assert.AreEqual(name, definition.DisplayName, id);
                Assert.AreEqual(new RoomId(from), definition.FromRoom, id);
                Assert.AreEqual(new RoomId(to), definition.ToRoom, id);
                Assert.IsFalse(_player.Session.Doors.IsOpen(definition.Id), $"{id} starts open");

                var station = Station(id);
                Assert.AreEqual(0f, Vector3.Distance(center, station.transform.position), Tolerance, $"{id} at {station.transform.position}");
                Assert.AreEqual(StationLayer, station.gameObject.layer, $"{id}'s layer");
                Assert.IsFalse(station.IsOpen, $"{id} starts open");
                var blocker = station.Blocker!;
                Assert.IsTrue(blocker.enabled, $"{id}'s blocker starts off");
                var box = blocker.bounds;
                Assert.AreEqual(WallThickness, box.size.x, Tolerance, $"{id}'s blocker depth: {box}");
                Assert.AreEqual(center.z - OpeningHalfWidth, box.min.z, Tolerance, $"{id}'s blocker south edge: {box}");
                Assert.AreEqual(center.z + OpeningHalfWidth, box.max.z, Tolerance, $"{id}'s blocker north edge: {box}");
                Assert.AreEqual(OpeningHeight, box.max.y, Tolerance, $"{id}'s blocker top: {box}");

                var panel = Panel(station).GetComponent<Renderer>();
                var bounds = panel.bounds;
                Assert.AreEqual("Door", panel.sharedMaterial.name, $"{id}'s panel material");
                Assert.AreEqual(center.x, bounds.center.x, Tolerance, $"{id}'s panel is not centered in the wall: {bounds}");
                Assert.AreEqual(PanelThickness, bounds.size.x, Tolerance, $"{id}'s panel thickness: {bounds}");
                Assert.AreEqual(center.z - OpeningHalfWidth, bounds.min.z, Tolerance, $"{id}'s panel south edge: {bounds}");
                Assert.AreEqual(center.z + OpeningHalfWidth, bounds.max.z, Tolerance, $"{id}'s panel north edge: {bounds}");
                Assert.AreEqual(0f, bounds.min.y, Tolerance, $"{id}'s panel bottom: {bounds}");
                Assert.AreEqual(OpeningHeight, bounds.max.y, Tolerance, $"{id}'s panel top: {bounds}");
            }

            var kitchen = level.Doors[new DoorId("house-door-kitchen")];
            var zone = GameObject.Find("/HairZones/house-gr-kitchen-door");
            if (zone != null)
            {
                Assert.AreEqual(new ZoneId("house-gr-kitchen-door"), kitchen.BlockedBy, "the kitchen door is not held by its pile");
            }
            else
            {
                Assert.IsNull(kitchen.BlockedBy, "the kitchen door is held by a zone the house does not build");
            }
        }

        [UnityTest]
        public IEnumerator WalkingWestIntoTheClosedKitchenDoorStopsThePlayerAtTheWall()
        {
            yield return LoadHouse();
            var z = WorkingDoors()[0].Center.z;
            yield return _player.Settle(new Vector3(-ApproachX, 0f, z));
            _player.Look.LookAt(new Vector3(-GreatHalfX, 1.5f, z));
            yield return null;
            Press(_keyboard.wKey);
            yield return PlayerTestSupport.Hold(3f, _ => { });
            Release(_keyboard.wKey);
            yield return PlayerTestSupport.Hold(0.3f, _ => { });

            var position = _player.Motor.transform.position;
            var radius = _player.Motor.GetComponent<CharacterController>().radius;
            Assert.Greater(position.x, -GreatHalfX + (radius * 0.9f), $"the player went into the closed kitchen door: {position}");
            Assert.Less(position.x, -GreatHalfX + radius + 0.1f, $"the player did not reach the kitchen door: {position}");
        }

        [UnityTest]
        public IEnumerator TheKitchenDoorOpensOnEAndLetsThePlayerWalkIntoTheKitchen()
        {
            yield return LoadHouse();
            var kitchen = WorkingDoors()[0];
            yield return OpenAndWalkThrough(kitchen.Id, new Vector3(-ApproachX, 0f, kitchen.Center.z), -1f, kitchen.SlideZ, -GreatHalfX - WallThickness);
        }

        [UnityTest]
        public IEnumerator TheMasterSuiteDoorsOpenOnEAndLetThePlayerWalkThroughEach()
        {
            yield return LoadHouse();
            var doors = WorkingDoors();
            var master = doors[1];
            yield return OpenAndWalkThrough(master.Id, new Vector3(ApproachX, 0f, master.Center.z), 1f, master.SlideZ, GreatHalfX + WallThickness);
            foreach (var inner in new[] { doors[2], doors[3] })
            {
                yield return OpenAndWalkThrough(inner.Id, new Vector3(SuiteApproachX, 0f, inner.Center.z), 1f, inner.SlideZ, SuiteWallX + (WallThickness / 2f));
            }
        }

        [UnityTest]
        public IEnumerator TheSessionOpensEachWorkingDoorAndTurnsItsBlockerOff()
        {
            yield return LoadHouse();
            foreach (var door in WorkingDoors())
            {
                var id = new DoorId(door.Id);
                ClearBlockingHair(id);
                Assert.AreEqual(DoorRefusal.NONE, _player.Session.Doors.Open(id), $"{door.Id} refused to open");
                yield return null;
                Assert.IsTrue(_player.Session.Doors.IsOpen(id), door.Id);
                Assert.IsTrue(Station(door.Id).IsOpen, door.Id);
                Assert.IsFalse(Station(door.Id).Blocker!.enabled, $"{door.Id}'s doorway stayed blocked");
            }
        }

        /// <summary>
        /// Stands at <paramref name="approach"/> facing the door along x (<paramref name="direction"/> +1 east, -1 west), checks the prompt,
        /// presses E, checks the panel slides a full width along <paramref name="slideZ"/>, then walks straight through until the player's
        /// center is <see cref="ThroughMeters"/> past <paramref name="farFaceX"/>, the far face of the door's wall.
        /// </summary>
        private IEnumerator OpenAndWalkThrough(string doorId, Vector3 approach, float direction, float slideZ, float farFaceX)
        {
            var id = new DoorId(doorId);
            var station = Station(doorId);
            var view = station.GetComponentInChildren<DoorView>();
            Assert.IsNotNull(view, $"{doorId} has no DoorView");
            var panel = Panel(station);
            var closedZ = panel.position.z;

            ClearBlockingHair(id);
            yield return _player.Settle(approach);
            _player.Look.LookAt(new Vector3(station.transform.position.x, RayHeight, approach.z));
            yield return null;
            yield return null;
            Assert.AreEqual(Prompt, _hud.PromptText, $"looking at {doorId} from {approach}");
            Assert.IsTrue(_hud.PromptUsable, $"{doorId}'s prompt is not usable");

            Press(_keyboard.eKey);
            yield return null;
            Assert.IsTrue(_player.Session.Doors.IsOpen(id), $"E did not open {doorId}");
            Assert.IsTrue(station.IsOpen, doorId);
            Assert.IsFalse(station.Blocker!.enabled, $"{doorId}'s doorway stayed blocked in the frame it opened");
            Release(_keyboard.eKey);

            yield return PlayerTestSupport.Hold(0.42f, _ => { });
            Assert.IsFalse(view.IsSliding, $"{doorId}'s panel was still sliding after 0.45 s");
            Assert.AreEqual(closedZ + (slideZ * OpeningHalfWidth * 2f), panel.position.z, 0.01f, $"{doorId}'s panel did not slide into the wall");

            var target = farFaceX + (direction * ThroughMeters);
            Press(_keyboard.wKey);
            var waited = 0f;
            while (waited < 3f && direction * (_player.Motor.transform.position.x - target) < 0f)
            {
                yield return null;
                waited += Time.deltaTime;
            }

            Release(_keyboard.wKey);
            yield return PlayerTestSupport.Hold(0.3f, _ => { });
            var position = _player.Motor.transform.position;
            Assert.Greater(direction * (position.x - target), 0f, $"the player did not walk through {doorId}: {position}");
            Assert.AreEqual(approach.z, position.z, OpeningHalfWidth, $"the player left {doorId}'s line: {position}");
        }

        /// <summary>Clears the zone that holds <paramref name="door"/> shut, if the session counts it as blocking; hair is off in these tests.</summary>
        private void ClearBlockingHair(DoorId door)
        {
            if (_player.Session.Doors.Check(door) == DoorRefusal.BLOCKED_BY_HAIR && _player.Session.Definition.Level.Doors[door].BlockedBy is ZoneId zone)
            {
                _player.Session.Hair.DevClear(zone);
            }
        }

        /// <summary>Three collider-less <c>Frame.mat</c> bars named <paramref name="prefix"/><c>Casing*</c> on the wall face at <paramref name="face"/>, proud toward <paramref name="outward"/>.</summary>
        private static void AssertCasing(Transform door, string prefix, float face, float outward, float z)
        {
            var proud = face + (outward * CasingDepth);
            foreach (var bar in new[] { "CasingSouth", "CasingNorth", "CasingHead" })
            {
                var part = Part(door, prefix + bar);
                Assert.AreEqual(0, part.GetComponentsInChildren<Collider>().Length, $"{door.name}/{prefix}{bar} has a collider");
                Assert.AreEqual("Frame", part.GetComponent<Renderer>().sharedMaterial.name, $"{door.name}/{prefix}{bar} material");
                var bounds = part.GetComponent<Renderer>().bounds;
                Assert.AreEqual(Mathf.Min(face, proud), bounds.min.x, Tolerance, $"{door.name}/{prefix}{bar} is not 0.02 m proud of the wall: {bounds}");
                Assert.AreEqual(Mathf.Max(face, proud), bounds.max.x, Tolerance, $"{door.name}/{prefix}{bar} is not 0.02 m proud of the wall: {bounds}");
            }

            var south = Part(door, prefix + "CasingSouth").GetComponent<Renderer>().bounds;
            var north = Part(door, prefix + "CasingNorth").GetComponent<Renderer>().bounds;
            var head = Part(door, prefix + "CasingHead").GetComponent<Renderer>().bounds;
            Assert.AreEqual(z - OpeningHalfWidth - CasingWidth, south.min.z, Tolerance, $"{door.name}'s {prefix}south casing");
            Assert.AreEqual(z - OpeningHalfWidth, south.max.z, Tolerance, $"{door.name}'s {prefix}south casing");
            Assert.AreEqual(z + OpeningHalfWidth, north.min.z, Tolerance, $"{door.name}'s {prefix}north casing");
            Assert.AreEqual(z + OpeningHalfWidth + CasingWidth, north.max.z, Tolerance, $"{door.name}'s {prefix}north casing");
            Assert.AreEqual(OpeningHeight, head.min.y, Tolerance, $"{door.name}'s {prefix}head casing bottom");
            Assert.AreEqual(OpeningHeight + CasingWidth, head.max.y, Tolerance, $"{door.name}'s {prefix}head casing top");
        }

        private static DoorStation Station(string id)
        {
            var door = GameObject.Find("/Doors/" + id);
            Assert.IsNotNull(door, $"the house has no door {id}");
            var station = door.GetComponent<DoorStation>();
            Assert.IsNotNull(station, $"{id} has no DoorStation");
            return station;
        }

        private static Transform Panel(DoorStation station)
        {
            var panel = station.transform.Find("Panel");
            Assert.IsNotNull(panel, $"{station.name} has no Panel");
            return panel;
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
