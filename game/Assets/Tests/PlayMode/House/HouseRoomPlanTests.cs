using System.Collections;
using System.Linq;
using Golden.Runtime.Architecture;
using Golden.Runtime.Tests.Player;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;

namespace Golden.Runtime.Tests.House
{
    /// <summary>
    /// docs/specs/23-house-graybox.md rules 3.23.2 and 3.23.4: every room plan of the rest of the house is a room of the session's level,
    /// every indoor plan's shell holds a <see cref="RoomAuthoring"/> with the plan's bounds and 12 ft ceiling, the outdoor garden holds
    /// none, and no two rooms' interiors overlap.
    /// </summary>
    public sealed class HouseRoomPlanTests : InputTestFixture
    {
        private const string Scene = "House";
        private const float Ceiling = 3.6576f;
        private const float Tolerance = 0.002f;

        /// <summary>How far two interiors may share before they count as overlapping; rooms that touch across a wall line do not.</summary>
        private const float OverlapTolerance = 0.001f;

        /// <summary>Rule 3.23.2: each plan's id, interior bounds and whether it lies outdoors.</summary>
        [Unity.Scripting.LifecycleManagement.NoAutoStaticsCleanup]
        private static readonly (string Id, float MinX, float MaxX, float MinZ, float MaxZ, bool Outdoors)[] Plans =
        {
            ("house-hall-west", -23.4f, -10.868f, 1.4f, 3.8f, false),
            ("house-hall-pool", -23.4f, -21.0f, 3.8f, 13.6f, false),
            ("house-pool", -31.0f, -19.0f, 13.8f, 26.4f, false),
            ("house-garage", -43.0f, -30.68f, -9.144f, 8.5f, false),
            ("house-garden", -51.0f, -31.2f, 8.7f, 29.7f, true),
            ("house-game-room", -20.8f, 6.4f, 6.6f, 13.4f, false),
            ("house-gym", -1.4f, 12.0f, 13.6f, 21.2f, false),
            ("house-hall-east", 10.868f, 35.1f, 1.6f, 4.2f, false),
            ("house-hall-kids", 20.2f, 22.9f, 4.2f, 10.8f, false),
            ("house-hall-north", 8.2f, 22.9f, 10.8f, 13.4f, false),
            ("house-kid-boy", 24.2f, 33.3f, 4.4f, 13.4f, false),
            ("house-kid-girl", 15.4f, 33.3f, 13.6f, 21.0f, false),
            ("house-kids-bath", 33.5f, 37.7f, 9.6f, 17.0f, false),
        };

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
        public IEnumerator EveryPlansRoomIsARoomOfTheLevel()
        {
            yield return _player.Load(Scene, false);
            var ids = _player.Session.Definition.Level.Rooms.Items.Select(room => room.Id.Value).ToArray();
            foreach (var plan in Plans)
            {
                Assert.Contains(plan.Id, ids, $"{plan.Id} is not a room of the level");
            }
        }

        [UnityTest]
        public IEnumerator EveryIndoorPlanHasARoomAuthoringMatchingItsBounds()
        {
            yield return _player.Load(Scene, false);
            var rooms = Rooms();
            foreach (var plan in Plans)
            {
                var matches = rooms.Where(room => room.RoomId == plan.Id).ToArray();
                if (plan.Outdoors)
                {
                    Assert.AreEqual(0, matches.Length, $"{plan.Id} lies outdoors and holds a RoomAuthoring");
                    continue;
                }

                Assert.AreEqual(1, matches.Length, $"RoomAuthoring components of {plan.Id}");
                var room = matches[0];
                AssertNear(new Vector3(plan.MinX, 0f, plan.MinZ), room.InteriorMin, $"{plan.Id}'s interior minimum");
                AssertNear(new Vector3(plan.MaxX, Ceiling, plan.MaxZ), room.InteriorMax, $"{plan.Id}'s interior maximum");
            }
        }

        [UnityTest]
        public IEnumerator NoTwoRoomsInteriorsOverlap()
        {
            yield return _player.Load(Scene, false);
            var interiors = Rooms()
                .Select(room => (Id: room.RoomId, MinX: room.InteriorMin.x, MaxX: room.InteriorMax.x, MinZ: room.InteriorMin.z, MaxZ: room.InteriorMax.z))
                .Concat(Plans.Where(plan => plan.Outdoors).Select(plan => (plan.Id, plan.MinX, plan.MaxX, plan.MinZ, plan.MaxZ)))
                .ToArray();
            Assert.GreaterOrEqual(interiors.Length, Plans.Length, "rooms with interiors");
            for (var i = 0; i < interiors.Length; i++)
            {
                for (var j = i + 1; j < interiors.Length; j++)
                {
                    var a = interiors[i];
                    var b = interiors[j];
                    var overlaps = a.MinX < b.MaxX - OverlapTolerance && b.MinX < a.MaxX - OverlapTolerance
                        && a.MinZ < b.MaxZ - OverlapTolerance && b.MinZ < a.MaxZ - OverlapTolerance;
                    Assert.IsFalse(overlaps, $"{a.Id} and {b.Id} overlap");
                }
            }
        }

        private static void AssertNear(Vector3 expected, Vector3 actual, string what)
        {
            for (var axis = 0; axis < 3; axis++)
            {
                Assert.AreEqual(expected[axis], actual[axis], Tolerance, $"{what}: {actual}, not {expected}");
            }
        }

        private static RoomAuthoring[] Rooms() =>
            SceneManager.GetActiveScene().GetRootGameObjects().SelectMany(go => go.GetComponentsInChildren<RoomAuthoring>(true)).ToArray();
    }
}
