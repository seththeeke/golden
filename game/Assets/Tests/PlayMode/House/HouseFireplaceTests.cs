using System.Collections;
using System.Linq;
using Golden.Runtime.Tests.Player;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.Rendering;
using UnityEngine.TestTools;

namespace Golden.Runtime.Tests.House
{
    /// <summary>docs/specs/23-house-graybox.md section 8: the north wall's four windows and the fireplace of rule 3.4.</summary>
    public sealed class HouseFireplaceTests : InputTestFixture
    {
        private const string Scene = "House";
        private const float Tolerance = 0.002f;
        private const float RayLength = 100f;
        private const string FireplacePath = "/House/GreatRoom/Fireplace";

        // Rule 3.2.
        private const float Ceiling = 6.096f;
        private const float WallFace = 9.144f;

        /// <summary>The windows' plane, the north wall's center (rule 3.4.3).</summary>
        private const float WindowZ = 9.244f;

        // Rule 3.4.5.
        private const float BaseFace = 8.5344f;
        private const float BaseHeight = 2.4384f;
        private const float FireboxBack = 8.9344f;

        /// <summary>Each collider part of rule 3.4.5 with its world bounds: x, y and z from and to.</summary>
        [Unity.Scripting.LifecycleManagement.NoAutoStaticsCleanup]
        private static readonly (string Name, Vector3 Min, Vector3 Max)[] Parts =
        {
            ("BaseWest", new Vector3(-1.8288f, 0f, BaseFace), new Vector3(-0.762f, BaseHeight, WallFace)),
            ("BaseEast", new Vector3(0.762f, 0f, BaseFace), new Vector3(1.8288f, BaseHeight, WallFace)),
            ("BaseLintel", new Vector3(-0.762f, 1.0668f, BaseFace), new Vector3(0.762f, BaseHeight, WallFace)),
            ("Firebox", new Vector3(-0.762f, 0f, FireboxBack), new Vector3(0.762f, 1.0668f, WallFace)),
            ("Mantel", new Vector3(-1.9812f, BaseHeight, WallFace - 0.7f), new Vector3(1.9812f, BaseHeight + 0.0762f, WallFace)),
            ("Chimney", new Vector3(-0.9144f, BaseHeight, 8.7376f), new Vector3(0.9144f, Ceiling, WallFace)),
        };

        /// <summary>The center of each window of rules 3.4.1 and 3.4.2.</summary>
        [Unity.Scripting.LifecycleManagement.NoAutoStaticsCleanup]
        private static readonly (string Name, float X, float Y)[] Windows =
        {
            ("NorthWindowWest", -8.8392f, 4.4196f),
            ("NorthWindowEast", 8.8392f, 4.4196f),
            ("NorthLowWindowWest", -8.8392f, 1.524f),
            ("NorthLowWindowEast", 8.8392f, 1.524f),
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
        public IEnumerator EveryFireplacePartHasItsBoundsAndAnEnvironmentCollider()
        {
            yield return _player.Load(Scene);
            foreach (var (name, min, max) in Parts)
            {
                var part = Part(name);
                var collider = part.GetComponent<Collider>();
                Assert.IsNotNull(collider, $"{name} has no collider");
                Assert.AreEqual(LayerMask.NameToLayer("Environment"), part.layer, $"{name} layer");
                AssertBounds(name, collider.bounds, min, max);
                AssertBounds(name + " renderer", part.GetComponent<Renderer>().bounds, min, max);
            }
        }

        [UnityTest]
        public IEnumerator TheFireboxOpeningIsOpenToItsBack()
        {
            yield return _player.Load(Scene);
            var hit = Physics.RaycastAll(new Vector3(0f, 0.5f, 7f), Vector3.forward, RayLength, Physics.AllLayers, QueryTriggerInteraction.Ignore)
                .Where(h => h.collider.GetComponent<CharacterController>() == null)
                .OrderBy(h => h.distance)
                .FirstOrDefault();
            Assert.IsNotNull(hit.collider, "the ray into the firebox hits nothing");
            Assert.AreEqual("Firebox", hit.collider.name, $"the ray into the firebox hit {hit.collider.name} at {hit.point}");
            Assert.AreEqual(FireboxBack, hit.point.z, Tolerance, "the firebox's back");
        }

        [UnityTest]
        public IEnumerator TheHearthLiesOnTheFloorWithNoCollider()
        {
            yield return _player.Load(Scene);
            var hearth = Part("Hearth");
            Assert.AreEqual(0, hearth.GetComponentsInChildren<Collider>().Length, "the hearth has a collider");
            AssertBounds("Hearth", hearth.GetComponent<Renderer>().bounds, new Vector3(-2.1336f, 0f, 7.3152f), new Vector3(2.1336f, 0.02f, BaseFace));
        }

        [UnityTest]
        public IEnumerator TheChimneyReachesTheCeiling()
        {
            yield return _player.Load(Scene);
            var hit = Physics.RaycastAll(new Vector3(0f, 4f, 8f), Vector3.forward, RayLength, Physics.AllLayers, QueryTriggerInteraction.Ignore)
                .OrderBy(h => h.distance)
                .FirstOrDefault();
            Assert.IsNotNull(hit.collider, "the ray toward the chimney hits nothing");
            Assert.AreEqual("Chimney", hit.collider.name, $"the ray toward the chimney hit {hit.collider.name}");
            Assert.AreEqual(Ceiling, Part("Chimney").GetComponent<Collider>().bounds.max.y, Tolerance, "the chimney's top");
        }

        [UnityTest]
        public IEnumerator SunlightPassesEachWindowAndStopsAtTheCenterWall()
        {
            yield return _player.Load(Scene);
            var sun = GameObject.Find("Lighting/Sun");
            Assert.IsNotNull(sun, "the house has no Lighting/Sun");
            var toSun = -sun.transform.forward;
            foreach (var (name, x, y) in Windows)
            {
                Assert.IsNotNull(GameObject.Find($"/House/GreatRoom/{name}"), $"GreatRoom/{name} is missing");
                var blocker = FirstShadowCaster(new Vector3(x, y, WindowZ) - toSun, toSun);
                Assert.IsNull(blocker, $"sunlight through {name} is blocked by {(blocker == null ? string.Empty : blocker.name)}");
            }

            var wall = FirstShadowCaster(new Vector3(0f, 4f, WindowZ) - toSun, toSun);
            Assert.IsNotNull(wall, "sunlight through the center wall reaches the room");
            Assert.That(wall!.name, Is.EqualTo("Chimney").Or.EqualTo("WallNorthCenter"), "sunlight through the center wall");
        }

        private static GameObject Part(string name)
        {
            var part = GameObject.Find($"{FireplacePath}/{name}");
            Assert.IsNotNull(part, $"{FireplacePath}/{name} is missing");
            return part;
        }

        private static void AssertBounds(string what, Bounds bounds, Vector3 min, Vector3 max)
        {
            for (var axis = 0; axis < 3; axis++)
            {
                Assert.AreEqual(min[axis], bounds.min[axis], Tolerance, $"{what} min on axis {axis}: {bounds}");
                Assert.AreEqual(max[axis], bounds.max[axis], Tolerance, $"{what} max on axis {axis}: {bounds}");
            }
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
