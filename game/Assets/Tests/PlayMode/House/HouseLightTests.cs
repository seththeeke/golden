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
    /// <summary>
    /// docs/specs/23-house-graybox.md rules 3.7 and 3.10: the sun, the recessed lights of the Great Room and the entry, the chimney
    /// wall lights, and the house's bloom, fixed for the whole game.
    /// </summary>
    public sealed class HouseLightTests
    {
        private const float Tolerance = 0.001f;

        /// <summary>
        /// The sun, 26 downlights, the two chimney wall lights and the five ring chandeliers' point lights (rule 3.14), the kitchen's 20
        /// downlights (rule 3.18.5), the island chandelier's 3 (rule 3.18.4.7), the master suite's 20 (rule 3.19.8), and rules 3.23 to 3.30's downlights: garage 15, pool 32, game room 21, weight room 16, kids' wing 36 and halls 21.
        /// </summary>
        private const int LightCount = 234;

        private PlayerTestSupport _player = new PlayerTestSupport();

        [SetUp]
        public void SetUp() => _player = new PlayerTestSupport();

        [TearDown]
        public void TearDown() => PlayerTestSupport.RestoreTime();

        /// <summary>Rules 3.7.1 and 3.10.4: name and position of each downlight.</summary>
        private static IEnumerable<(string Name, Vector3 Position)> Downlights()
        {
            var index = 1;
            foreach (var z in new[] { -6.858f, -3.5052f, -0.1524f, 3.2004f })
            {
                foreach (var x in new[] { -8.382f, -5.0292f, -1.6764f, 1.6764f, 5.0292f, 8.382f })
                {
                    yield return ($"GreatRoomDownlight{index++:00}", new Vector3(x, 6.076f, z));
                }
            }

            yield return ("EntryDownlightWest", new Vector3(-1.1f, 6.076f, -10.8204f));
            yield return ("EntryDownlightEast", new Vector3(1.1f, 6.076f, -10.8204f));
        }

        [UnityTest]
        public IEnumerator EachRecessedLightPointsStraightDownWithItsAnglesRangeAndIntensity()
        {
            yield return _player.Load("House", false);
            var expected = Downlights().ToList();
            Assert.AreEqual(26, expected.Count);
            Assert.IsNull(GameObject.Find("/Lighting/GreatRoomDownlight25"), "the Great Room has only 24 downlights");
            Assert.IsNull(GameObject.Find("/Lighting/EntryDownlight"), "the single entry downlight is gone");
            foreach (var (name, position) in expected)
            {
                var fixture = GameObject.Find("/Lighting/" + name);
                Assert.IsNotNull(fixture, $"the house has no Lighting/{name}");
                Assert.Less(Vector3.Distance(position, fixture.transform.position), Tolerance, $"{name} at {fixture.transform.position}");
                var light = fixture.GetComponentInChildren<Light>();
                Assert.IsNotNull(light, $"{name} has no Light");
                Assert.AreEqual(LightType.Spot, light.type, name);
                Assert.Less(Vector3.Angle(Vector3.down, light.transform.forward), 0.1f, $"{name} does not point straight down");
                Assert.AreEqual(10f, light.range, Tolerance, $"{name} range");
                Assert.AreEqual(6f, light.intensity, Tolerance, $"{name} intensity");
                Assert.AreEqual(170f, light.spotAngle, Tolerance, $"{name} spot angle");
                Assert.AreEqual(150f, light.innerSpotAngle, Tolerance, $"{name} inner angle");
                Assert.AreEqual(LightShadows.None, light.shadows, $"{name} shadows");

                var trim = fixture.transform.Find("Trim");
                Assert.IsNotNull(trim, $"{name} has no Trim");
                var renderer = trim.GetComponent<Renderer>();
                Assert.AreEqual(ShadowCastingMode.Off, renderer.shadowCastingMode, $"{name} trim casts a shadow");
                Assert.AreEqual("HouseEmissive", renderer.sharedMaterial.name, $"{name} trim material");
                Assert.IsTrue(renderer.sharedMaterial.IsKeywordEnabled("_EMISSION"), $"{name} trim does not glow");
            }
        }

        [UnityTest]
        public IEnumerator TheChimneyWallLightsHangBesideTheChimneyAndShineDown()
        {
            yield return _player.Load("House", false);
            foreach (var (name, position) in new[]
            {
                ("ChimneyLightWest", new Vector3(-2.0f, 3.6576f, 5.3864f)),
                ("ChimneyLightEast", new Vector3(2.0f, 3.6576f, 5.3864f)),
            })
            {
                var fixture = GameObject.Find("/Lighting/" + name);
                Assert.IsNotNull(fixture, $"the house has no Lighting/{name}");
                Assert.Less(Vector3.Distance(position, fixture.transform.position), Tolerance, $"{name} at {fixture.transform.position}");

                var body = fixture.transform.Find("Body");
                Assert.IsNotNull(body, $"{name} has no Body");
                Assert.AreEqual("Frame", body.GetComponent<Renderer>().sharedMaterial.name, $"{name} body material");
                var bounds = body.GetComponent<Renderer>().bounds;
                Assert.AreEqual(0.15f, bounds.size.x, 0.01f, $"{name} width");
                Assert.AreEqual(0.3f, bounds.size.y, 0.01f, $"{name} height");
                Assert.AreEqual(0.2f, bounds.size.z, 0.01f, $"{name} depth");
                Assert.AreEqual(5.4864f, bounds.max.z, 0.01f, $"{name} does not sit against the north wall");

                var disc = fixture.transform.Find("Disc");
                Assert.IsNotNull(disc, $"{name} has no Disc");
                var discRenderer = disc.GetComponent<Renderer>();
                Assert.AreEqual("HouseEmissive", discRenderer.sharedMaterial.name, $"{name} disc material");
                Assert.IsTrue(discRenderer.sharedMaterial.IsKeywordEnabled("_EMISSION"), $"{name} disc does not glow");
                Assert.Less(discRenderer.bounds.max.y, bounds.min.y + 0.005f, $"{name} disc is not on the underside");

                var light = fixture.GetComponentInChildren<Light>();
                Assert.IsNotNull(light, $"{name} has no Light");
                Assert.AreEqual(LightType.Spot, light.type, name);
                Assert.Less(Vector3.Angle(Vector3.down, light.transform.forward), 0.1f, $"{name} does not point straight down");
                Assert.AreEqual(80f, light.spotAngle, Tolerance, $"{name} spot angle");
                Assert.AreEqual(50f, light.innerSpotAngle, Tolerance, $"{name} inner angle");
                Assert.AreEqual(6f, light.range, Tolerance, $"{name} range");
                Assert.AreEqual(5f, light.intensity, Tolerance, $"{name} intensity");
                Assert.AreEqual(LightShadows.None, light.shadows, $"{name} shadows");
            }
        }

        [UnityTest]
        public IEnumerator TheTrimsGlowAtHalfAStop()
        {
            yield return _player.Load("House", false);
            var material = GameObject.Find("/Lighting/GreatRoomDownlight01").transform.Find("Trim").GetComponent<Renderer>().sharedMaterial;
            var expected = (Color)new Color32(0xFF, 0xE2, 0xB8, 0xFF) * Mathf.Pow(2f, 0.5f);
            var emission = material.GetColor("_EmissionColor");
            Assert.AreEqual(expected.r, emission.r, 0.01f, "emission red");
            Assert.AreEqual(expected.g, emission.g, 0.01f, "emission green");
            Assert.AreEqual(expected.b, emission.b, 0.01f, "emission blue");
        }

        [UnityTest]
        public IEnumerator TheSunStandsLowerAndBrighter()
        {
            yield return _player.Load("House", false);
            var sun = GameObject.Find("/Lighting/Sun");
            Assert.IsNotNull(sun, "the house has no Lighting/Sun");
            Assert.Less(Quaternion.Angle(Quaternion.Euler(24f, 160f, 0f), sun.transform.rotation), 0.1f, $"the sun's rotation {sun.transform.eulerAngles}");
            var light = sun.GetComponent<Light>();
            Assert.AreEqual(LightType.Directional, light.type);
            Assert.AreEqual(2.6f, light.intensity, Tolerance, "the sun's intensity");
        }

        // The tests assembly has no URP reference, so the Volume and its bloom are read by name.
        [UnityTest]
        public IEnumerator TheVolumeUsesTheHouseProfileWithSofterBloom()
        {
            yield return _player.Load("House", false);
            var volumeObject = GameObject.Find("/Lighting/Volume");
            Assert.IsNotNull(volumeObject, "the house has no Lighting/Volume");
            var volume = volumeObject.GetComponents<Component>().FirstOrDefault(c => c.GetType().Name == "Volume");
            Assert.IsNotNull(volume, "Lighting/Volume has no Volume component");
            Assert.AreEqual(true, Member(volume!, "isGlobal"), "the Volume is global");
            var profile = Member(volume!, "sharedProfile") as Object;
            Assert.IsNotNull(profile, "the Volume has no profile");
            Assert.AreEqual("HouseVolume", profile!.name, "the Volume's profile");

            var components = (IEnumerable<object>)Member(profile, "components")!;
            var bloom = components.FirstOrDefault(c => c.GetType().Name == "Bloom");
            Assert.IsNotNull(bloom, "the house profile has no Bloom");
            Assert.AreEqual(true, Member(bloom!, "active"), "bloom is active");
            Assert.AreEqual(1.4f, (float)Member(Member(bloom!, "threshold")!, "value")!, Tolerance, "bloom threshold");
            Assert.AreEqual(0.15f, (float)Member(Member(bloom!, "intensity")!, "value")!, Tolerance, "bloom intensity");
            Assert.IsNotNull(components.FirstOrDefault(c => c.GetType().Name == "Tonemapping"), "the house profile keeps the playground's tonemapping");
        }

        [UnityTest]
        public IEnumerator EveryLightStaysTheSameForThreeSeconds()
        {
            yield return _player.Load("House", false);
            var lights = SceneManager.GetActiveScene().GetRootGameObjects().SelectMany(go => go.GetComponentsInChildren<Light>(true)).ToArray();
            Assert.AreEqual(LightCount, lights.Length, "expected the sun, 207 downlights, 2 chimney wall lights, 5 ring chandelier lights, 3 island chandelier lights, Goldie's passage lamp, three barn lights and twelve barn lanterns");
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

        /// <summary>A public property or field of <paramref name="target"/>, read by reflection.</summary>
        private static object? Member(object target, string name)
        {
            var type = target.GetType();
            var property = type.GetProperty(name);
            if (property != null)
            {
                return property.GetValue(target);
            }

            var field = type.GetField(name);
            Assert.IsNotNull(field, $"{type.Name} has no {name}");
            return field!.GetValue(target);
        }
    }
}
