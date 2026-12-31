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
    /// docs/specs/23-house-graybox.md rule 3.22: every room of the session's level has one <see cref="RoomAuthoring"/>, crown molding
    /// along 90 % or more of its perimeter and baseboards along 60 % or more, each crown at its room's ceiling and every run inside its
    /// room. The rooms come from the level, so a room added to the level without trim fails here.
    /// </summary>
    public sealed class HouseTrimCoverageTests : InputTestFixture
    {
        private const string Scene = "House";

        // Rule 3.22.3.
        private const float CrownMinimum = 0.9f;
        private const float BaseboardMinimum = 0.6f;

        private const float CeilingTolerance = 0.01f;
        private const float BoundsMargin = 0.05f;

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
        public IEnumerator EveryRoomOfTheLevelHasOneRoomAuthoring()
        {
            yield return _player.Load(Scene, false);
            var rooms = Rooms();
            var ids = LevelRoomIds();
            Assert.Greater(ids.Length, 0, "the level has no rooms");
            foreach (var id in ids)
            {
                Assert.AreEqual(1, rooms.Count(room => room.RoomId == id), $"RoomAuthoring components of {id}");
            }

            Assert.AreEqual(ids.Length, rooms.Length, "RoomAuthoring components naming no room of the level");
        }

        [UnityTest]
        public IEnumerator EveryRoomsCrownAndBaseboardsCoverItsPerimeter()
        {
            yield return _player.Load(Scene, false);
            var runs = Runs();
            foreach (var id in LevelRoomIds())
            {
                var room = Rooms().Single(r => r.RoomId == id);
                Assert.Greater(room.Perimeter, 0f, $"{id} has no perimeter");
                var crown = room.Coverage(runs, TrimKind.CROWN);
                var baseboard = room.Coverage(runs, TrimKind.BASEBOARD);
                Assert.GreaterOrEqual(crown, CrownMinimum, $"{id}: crown covers {crown:P0} of its perimeter");
                Assert.GreaterOrEqual(baseboard, BaseboardMinimum, $"{id}: baseboards cover {baseboard:P0} of its perimeter");
            }
        }

        [UnityTest]
        public IEnumerator EveryCrownTopsAtItsRoomsCeiling()
        {
            yield return _player.Load(Scene, false);
            var rooms = Rooms();
            foreach (var run in Runs().Where(r => r.Kind == TrimKind.CROWN))
            {
                var room = RoomOf(rooms, run);
                var top = run.GetComponent<Renderer>().bounds.max.y;
                Assert.AreEqual(room.InteriorMax.y, top, CeilingTolerance, $"{run.name}'s top is not at {room.RoomId}'s ceiling");
            }
        }

        [UnityTest]
        public IEnumerator EveryRunLiesInsideItsRoom()
        {
            yield return _player.Load(Scene, false);
            var rooms = Rooms();
            foreach (var run in Runs())
            {
                var room = RoomOf(rooms, run);
                var bounds = run.GetComponent<Renderer>().bounds;
                var min = room.InteriorMin - (Vector3.one * BoundsMargin);
                var max = room.InteriorMax + (Vector3.one * BoundsMargin);
                for (var axis = 0; axis < 3; axis++)
                {
                    Assert.GreaterOrEqual(bounds.min[axis], min[axis], $"{run.name} reaches outside {room.RoomId}: {bounds}");
                    Assert.LessOrEqual(bounds.max[axis], max[axis], $"{run.name} reaches outside {room.RoomId}: {bounds}");
                }
            }
        }

        private string[] LevelRoomIds() => _player.Session.Definition.Level.Rooms.Items.Select(room => room.Id.Value).ToArray();

        private static RoomAuthoring[] Rooms() =>
            SceneManager.GetActiveScene().GetRootGameObjects().SelectMany(go => go.GetComponentsInChildren<RoomAuthoring>(true)).ToArray();

        private static TrimAuthoring[] Runs() =>
            SceneManager.GetActiveScene().GetRootGameObjects().SelectMany(go => go.GetComponentsInChildren<TrimAuthoring>(true)).ToArray();

        private static RoomAuthoring RoomOf(RoomAuthoring[] rooms, TrimAuthoring run)
        {
            var room = rooms.FirstOrDefault(r => r.RoomId == run.RoomId);
            Assert.IsNotNull(room, $"{run.name} names {run.RoomId}, which has no RoomAuthoring");
            return room!;
        }
    }
}
