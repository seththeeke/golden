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
        private const float GreatHalfX = 13.4112f;
        private const float GreatHalfZ = 9.144f;
        private const float Height = 6.096f;
        private const float EntryHalfX = 1.9812f;
        private const float EntrySouthZ = -12.4968f;

        /// <summary>The north windows' plane, the north wall's center (rule 3.4).</summary>
        private const float WindowZ = 9.244f;

        /// <summary>The front wall's center plane, where the doors and the front window sit (rule 3.3).</summary>
        private const float FrontWallZ = -12.5968f;

        /// <summary>The inside face of the closed front doors, 0.08 m thick (rule 3.3.2).</summary>
        private const float FrontDoorFace = -12.5568f;

        private static readonly Vector3 EntryCenter = new Vector3(0f, EyeHeight, -10.8204f);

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
            Assert.AreEqual(-11.7f, position.z, 0.05f, $"spawn {position}");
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
            AssertHit(new Vector3(0f, EyeHeight, 0f), Vector3.up, Height, p => p.y, "Great Room ceiling");
            AssertHit(new Vector3(0f, EyeHeight, 0f), Vector3.down, 0f, p => p.y, "Great Room floor");

            AssertHit(EntryCenter, Vector3.right, EntryHalfX, p => p.x, "entry east wall");
            AssertHit(EntryCenter, Vector3.left, -EntryHalfX, p => p.x, "entry west wall");
            AssertHit(EntryCenter + new Vector3(1.5f, 0f, 0f), Vector3.back, EntrySouthZ, p => p.z, "entry front wall");
            AssertHit(EntryCenter, Vector3.back, FrontDoorFace, p => p.z, "front doors");
            AssertHit(EntryCenter, Vector3.up, Height, p => p.y, "entry ceiling");
        }

        [UnityTest]
        public IEnumerator TheEntryOpensIntoTheGreatRoomWithNothingBetween()
        {
            yield return _player.Load(Scene);
            var origin = new Vector3(1f, 4f, -10.8204f);
            var hits = Physics.RaycastAll(origin, Vector3.forward, RayLength, Physics.AllLayers, QueryTriggerInteraction.Ignore);
            foreach (var hit in hits)
            {
                Assert.GreaterOrEqual(hit.point.z, GreatHalfZ - Tolerance, $"the ray north from the entry hit {hit.collider.name} at {hit.point}");
            }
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
            Assert.Less(position.z, -11.9f, $"the player did not walk toward the front doors: {position}");
            Assert.Greater(position.z, FrontDoorFace, $"the player went through the front doors: {position}");
        }

        [UnityTest]
        public IEnumerator WalkingIntoEachGreatRoomWallLeavesThePlayerInside()
        {
            yield return _player.Load(Scene);
            var cases = new[]
            {
                (Start: new Vector3(10f, 0f, 0f), Toward: new Vector3(GreatHalfX, EyeHeight, 0f)),
                (Start: new Vector3(-10f, 0f, 0f), Toward: new Vector3(-GreatHalfX, EyeHeight, 0f)),
                (Start: new Vector3(0f, 0f, 6f), Toward: new Vector3(0f, EyeHeight, GreatHalfZ)),
                (Start: new Vector3(5f, 0f, -6f), Toward: new Vector3(5f, EyeHeight, -GreatHalfZ)),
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
        public IEnumerator SunlightPassesEachNorthWindowAndStopsAtTheWallAroundIt()
        {
            yield return _player.Load(Scene);
            var sun = GameObject.Find("Lighting/Sun");
            Assert.IsNotNull(sun, "the house has no Lighting/Sun");
            var toSun = -sun.transform.forward;
            foreach (var x in new[] { -8.8392f, 0.5f, 8.8392f })
            {
                var blocker = FirstShadowCaster(new Vector3(x, 4.4196f, WindowZ) - toSun, toSun);
                Assert.IsNull(blocker, $"sunlight through ({x}, 4.42) is blocked by {(blocker == null ? string.Empty : blocker.name)}");
            }

            foreach (var (x, y, wall) in new[] { (-4.4196f, 4.4196f, "WallNorthPier2"), (4.4196f, 4.4196f, "WallNorthPier3"), (0f, 2.0f, "WallNorthLower"), (0f, 5.95f, "WallNorthUpper") })
            {
                var blocker = FirstShadowCaster(new Vector3(x, y, WindowZ) - toSun, toSun);
                Assert.IsNotNull(blocker, $"sunlight through ({x}, {y}) reaches the room");
                Assert.AreEqual(wall, blocker!.name, $"sunlight through ({x}, {y})");
            }
        }

        [UnityTest]
        public IEnumerator TheWindowAboveTheFrontDoorsLooksOutside()
        {
            yield return _player.Load(Scene);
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
