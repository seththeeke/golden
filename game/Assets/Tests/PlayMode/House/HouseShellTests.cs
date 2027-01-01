using System.Collections;
using System.Linq;
using Golden.Core.Ids;
using Golden.Runtime.Tests.Player;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.Controls;
using UnityEngine.Rendering;
using UnityEngine.TestTools;

namespace Golden.Runtime.Tests.House
{
    /// <summary>docs/specs/23-house-graybox.md section 8: the entry and Great Room shell, the front doors and the windows.</summary>
    public sealed class HouseShellTests : InputTestFixture
    {
        private const string Scene = "House";
        private const float Tolerance = 0.01f;
        private const float EyeHeight = 1.5f;
        private const float RayLength = 100f;

        // Rule 3.2.
        private const float GreatHalfX = 10.668f;
        private const float GreatSouthZ = -9.144f;
        private const float GreatNorthZ = 5.4864f;
        private const float Height = 6.096f;
        private const float EntryHalfX = 1.9812f;
        private const float EntrySouthZ = -12.4968f;

        /// <summary>The front wall's center plane, where the doors and the front window sit (rule 3.3).</summary>
        private const float FrontWallZ = -12.5968f;

        /// <summary>The inside face of the closed front doors, 0.08 m thick (rule 3.3.2).</summary>
        private const float FrontDoorFace = -12.5568f;

        private static readonly Vector3 EntryCenter = new Vector3(0f, EyeHeight, -10.8204f);

        /// <summary>A point in the Great Room's south half, clear of the living room, the dining set, the stations and the doors.</summary>
        private static readonly Vector3 GreatRoomProbe = new Vector3(0f, EyeHeight, -6.5f);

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
        public IEnumerator TheHouseStartsItsOwnLevelWithEveryRoom()
        {
            yield return _player.Load(Scene, false);
            var level = _player.Session.Definition.Level;
            Assert.AreEqual(new LevelId("house"), level.Id);
            Assert.AreEqual("House", level.DisplayName);

            // Rule 3.6.1.
            var rooms = new[]
            {
                "house-entry", "house-great-room", "house-kitchen", "house-master-bedroom", "house-master-bath", "house-master-closet",
                "house-hall-west", "house-hall-pool", "house-garage", "house-garden", "house-pool", "house-game-room", "house-gym",
                "house-hall-east", "house-hall-kids", "house-hall-north", "house-kid-boy", "house-kid-girl", "house-kids-bath",
                "goldies-room",
            };
            Assert.AreEqual(rooms.Length, level.Rooms.Count, "rooms");
            foreach (var room in rooms)
            {
                Assert.IsTrue(level.Rooms.Contains(new RoomId(room)), $"no {room}");
            }

            // Rule 3.9 of docs/specs/04-hair-world.md: with hair off the session has no zones; rule 3.20's four doors stay.
            Assert.AreEqual(0, level.Zones.Count, "the house has hair zones with hair off");
            Assert.AreEqual(18, level.Doors.Count, "doors");
            Assert.AreEqual(1.0, _player.Session.Hair.OverallCleanliness, 1e-9);
        }

        [UnityTest]
        public IEnumerator ThePlayerSpawnsInTheEntryFacingNorth()
        {
            yield return _player.Load(Scene, false);
            var position = _player.Motor.transform.position;
            Assert.AreEqual(0f, position.x, 0.05f, $"spawn {position}");
            Assert.AreEqual(-11.7f, position.z, 0.05f, $"spawn {position}");
            Assert.Less(Vector3.Angle(Vector3.forward, _player.Motor.transform.forward), 1f, "the player does not face north");
        }

        [UnityTest]
        public IEnumerator EachRoomsWallsAndCeilingSitAtItsInteriorBounds()
        {
            yield return _player.Load(Scene, false);
            AssertHit(GreatRoomProbe, Vector3.right, GreatHalfX, p => p.x, "Great Room east wall");
            AssertHit(GreatRoomProbe, Vector3.left, -GreatHalfX, p => p.x, "Great Room west wall");
            AssertHit(new Vector3(3.1f, EyeHeight, 0f), Vector3.forward, GreatNorthZ, p => p.z, "Great Room north wall beside the fireplace");
            // x 2.6 meets the east half's solid pier between the entry opening and the south windows (rule 3.16).
            AssertHit(new Vector3(2.6f, EyeHeight, -5.5f), Vector3.back, GreatSouthZ, p => p.z, "Great Room south wall");
            AssertHit(GreatRoomProbe, Vector3.up, Height, p => p.y, "Great Room ceiling");
            AssertHit(GreatRoomProbe, Vector3.down, 0f, p => p.y, "Great Room floor");

            AssertHit(EntryCenter, Vector3.right, EntryHalfX, p => p.x, "entry east wall");
            AssertHit(EntryCenter, Vector3.left, -EntryHalfX, p => p.x, "entry west wall");
            AssertHit(EntryCenter + new Vector3(1.5f, 0f, 0f), Vector3.back, EntrySouthZ, p => p.z, "entry front wall");
            AssertHit(EntryCenter, Vector3.back, FrontDoorFace, p => p.z, "front doors");
            AssertHit(EntryCenter, Vector3.up, Height, p => p.y, "entry ceiling");
        }

