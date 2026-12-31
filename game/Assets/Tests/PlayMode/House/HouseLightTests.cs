using System.Collections;
using System.Collections.Generic;
using System.Linq;
using Golden.Runtime.Tests.Player;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;

namespace Golden.Runtime.Tests.House
{
    /// <summary>docs/specs/23-house-graybox.md rule 3.7: the recessed lights of the Great Room and the entry, fixed for the whole game.</summary>
    public sealed class HouseLightTests
    {
        private const float Tolerance = 0.001f;

        private PlayerTestSupport _player = new PlayerTestSupport();

        [SetUp]
        public void SetUp() => _player = new PlayerTestSupport();

        [TearDown]
        public void TearDown() => PlayerTestSupport.RestoreTime();

        /// <summary>Rule 3.7: name, position, range and intensity of each downlight.</summary>
        private static IEnumerable<(string Name, Vector3 Position, float Range, float Intensity)> Downlights()
        {
            var index = 1;
            foreach (var z in new[] { -7.62f, -4.572f, -1.524f, 1.524f, 4.572f, 7.62f })
            {
                foreach (var x in new[] { -11.7348f, -8.382f, -5.0292f, -1.6764f, 1.6764f, 5.0292f, 8.382f, 11.7348f })
                {
                    yield return ($"GreatRoomDownlight{index++:00}", new Vector3(x, 6.076f, z), 9f, 10f);
                }
            }

            yield return ("EntryDownlight", new Vector3(0f, 6.076f, -10.8204f), 9f, 10f);
        }

        [UnityTest]
        public IEnumerator EachRecessedLightPointsStraightDownWithItsRangeAndIntensity()
        {
            yield return _player.Load("House");
            var expected = Downlights().ToList();
            Assert.AreEqual(49, expected.Count);
            foreach (var (name, position, range, intensity) in expected)
            {
                var fixture = GameObject.Find("Lighting/" + name);
                Assert.IsNotNull(fixture, $"the house has no Lighting/{name}");
                Assert.Less(Vector3.Distance(position, fixture.transform.position), Tolerance, $"{name} at {fixture.transform.position}");
                var light = fixture.GetComponentInChildren<Light>();
                Assert.IsNotNull(light, $"{name} has no Light");
                Assert.AreEqual(LightType.Spot, light.type, name);
                Assert.Less(Vector3.Angle(Vector3.down, light.transform.forward), 0.1f, $"{name} does not point straight down");
                Assert.AreEqual(range, light.range, Tolerance, $"{name} range");
                Assert.AreEqual(intensity, light.intensity, Tolerance, $"{name} intensity");
                Assert.AreEqual(100f, light.spotAngle, Tolerance, $"{name} spot angle");
                Assert.AreEqual(60f, light.innerSpotAngle, Tolerance, $"{name} inner angle");
                Assert.AreEqual(LightShadows.None, light.shadows, $"{name} shadows");

                var trim = fixture.transform.Find("Trim");
                Assert.IsNotNull(trim, $"{name} has no Trim");
                var renderer = trim.GetComponent<Renderer>();
                Assert.AreEqual(ShadowCastingMode.Off, renderer.shadowCastingMode, $"{name} trim casts a shadow");
                Assert.IsTrue(renderer.sharedMaterial.IsKeywordEnabled("_EMISSION"), $"{name} trim does not glow");
            }
        }

        [UnityTest]
        public IEnumerator EveryLightStaysTheSameForThreeSeconds()
        {
            yield return _player.Load("House");
            var lights = SceneManager.GetActiveScene().GetRootGameObjects().SelectMany(go => go.GetComponentsInChildren<Light>(true)).ToArray();
            Assert.AreEqual(50, lights.Length, "expected the sun and 49 downlights");
            var before = lights.Select(l => (l.enabled, l.intensity, l.color)).ToList();

            yield return PlayerTestSupport.Hold(3f, _ => { });

            for (var i = 0; i < lights.Length; i++)
            {
                var name = lights[i].transform.parent == null ? lights[i].name : lights[i].transform.parent.name;
                Assert.AreEqual(before[i].enabled, lights[i].enabled, $"{name} enabled");
                Assert.AreEqual(before[i].intensity, lights[i].intensity, $"{name} intensity");
                Assert.AreEqual(before[i].color, lights[i].color, $"{name} color");
            }
        }
    }
}
