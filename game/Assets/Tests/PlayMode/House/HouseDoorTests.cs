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
    /// docs/specs/23-house-graybox.md section 8: the dog's bedroom door placeholder of rule 3.23.6, the Great Room's four leafless
    /// openings, and the seventeen working doors of rules 3.20 and 3.23.5. Every test loads the house with hair off, so its rays and
    /// walks cross the rooms unblocked. Doors into rooms other builders dress are checked by their station, their prompt and the
    /// session opening them; the doors whose both sides this suite knows (the kitchen, the master suite and the two halls) are walked.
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

        /// <summary>How far from the room's center line the walks start, west of the dining chairs and east of every east-half piece.</summary>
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

        /// <summary>How long a panel takes to slide open, with a margin (docs/specs/13-doors.md rule 3.4.4).</summary>
        private const float SlideWait = 0.45f;

        private const string Prompt = "E  Open door";

        /// <summary>
        /// Rule 3.23.6: each closed placeholder's path, its wall's side (+1 when the room lies toward -x), its wall's center plane, its
        /// room face, where its rays start, and its center along z. The dog's bedroom door is the house's only one.
        /// </summary>
        private static (string Path, float Side, float WallX, float FaceX, float ApproachX, float Z)[] Placeholders() => new[]
        {
            ("/House/HallEast/DoorDogBedroom", 1f, 35.2f, 35.1f, 33.8f, 2.9f),
        };

        /// <summary>Rules 3.11.1, 3.20.2 and 3.23.6: each working door's leafless opening in the Great Room's side walls.</summary>
        private static (string Name, float Side, float Z)[] Openings() => new[]
        {
            ("OpeningKitchen", -1f, -5.5f),
            ("OpeningWestHall", -1f, 2.57f),
            ("OpeningMasterBedroom", 1f, -3.91f),
            ("OpeningEastHall", 1f, 3.05f),
        };

        /// <summary>
        /// Rules 3.20.1 and 3.23.5: each working door's id, name, rooms, center, whether its wall runs along x, and the world direction
        /// its panel slides along the wall (+1 toward +x or +z).
        /// </summary>
        private static (string Id, string Name, string From, string To, Vector3 Center, bool AlongX, float Slide)[] WorkingDoors() => new[]
        {
            ("house-door-kitchen", "Kitchen Door", "house-great-room", "house-kitchen", new Vector3(-10.768f, 0f, -5.5f), false, 1f),
            ("house-door-master", "Master Bedroom Door", "house-great-room", "house-master-bedroom", new Vector3(10.768f, 0f, -3.91f), false, -1f),
            ("house-door-master-bath", "Bathroom Door", "house-master-bedroom", "house-master-bath", new Vector3(23.1f, 0f, -2.6f), false, -1f),
            ("house-door-master-closet", "Closet Door", "house-master-bedroom", "house-master-closet", new Vector3(23.1f, 0f, -7.0f), false, 1f),
            ("house-door-west-hall", "West Hall Door", "house-great-room", "house-hall-west", new Vector3(-10.768f, 0f, 2.57f), false, -1f),
            ("house-door-east-hall", "East Hall Door", "house-great-room", "house-hall-east", new Vector3(10.768f, 0f, 3.05f), false, -1f),
            ("house-door-garage", "Garage Door", "house-kitchen", "house-garage", new Vector3(-30.58f, 0f, -6.0f), false, 1f),
            ("house-door-garden", "Garden Door", "house-garage", "house-garden", new Vector3(-39.0f, 0f, 2.6f), true, 1f),
            ("house-door-pool", "Pool Door", "house-hall-pool", "house-pool", new Vector3(-22.2f, 0f, 13.7f), true, 1f),
            ("house-door-pool-garden", "Pool Garden Door", "house-pool", "house-garden", new Vector3(-35.1f, 0f, 24.0f), false, 1f),
            ("house-door-game-room", "Game Room Door", "house-hall-pool", "house-game-room", new Vector3(-20.9f, 0f, 11.6f), false, -1f),
            ("house-door-gym", "Weight Room Door", "house-hall-north", "house-gym", new Vector3(9.75f, 0f, 13.5f), true, 1f),
            ("house-door-game-gym", "Weight Room Side Door", "house-game-room", "house-gym", new Vector3(0.4f, 0f, 13.5f), true, 1f),
            ("house-door-kid-boy", "Boy's Bedroom Door", "house-hall-east", "house-kid-boy", new Vector3(26.0f, 0f, 4.3f), true, 1f),
            ("house-door-kid-girl", "Girl's Bedroom Door", "house-hall-north", "house-kid-girl", new Vector3(17.5f, 0f, 13.5f), true, 1f),
            ("house-door-bath-boy", "Boy's Bath Door", "house-kid-boy", "house-kids-bath", new Vector3(33.4f, 0f, 11.5f), false, -1f),
            ("house-door-bath-girl", "Girl's Bath Door", "house-kid-girl", "house-kids-bath", new Vector3(33.4f, 0f, 15.3f), false, 1f),
        };

        /// <summary>Rules 3.21.2 and 3.23.5: the doors held shut by a Great Room pile, and the pile.</summary>
        private static (string Door, string Zone)[] Blockers() => new[]
        {
            ("house-door-kitchen", "house-gr-kitchen-door"),
            ("house-door-west-hall", "house-gr-pile-west-hall"),
            ("house-door-east-hall", "house-gr-drift-northeast"),
        };

        /// <summary>
        /// Rule 3.23.5: each door into a room another builder dresses, and where the player stands to face it, 1.1 m in front of one
        /// face, inside the 1.2 m every room keeps clear in front of its doors: the hall side where a hall has one, otherwise the side
        /// named first in the door's row.
        /// </summary>
        private static (string Id, Vector3 Approach)[] NewRoomDoors() => new[]
        {
            ("house-door-garage", new Vector3(-29.38f, 0f, -6.0f)),
            ("house-door-garden", new Vector3(-39.0f, 0f, 1.4f)),
            ("house-door-pool", new Vector3(-22.2f, 0f, 12.5f)),
            ("house-door-pool-garden", new Vector3(-33.9f, 0f, 24.0f)),
            ("house-door-game-room", new Vector3(-22.1f, 0f, 11.6f)),
            ("house-door-gym", new Vector3(9.75f, 0f, 12.3f)),
            ("house-door-game-gym", new Vector3(0.4f, 0f, 12.3f)),
            ("house-door-kid-boy", new Vector3(26.0f, 0f, 3.1f)),
            ("house-door-kid-girl", new Vector3(17.5f, 0f, 12.3f)),
            ("house-door-bath-boy", new Vector3(32.2f, 0f, 11.5f)),
            ("house-door-bath-girl", new Vector3(32.2f, 0f, 15.3f)),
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
            foreach (var (path, _, wallX, _, _, z) in Placeholders())
            {
                var door = Found(path);
                var expected = new Vector3(wallX, 0f, z);
                Assert.AreEqual(0f, Vector3.Distance(expected, door.position), Tolerance, $"{path} at {door.position}");

                var leaf = Part(door, "Leaf");
                var bounds = leaf.GetComponent<Renderer>().bounds;
                Assert.AreEqual(wallX, bounds.center.x, Tolerance, $"{path}'s leaf is not centered in the wall: {bounds}");
                Assert.AreEqual(LeafThickness, bounds.size.x, Tolerance, $"{path}'s leaf thickness");
                Assert.AreEqual(z - OpeningHalfWidth, bounds.min.z, Tolerance, $"{path}'s leaf south edge");
                Assert.AreEqual(z + OpeningHalfWidth, bounds.max.z, Tolerance, $"{path}'s leaf north edge");
                Assert.AreEqual(0f, bounds.min.y, Tolerance, $"{path}'s leaf bottom");
                Assert.AreEqual(OpeningHeight, bounds.max.y, Tolerance, $"{path}'s leaf top");
                Assert.AreEqual("Door", leaf.GetComponent<Renderer>().sharedMaterial.name, $"{path}'s leaf material");

                var collider = leaf.GetComponent<Collider>();
                Assert.IsNotNull(collider, $"{path}'s leaf has no collider");
                Assert.IsFalse(collider.isTrigger, $"{path}'s leaf collider is a trigger");
                Assert.AreEqual(EnvironmentLayer, leaf.gameObject.layer, $"{path}'s leaf layer");
                Assert.IsNull(door.GetComponentInChildren<DoorStation>(), $"{path} is a DoorStation");
            }
        }

        [UnityTest]
        public IEnumerator EachPlaceholderLeafBlocksARayFromTheRoomAndTheWallClosesAboveIt()
        {
            yield return LoadHouse();
            foreach (var (path, side, wallX, faceX, approachX, z) in Placeholders())
            {
                var inward = -side;
                var leafFace = wallX - (side * (LeafThickness / 2f));
                var toward = new Vector3(side, 0f, 0f);
                var hit = FirstHit(new Vector3(approachX, RayHeight, z), toward);
                Assert.AreEqual(Part(Found(path), "Leaf").GetComponent<Collider>(), hit.collider, $"the ray toward {path} hit {hit.collider.name}");
                Assert.AreEqual(leafFace, hit.point.x, Tolerance, $"the ray toward {path} hit at {hit.point}");

                var header = FirstHit(new Vector3(approachX, OpeningHeight + 0.3f, z), toward);
                Assert.AreEqual(faceX, header.point.x, Tolerance, $"the wall above {path} is open: hit {header.collider.name} at {header.point}");
                Assert.Greater(inward * (header.point.x - leafFace), 0f, $"the header above {path} is not in front of the leaf");
            }
        }

        [UnityTest]
        public IEnumerator ThePlaceholderCasingAndPullHaveNoCollidersAndSitOnTheRoomSide()
        {
            yield return LoadHouse();
            foreach (var (path, side, wallX, faceX, _, z) in Placeholders())
            {
                var door = Found(path);
                AssertCasing(door, string.Empty, faceX, -side, z);
                Assert.IsNull(door.Find("FarCasingHead"), $"{path} has a casing on the dog's bedroom side");

                var pull = Part(door, "Pull");
                Assert.AreEqual(0, pull.GetComponentsInChildren<Collider>().Length, $"{path}'s pull has a collider");
                Assert.AreEqual("Frame", pull.GetComponent<Renderer>().sharedMaterial.name, $"{path}'s pull material");
                var leafFace = wallX - (side * (LeafThickness / 2f));
                var pullBounds = pull.GetComponent<Renderer>().bounds;
                var (near, far) = side < 0f ? (pullBounds.min.x, pullBounds.max.x) : (pullBounds.max.x, pullBounds.min.x);
                Assert.AreEqual(leafFace, near, Tolerance, $"{path}'s pull does not touch the leaf's room face: {pullBounds}");
                Assert.Greater(-side * (far - leafFace), 0f, $"{path}'s pull is not on the room side: {pullBounds}");
            }
        }

        [UnityTest]
        public IEnumerator TheWorkingDoorOpeningsHaveNoLeafAndACasingOnBothFaces()
        {
            yield return LoadHouse();
            foreach (var (name, side, z) in Openings())
            {
                var opening = Found($"/House/GreatRoom/{name}");
                Assert.AreEqual(0f, Vector3.Distance(new Vector3(side * WallCenterX, 0f, z), opening.position), Tolerance, $"{name} at {opening.position}");
                Assert.IsNull(opening.Find("Leaf"), $"{name} still has a leaf");
                Assert.IsNull(opening.Find("Pull"), $"{name} still has a pull");
                AssertCasing(opening, string.Empty, side * GreatHalfX, -side, z);
                AssertCasing(opening, "Far", side * (GreatHalfX + WallThickness), side, z);
            }

            foreach (var old in new[] { "DoorKitchen", "DoorMasterBedroom", "DoorWestHall", "DoorEastHall" })
            {
                Assert.IsNull(GameObject.Find($"/House/GreatRoom/{old}"), $"the old placeholder {old} is still built");
            }
        }

        [UnityTest]
        public IEnumerator TheHouseHoldsEveryWorkingDoorClosedInItsOpening()
        {
            yield return LoadHouse();
            var doors = WorkingDoors();
            var level = _player.Session.Definition.Level;
            Assert.AreEqual(doors.Length, level.Doors.Count, "the house's door count");
            var registry = Object.FindAnyObjectByType<GameRoot>().DoorRegistry;
            Assert.IsNotNull(registry, "GameRoot.doorRegistry is not set");
            Assert.AreEqual(doors.Length, registry!.Doors.Count);

            foreach (var (id, name, from, to, center, alongX, _) in doors)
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
                AssertInOpening(blocker.bounds, center, alongX, WallThickness, $"{id}'s blocker");

                var panel = Panel(station).GetComponent<Renderer>();
                Assert.AreEqual("Door", panel.sharedMaterial.name, $"{id}'s panel material");
                AssertInOpening(panel.bounds, center, alongX, PanelThickness, $"{id}'s panel");
                Assert.AreEqual(0f, panel.bounds.min.y, Tolerance, $"{id}'s panel bottom: {panel.bounds}");
            }

            foreach (var (door, zone) in Blockers())
            {
                var definition = level.Doors[new DoorId(door)];
                if (GameObject.Find($"/HairZones/{zone}") != null)
                {
                    Assert.AreEqual(new ZoneId(zone), definition.BlockedBy, $"{door} is not held by {zone}");
                }
                else
                {
                    Assert.IsNull(definition.BlockedBy, $"{door} is held by a zone the house does not build");
                }
            }

            foreach (var (id, _, _, _, _, _, _) in doors.Where(d => Blockers().All(b => b.Door != d.Id)))
            {
                Assert.IsNull(level.Doors[new DoorId(id)].BlockedBy, $"{id} is held by hair");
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
            var kitchen = WorkingDoor("house-door-kitchen");
            yield return OpenAndWalkThrough(kitchen.Id, new Vector3(-ApproachX, 0f, kitchen.Center.z), -1f, kitchen.Slide, -GreatHalfX - WallThickness);
        }

        [UnityTest]
        public IEnumerator TheMasterSuiteDoorsOpenOnEAndLetThePlayerWalkThroughEach()
        {
            yield return LoadHouse();
            var master = WorkingDoor("house-door-master");
            yield return OpenAndWalkThrough(master.Id, new Vector3(ApproachX, 0f, master.Center.z), 1f, master.Slide, GreatHalfX + WallThickness);
            foreach (var inner in new[] { WorkingDoor("house-door-master-bath"), WorkingDoor("house-door-master-closet") })
            {
                yield return OpenAndWalkThrough(inner.Id, new Vector3(SuiteApproachX, 0f, inner.Center.z), 1f, inner.Slide, SuiteWallX + (WallThickness / 2f));
            }
        }

        [UnityTest]
        public IEnumerator TheHallDoorsOpenOnEAndLetThePlayerWalkIntoEachHall()
        {
            yield return LoadHouse();
            var west = WorkingDoor("house-door-west-hall");
            yield return OpenAndWalkThrough(west.Id, new Vector3(-ApproachX, 0f, west.Center.z), -1f, west.Slide, -GreatHalfX - WallThickness);
            var east = WorkingDoor("house-door-east-hall");
            yield return OpenAndWalkThrough(east.Id, new Vector3(ApproachX, 0f, east.Center.z), 1f, east.Slide, GreatHalfX + WallThickness);
        }

        [UnityTest]
        public IEnumerator EachDoorIntoTheNewRoomsShowsItsPromptAndOpensIntoItsWall()
        {
            yield return LoadHouse();
            foreach (var (id, approach) in NewRoomDoors())
            {
                var door = WorkingDoor(id);
                var doorId = new DoorId(id);
                var station = Station(id);
                var panel = Panel(station);
                var closed = panel.position;

                ClearBlockingHair(doorId);
                yield return _player.Settle(approach);
                _player.Look.LookAt(new Vector3(door.Center.x, RayHeight, door.Center.z));
                yield return null;
                yield return null;
                Assert.AreEqual(Prompt, _hud.PromptText, $"looking at {id} from {approach}");
                Assert.IsTrue(_hud.PromptUsable, $"{id}'s prompt is not usable");

                Assert.AreEqual(DoorRefusal.NONE, _player.Session.Doors.Open(doorId), $"{id} refused to open");
                yield return null;
                Assert.IsTrue(station.IsOpen, id);
                Assert.IsFalse(station.Blocker!.enabled, $"{id}'s doorway stayed blocked");

                yield return PlayerTestSupport.Hold(SlideWait, _ => { });
                var moved = panel.position - closed;
                var along = door.AlongX ? moved.x : moved.z;
                Assert.AreEqual(door.Slide * OpeningHalfWidth * 2f, along, 0.01f, $"{id}'s panel did not slide its width into the wall: {moved}");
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

        private static (string Id, string Name, string From, string To, Vector3 Center, bool AlongX, float Slide) WorkingDoor(string id) =>
            WorkingDoors().Single(d => d.Id == id);

        /// <summary>Bounds that fill the 3 by 8 ft opening at <paramref name="center"/> along its wall and are <paramref name="depth"/> through it.</summary>
        private static void AssertInOpening(Bounds bounds, Vector3 center, bool alongX, float depth, string name)
        {
            var (through, throughCenter, min, max, at) = alongX
                ? (bounds.size.z, bounds.center.z, bounds.min.x, bounds.max.x, center.x)
                : (bounds.size.x, bounds.center.x, bounds.min.z, bounds.max.z, center.z);
            Assert.AreEqual(depth, through, Tolerance, $"{name}'s depth: {bounds}");
            Assert.AreEqual(alongX ? center.z : center.x, throughCenter, Tolerance, $"{name} is not centered in the wall: {bounds}");
            Assert.AreEqual(at - OpeningHalfWidth, min, Tolerance, $"{name}'s first edge: {bounds}");
            Assert.AreEqual(at + OpeningHalfWidth, max, Tolerance, $"{name}'s second edge: {bounds}");
            Assert.AreEqual(OpeningHeight, bounds.max.y, Tolerance, $"{name}'s top: {bounds}");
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

        private static Transform Found(string path)
        {
            var found = GameObject.Find(path);
            Assert.IsNotNull(found, $"{path} is missing");
            return found.transform;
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