        [UnityTest]
        public IEnumerator TheEntryOpensIntoTheGreatRoomWithNothingBetween()
        {
            yield return _player.Load(Scene, false);
            // x 1.5 passes east of the chimney (x -1.1887 to 1.1887) and meets the north wall's solid center.
            var origin = new Vector3(1.5f, 4f, -10.8204f);
            var hits = Physics.RaycastAll(origin, Vector3.forward, RayLength, Physics.AllLayers, QueryTriggerInteraction.Ignore);
            foreach (var hit in hits)
            {
                Assert.GreaterOrEqual(hit.point.z, GreatNorthZ - Tolerance, $"the ray north from the entry hit {hit.collider.name} at {hit.point}");
            }
        }

        [UnityTest]
        public IEnumerator WalkingNorthFromTheSpawnEntersTheGreatRoom()
        {
            yield return _player.Load(Scene, false);
            yield return Walk(_keyboard.wKey, 3f);
            var position = _player.Motor.transform.position;
            Assert.Greater(position.z, GreatSouthZ, $"the player did not reach the Great Room: {position}");
            Assert.Less(position.z, GreatNorthZ, $"the player left the Great Room: {position}");
        }

        [UnityTest]
        public IEnumerator TheClosedFrontDoorsStopThePlayer()
        {
            yield return _player.Load(Scene, false);
            yield return Walk(_keyboard.sKey, 2f);
            var position = _player.Motor.transform.position;
            Assert.Less(position.z, -11.9f, $"the player did not walk toward the front doors: {position}");
            Assert.Greater(position.z, FrontDoorFace, $"the player went through the front doors: {position}");
        }

        [UnityTest]
        public IEnumerator WalkingIntoEachGreatRoomWallLeavesThePlayerInside()
        {
            yield return _player.Load(Scene, false);
            var cases = new[]
            {
                (Start: new Vector3(8f, 0f, -5.5f), Toward: new Vector3(GreatHalfX, EyeHeight, -5.5f)),
                (Start: new Vector3(-8f, 0f, -5.5f), Toward: new Vector3(-GreatHalfX, EyeHeight, -5.5f)),
                (Start: new Vector3(-3f, 0f, 3f), Toward: new Vector3(-3f, EyeHeight, GreatNorthZ)),
                (Start: new Vector3(2.6f, 0f, -6f), Toward: new Vector3(2.6f, EyeHeight, GreatSouthZ)),
            };

            foreach (var (start, toward) in cases)
            {
                yield return _player.Settle(start);
                _player.Look.LookAt(toward);
                yield return null;
                yield return Walk(_keyboard.wKey, 2f);
                var position = _player.Motor.transform.position;
                Assert.Less(Mathf.Abs(position.x), GreatHalfX, $"walking toward {toward} left the room: {position}");
                Assert.Greater(position.z, GreatSouthZ, $"walking toward {toward} left the room: {position}");
                Assert.Less(position.z, GreatNorthZ, $"walking toward {toward} left the room: {position}");
            }
        }

        [UnityTest]
        public IEnumerator TheWindowAboveTheFrontDoorsLooksOutside()
        {
            yield return _player.Load(Scene, false);
            var target = new Vector3(0.6f, 4.4196f, FrontWallZ);
            var origin = new Vector3(0.6f, 3f, -10.8204f);
            var direction = (target - origin).normalized;
            var blocker = FirstShadowCaster(origin, direction);
            Assert.IsNull(blocker, $"the view through the front window is blocked by {(blocker == null ? string.Empty : blocker.name)}");
        }

        private IEnumerator Walk(KeyControl key, float seconds)
        {
            Press(key);
            yield return PlayerTestSupport.Hold(seconds, _ => { });
            Release(key);
            yield return PlayerTestSupport.Hold(0.3f, _ => { });
        }

        private static void AssertHit(Vector3 origin, Vector3 direction, float expected, System.Func<Vector3, float> axis, string what)
        {
            var hits = Physics.RaycastAll(origin, direction, RayLength, Physics.AllLayers, QueryTriggerInteraction.Ignore)
                .Where(h => h.collider.GetComponent<CharacterController>() == null)
                .OrderBy(h => h.distance)
                .ToArray();
            Assert.Greater(hits.Length, 0, $"{what}: the ray from {origin} hits nothing");
            Assert.AreEqual(expected, axis(hits[0].point), Tolerance, $"{what}: hit {hits[0].collider.name} at {hits[0].point}");
        }

        private static Collider? FirstShadowCaster(Vector3 origin, Vector3 direction)
        {
            var hits = Physics.RaycastAll(origin, direction, RayLength, Physics.AllLayers, QueryTriggerInteraction.Ignore);
            foreach (var hit in hits.OrderBy(h => h.distance))
            {
                var renderer = hit.collider.GetComponent<Renderer>();
                if (renderer != null && renderer.enabled && renderer.shadowCastingMode != ShadowCastingMode.Off)
                {
                    return hit.collider;
                }
            }

            return null;
        }
    }
}
