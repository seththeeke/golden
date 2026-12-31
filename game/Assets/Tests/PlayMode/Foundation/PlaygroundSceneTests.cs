using System.Collections;
using System.Linq;
using Golden.Core.Ids;
using Golden.Runtime.Root;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;

namespace Golden.Runtime.Tests.Foundation
{
    /// <summary>docs/specs/00-foundation.md section 8 and docs/specs/13-doors.md section 8: the playground room and the north room.</summary>
    public sealed class PlaygroundSceneTests
    {
        private const string SceneName = "Playground";

        private readonly string[] _surfaces =
        {
            "Floor", "Ceiling", "WallNorthWest", "WallNorthMiddle", "WallNorthEast", "LintelWest", "LintelEast", "WallSouth", "WallEast", "WallWest",
            "NorthFloor", "NorthCeiling", "NorthWallNorth", "NorthWallEast", "NorthWallWest",
        };

        [UnitySetUp]
        public IEnumerator LoadScene()
        {
            yield return SceneManager.LoadSceneAsync(SceneName, LoadSceneMode.Single);
            yield return new WaitForFixedUpdate();
        }

        private static GameObject Room() => SceneManager.GetActiveScene().GetRootGameObjects().Single(go => go.name == "Room");

        [Test]
        public void SceneLoads()
        {
            Assert.AreEqual(SceneName, SceneManager.GetActiveScene().name);
        }

        [Test]
        public void RoomHoldsEveryEnvironmentSurfaceWithColliders()
        {
            var room = Room();
            var environment = LayerMask.NameToLayer("Environment");
            foreach (var name in _surfaces)
            {
                var surface = room.transform.Find(name);
                Assert.IsNotNull(surface, name);
                Assert.AreEqual(environment, surface.gameObject.layer, name);
                Assert.IsNotNull(surface.GetComponent<BoxCollider>(), name);
            }

            Assert.IsNull(room.transform.Find("WallNorth"), "the unbroken north wall is still there");
        }

        [TestCase("WallNorthWest", -11.1f, 2f, 10.25f, 8.8f, 4f, 0.5f)]
        [TestCase("WallNorthMiddle", 0f, 2f, 10.25f, 10.6f, 4f, 0.5f)]
        [TestCase("WallNorthEast", 11.1f, 2f, 10.25f, 8.8f, 4f, 0.5f)]
        [TestCase("LintelWest", -6f, 3.2f, 10.25f, 1.4f, 1.6f, 0.5f)]
        [TestCase("LintelEast", 6f, 3.2f, 10.25f, 1.4f, 1.6f, 0.5f)]
        [TestCase("NorthFloor", 0f, -0.25f, 17.5f, 21f, 0.5f, 14.5f)]
        [TestCase("NorthCeiling", 0f, 4.25f, 17.5f, 21f, 0.5f, 14.5f)]
        [TestCase("NorthWallNorth", 0f, 2f, 24.75f, 21f, 4f, 0.5f)]
        [TestCase("NorthWallEast", 10.25f, 2f, 17.5f, 0.5f, 4f, 14.5f)]
        [TestCase("NorthWallWest", -10.25f, 2f, 17.5f, 0.5f, 4f, 14.5f)]
        public void DoorwayAndNorthRoomPiecesHaveTheirCentersAndSizes(string name, float x, float y, float z, float width, float height, float depth)
        {
            var bounds = Room().transform.Find(name).GetComponent<BoxCollider>().bounds;
            Assert.AreEqual(x, bounds.center.x, 0.001f, $"{name} center x");
            Assert.AreEqual(y, bounds.center.y, 0.001f, $"{name} center y");
            Assert.AreEqual(z, bounds.center.z, 0.001f, $"{name} center z");
            Assert.AreEqual(width, bounds.size.x, 0.001f, $"{name} size x");
            Assert.AreEqual(height, bounds.size.y, 0.001f, $"{name} size y");
            Assert.AreEqual(depth, bounds.size.z, 0.001f, $"{name} size z");
        }

        [Test]
        public void FloorTopIsAtZero()
        {
            Assert.IsTrue(Physics.Raycast(new Vector3(0f, 2f, 0f), Vector3.down, out var hit, 10f, LayerMask.GetMask("Environment")));
            Assert.AreEqual("Floor", hit.collider.name);
            Assert.AreEqual(0f, hit.point.y, 0.001f);
        }

        [Test]
        public void EastWallInnerFaceIsAtFifteen()
        {
            Assert.IsTrue(Physics.Raycast(new Vector3(0f, 1f, 0f), Vector3.right, out var hit, 30f, LayerMask.GetMask("Environment")));
            Assert.AreEqual("WallEast", hit.collider.name);
            Assert.AreEqual(15f, hit.point.x, 0.001f);
        }

        [UnityTest]
        public IEnumerator TheWestDoorFillsItsDoorwayUntilItOpens()
        {
            var mask = LayerMask.GetMask("Environment", "Station");
            var origin = new Vector3(-6f, 1f, 8f);
            Assert.IsTrue(Physics.Raycast(origin, Vector3.forward, out var closed, 30f, mask, QueryTriggerInteraction.Ignore));
            Assert.AreEqual("pg-door-west", closed.collider.name);

            var session = Object.FindAnyObjectByType<GameRoot>().Session;
            Assert.IsNotNull(session, "the playground session did not start");
            session!.Doors.Open(new DoorId("pg-door-west"));
            yield return new WaitForFixedUpdate();

            Assert.IsTrue(Physics.Raycast(origin, Vector3.forward, out var open, 30f, mask, QueryTriggerInteraction.Ignore));
            Assert.AreEqual("NorthWallNorth", open.collider.name);
            Assert.AreEqual(24.5f, open.point.z, 0.001f);
        }
    }
}
