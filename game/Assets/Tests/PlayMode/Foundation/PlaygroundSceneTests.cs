using System.Collections;
using System.Linq;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;

namespace Golden.Runtime.Tests.Foundation
{
    /// <summary>docs/specs/00-foundation.md section 8: the playground room.</summary>
    public sealed class PlaygroundSceneTests
    {
        private const string SceneName = "Playground";
        private static readonly string[] _surfaces = { "Floor", "Ceiling", "WallNorth", "WallSouth", "WallEast", "WallWest" };

        [UnitySetUp]
        public IEnumerator LoadScene()
        {
            yield return SceneManager.LoadSceneAsync(SceneName, LoadSceneMode.Single);
            yield return new WaitForFixedUpdate();
        }

        [Test]
        public void SceneLoads()
        {
            Assert.AreEqual(SceneName, SceneManager.GetActiveScene().name);
        }

        [Test]
        public void RoomHoldsSixEnvironmentSurfacesWithColliders()
        {
            var room = SceneManager.GetActiveScene().GetRootGameObjects().Single(go => go.name == "Room");
            var environment = LayerMask.NameToLayer("Environment");
            foreach (var name in _surfaces)
            {
                var surface = room.transform.Find(name);
                Assert.IsNotNull(surface, name);
                Assert.AreEqual(environment, surface.gameObject.layer, name);
                Assert.IsNotNull(surface.GetComponent<BoxCollider>(), name);
            }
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
    }
}
