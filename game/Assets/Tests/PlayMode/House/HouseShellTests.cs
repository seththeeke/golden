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
    /// <summary>docs/specs/23-house-graybox.md section 8: the entry and Great Room shell, the front doors and the arched window.</summary>
    public sealed class HouseShellTests : InputTestFixture
    {
        private const string Scene = "House";
        private const float Tolerance = 0.01f;
        private const float EyeHeight = 1.5f;
        private const float RayLength = 100f;

        // Rule 3.2.
        private const float GreatHalfX = 6.7056f;
        private const float GreatHalfZ = 4.572f;
        private const float GreatHeight = 6.096f;
        private const float EntryHalfX = 1.9812f;
        private const float EntryNorthZ = -4.772f;
        private const float EntrySouthZ = -8.1248f;
        private const float EntryHeight = 3.048f;

        /// <summary>The window's plane, the north wall's center (rule 3.4).</summary>
        private const float WindowZ = 4.672f;

        /// <summary>The inside face of the closed front doors (rule 3.3.3).</summary>
        private const float FrontDoorFace = -8.1948f;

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
        public IEnumerator TheHouseStartsItsOwnLevelWithTwoRoomsAndNothingElse()
        {
            yield return _player.Load(Scene);
            var level = _player.Session.Definition.Level;
            Assert.AreEqual(new LevelId("house"), level.Id);
            Assert.AreEqual("House", level.DisplayName);
            Assert.AreEqual(2, level.Rooms.Count, "rooms");
            Assert.IsTrue(level.Rooms.Contains(new RoomId("house-entry")), "no house-entry");
            Assert.IsTrue(level.Rooms.Contains(new RoomId("house-great-room")), "no house-great-room");
            Assert.AreEqual(0, level.Zones.Count, "the house has hair zones");
            Assert.AreEqual(0, level.Doors.Count, "the house has doors");
            Assert.IsNull(GameObject.Find("GarbageBin"), "the house has a garbage bin");
            Assert.IsNull(GameObject.Find("Pantry"), "the house has a pantry");
            Assert.AreEqual(1.0, _player.Session.Hair.OverallCleanliness, 1e-9);
        }

        [UnityTest]
        public IEnumerator ThePlayerSpawnsInTheEntryFacingNorth()
        {
            yield return _player.Load(Scene);
            var position = _player.Motor.transform.position;
            Assert.AreEqual(0f, position.x, 0.05f, $"spawn {position}");
            Assert.AreEqual(-7.4f, position.z, 0.05f, $"spawn {position}");
            Assert.Less(Vector3.Angle(Vector3.forward, _player.Motor.transform.forward), 1f, "the player does not face north");
        }

        [UnityTest]
        public IEnumerator EachRoomsWallsAndCeilingSitAtItsInteriorBounds()
        {
            yield return _player.Load(Scene);
            AssertHit(new Vector3(0f, EyeHeight, 0f), Vector3.right, GreatHalfX, p => p.x, "Great Room east wall");
            AssertHit(new Vector3(0f, EyeHeight, 0f), Vector3.left, -GreatHalfX, p => p.x, "Great Room west wall");
            AssertHit(new Vector3(0f, EyeHeight, 0f), Vector3.forward, GreatHalfZ, p => p.z, "Great Room north wall");
            AssertHit(new Vector3(3f, EyeHeight, 0f), Vector3.back, -GreatHalfZ, p => p.z, "Great Room south wall");
            AssertHit(new Vector3(0f, EyeHeight, 0f), Vector3.up, GreatHeight, p => p.y, "Great Room ceiling");
            AssertHit(new Vector3(0f, EyeHeight, 0f), Vector3.down, 0f, p => p.y, "Great Room floor");

            var entry = new Vector3(0f, EyeHeight, -6.4484f);
            AssertHit(entry, Vector3.right, EntryHalfX, p => p.x, "entry east wall");
            AssertHit(entry, Vector3.left, -EntryHalfX, p => p.x, "entry west wall");
            AssertHit(entry + new Vector3(1.5f, 0f, 0f), Vector3.back, EntrySouthZ, p => p.z, "entry front wall");
            AssertHit(entry + new Vector3(1.5f, 0f, 0f), Vector3.forward, EntryNorthZ, p => p.z, "entry north wall");
            AssertHit(entry, Vector3.back, FrontDoorFace, p => p.z, "front doors");
            AssertHit(entry, Vector3.up, EntryHeight, p => p.y, "entry ceiling");
        }

        [UnityTest]
        public IEnumerator WalkingNorthFromTheSpawnEntersTheGreatRoom()
        {
            yield return _player.Load(Scene);
            yield return Walk(_keyboard.wKey, 3f);
            var position = _player.Motor.transform.position;
            Assert.Greater(position.z, -GreatHalfZ, $"the player did not reach the Great Room: {position}");
            Assert.Less(position.z, GreatHalfZ, $"the player left the Great Room: {position}");
        }

        [UnityTest]
        public IEnumerator TheClosedFrontDoorsStopThePlayer()
        {
            yield return _player.Load(Scene);
            yield return Walk(_keyboard.sKey, 2f);
            var position = _player.Motor.transform.position;
            Assert.Less(position.z, -7.6f, $"the player did not walk toward the front doors: {position}");
            Assert.Greater(position.z, FrontDoorFace, $"the player went through the front doors: {position}");
        }

        [UnityTest]
        public IEnumerator WalkingIntoEachGreatRoomWallLeavesThePlayerInside()
        {
            yield return _player.Load(Scene);
            var cases = new[]
            {
                (Start: new Vector3(0f, 0f, 0f), Toward: new Vector3(GreatHalfX, EyeHeight, 0f)),
                (Start: new Vector3(0f, 0f, 0f), Toward: new Vector3(-GreatHalfX, EyeHeight, 0f)),
                (Start: new Vector3(0f, 0f, 0f), Toward: new Vector3(0f, EyeHeight, GreatHalfZ)),
                (Start: new Vector3(3f, 0f, 0f), Toward: new Vector3(3f, EyeHeight, -GreatHalfZ)),
            };

            foreach (var (start, toward) in cases)
            {
                yield return _player.Settle(start);
                _player.Look.LookAt(toward);
                yield return null;
                yield return Walk(_keyboard.wKey, 2f);
                var position = _player.Motor.transform.position;
                Assert.Less(Mathf.Abs(position.x), GreatHalfX, $"walking toward {toward} left the room: {position}");
                Assert.Less(Mathf.Abs(position.z), GreatHalfZ, $"walking toward {toward} left the room: {position}");
            }
        }

        [UnityTest]
        public IEnumerator SunlightPassesTheArchAndStopsAtTheWallAroundIt()
        {
            yield return _player.Load(Scene);
            var sun = GameObject.Find("Lighting/Sun");
            Assert.IsNotNull(sun, "the house has no Lighting/Sun");
            var toSun = -sun.transform.forward;
            foreach (var (x, y) in new[] { (0f, 3.5f), (0f, 5.5f) })
            {
                var blocker = FirstShadowCaster(new Vector3(x, y, WindowZ) - toSun, toSun);
                Assert.IsNull(blocker, $"sunlight through ({x}, {y}) is blocked by {(blocker == null ? string.Empty : blocker.name)}");
            }

            foreach (var (x, y, wall) in new[] { (1.6f, 5.6f, "SpandrelEast"), (3.0f, 3.5f, "WallNorthEast"), (0f, 2.0f, "WallNorthLower") })
            {
                var blocker = FirstShadowCaster(new Vector3(x, y, WindowZ) - toSun, toSun);
                Assert.IsNotNull(blocker, $"sunlight through ({x}, {y}) reaches the room");
                Assert.AreEqual(wall, blocker!.name, $"sunlight through ({x}, {y})");
            }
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
