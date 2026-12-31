using System.Collections;
using System.Linq;
using Golden.Runtime.Tests.Player;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.Rendering;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;

namespace Golden.Runtime.Tests.Lighting
{
    /// <summary>docs/specs/15-lighting.md section 8: the sun, the windows, the shadow-casting shell and the fixed indoor lights.</summary>
    public sealed class LightingTests : InputTestFixture
    {
        private const float Tolerance = 0.001f;
        private const float ColorTolerance = 0.002f;
        private const float RayLength = 100f;

        /// <summary>How far inside the wall's middle each sun ray starts, along the ray.</summary>
        private const float RayBackoff = 1f;

        private Keyboard _keyboard = null!;
        private PlayerTestSupport _player = new PlayerTestSupport();

        /// <summary>One window of rule 3.2: its wall, center, size, the axis it runs along and the direction into its room.</summary>
        private readonly struct WindowCase
        {
            public WindowCase(string name, string wall, Vector3 center, float width, float height, Vector3 along, Vector3 inward)
            {
                Name = name;
                Wall = wall;
                Center = center;
                Width = width;
                Height = height;
                Along = along;
                Inward = inward;
            }

            public string Name { get; }

            public string Wall { get; }

            public Vector3 Center { get; }

            public float Width { get; }

            public float Height { get; }

            public Vector3 Along { get; }

            public Vector3 Inward { get; }
        }

        /// <summary>The rule 3.2 table.</summary>
        private static WindowCase[] Windows => new[]
        {
            new WindowCase("WindowWestSouth", "WallWest", new Vector3(-15.25f, 1.75f, -4f), 2.0f, 1.6f, Vector3.forward, Vector3.right),
            new WindowCase("WindowWestNorth", "WallWest", new Vector3(-15.25f, 1.75f, 4f), 2.0f, 1.6f, Vector3.forward, Vector3.right),
            new WindowCase("WindowNorthWest", "NorthWallNorth", new Vector3(-5f, 1.75f, 24.75f), 2.4f, 1.6f, Vector3.right, Vector3.back),
            new WindowCase("WindowNorthEast", "NorthWallNorth", new Vector3(5f, 1.75f, 24.75f), 2.4f, 1.6f, Vector3.right, Vector3.back),
            new WindowCase("WindowNorthRoomWest", "NorthWallWest", new Vector3(-10.25f, 1.75f, 17.5f), 2.0f, 1.6f, Vector3.forward, Vector3.right),
        };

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

        // LIGHT-1: sun, sky, shadows, windows.

        [UnityTest]
        public IEnumerator TheSunHasItsRotationColorIntensityAndSoftShadows()
        {
            yield return _player.Load();
            var sun = LightAt("Lighting/Sun");
            Assert.AreEqual(LightType.Directional, sun.type);
            Assert.Less(Quaternion.Angle(Quaternion.Euler(32f, 135f, 0f), sun.transform.rotation), 0.1f, $"Sun rotation {sun.transform.eulerAngles}");
            AssertColor(Hex(0xFFF1D6), sun.color, "Sun");
            Assert.AreEqual(2.2f, sun.intensity, Tolerance);
            Assert.AreEqual(LightShadows.Soft, sun.shadows);
            Assert.AreEqual(1f, sun.shadowStrength, Tolerance);
            Assert.AreSame(sun, RenderSettings.sun, "RenderSettings.sun is not the Sun");
        }

        [UnityTest]
        public IEnumerator TheSkyAndAmbientLightFollowRules312And313()
        {
            yield return _player.Load();
            var sky = RenderSettings.skybox;
            Assert.IsNotNull(sky, "no skybox");
            Assert.AreEqual("Sky", sky.name);
            Assert.AreEqual("Skybox/Procedural", sky.shader.name);
            Assert.AreEqual(2f, sky.GetFloat("_SunDisk"), Tolerance, "sun disc is not high quality");
            Assert.AreEqual(0.04f, sky.GetFloat("_SunSize"), Tolerance);
            Assert.AreEqual(0.9f, sky.GetFloat("_AtmosphereThickness"), Tolerance);
            Assert.AreEqual(1.2f, sky.GetFloat("_Exposure"), Tolerance);

            Assert.AreEqual(AmbientMode.Trilight, RenderSettings.ambientMode);
            AssertColor(Hex(0x5A6E85), RenderSettings.ambientSkyColor, "ambient sky");
            AssertColor(Hex(0x4A4740), RenderSettings.ambientEquatorColor, "ambient equator");
            AssertColor(Hex(0x2B2620), RenderSettings.ambientGroundColor, "ambient ground");
            Assert.AreEqual(DefaultReflectionMode.Skybox, RenderSettings.defaultReflectionMode);
        }

        [UnityTest]
        public IEnumerator EveryWallAndCeilingCastsShadows()
        {
            yield return _player.Load();
            var room = SceneManager.GetActiveScene().GetRootGameObjects().Single(go => go.name == "Room");
            foreach (var name in new[] { "Ceiling", "NorthCeiling", "WallSouth", "WallEast", "WallNorthMiddle", "LintelWest", "NorthWallEast" })
            {
                Assert.IsNotNull(room.transform.Find(name), $"Room has no {name}");
            }

            var renderers = room.GetComponentsInChildren<MeshRenderer>(true);
            Assert.Greater(renderers.Length, 0);
            foreach (var renderer in renderers)
            {
                var expected = renderer.name == "Pane" ? ShadowCastingMode.Off : ShadowCastingMode.On;
                Assert.AreEqual(expected, renderer.shadowCastingMode, $"{renderer.transform.parent.name}/{renderer.name}");
            }
        }

        [UnityTest]
        public IEnumerator SunlightPassesEachWindowAndStopsAtTheWallBesideIt()
        {
            yield return _player.Load();
            var toSun = -LightAt("Lighting/Sun").transform.forward;
            foreach (var window in Windows)
            {
                // The center mullion splits each window; the rays go through the middle of the two halves, a quarter width either side.
                foreach (var side in new[] { -0.25f, 0.25f })
                {
                    var point = window.Center + (window.Along * (side * window.Width));
                    var blocker = FirstShadowCaster(point - (toSun * RayBackoff), toSun);
                    Assert.IsNull(blocker, $"{window.Name}: sunlight is blocked by {(blocker == null ? string.Empty : blocker.name)}");
                }

                var beside = window.Center - (window.Along * ((window.Width / 2f) + 1f));
                var wall = FirstShadowCaster(beside - (toSun * RayBackoff), toSun);
                Assert.IsNotNull(wall, $"{window.Name}: the ray beside the window reaches the sky");
                Assert.AreEqual(window.Wall, wall!.transform.parent.name, $"{window.Name}: the ray beside the window hit {wall.name}");
            }
        }

        [UnityTest]
        public IEnumerator EachWindowOpeningBlocksThePlayer()
        {
            yield return _player.Load();
            var controller = _player.Motor.GetComponent<CharacterController>();
            Assert.IsNotNull(controller, "the player has no CharacterController");
            var playerLayer = controller.gameObject.layer;
            var mask = CollisionMask(playerLayer);
            foreach (var window in Windows)
            {
                var opening = GameObject.Find($"Room/{window.Wall}/{window.Name}/Opening");
                Assert.IsNotNull(opening, $"{window.Name} has no Opening");
                Assert.AreEqual(LayerMask.NameToLayer("Environment"), opening.layer, window.Name);
                Assert.IsNull(opening.GetComponent<Renderer>(), $"{window.Name}: the opening is visible");
                Assert.IsFalse(Physics.GetIgnoreLayerCollision(playerLayer, opening.layer), $"{window.Name}: the player ignores the opening's layer");
                var box = opening.GetComponent<BoxCollider>();
                Assert.IsNotNull(box, $"{window.Name}: the opening has no BoxCollider");
                Assert.IsFalse(box.isTrigger, $"{window.Name}: the opening is a trigger");

                var expectedSize = Abs(window.Along * window.Width) + (Vector3.up * window.Height) + Abs(window.Inward * 0.5f);
                AssertVector(window.Center, box.bounds.center, $"{window.Name} opening center");
                AssertVector(expectedSize, box.bounds.size, $"{window.Name} opening size");

                var pane = GameObject.Find($"Room/{window.Wall}/{window.Name}/Pane");
                Assert.IsNotNull(pane, $"{window.Name} has no Pane");
                Assert.IsNull(pane.GetComponent<Collider>(), $"{window.Name}: the pane has a collider");
                Assert.AreEqual(ShadowCastingMode.Off, pane.GetComponent<Renderer>().shadowCastingMode, $"{window.Name}: the pane casts a shadow");

                var origin = window.Center + (window.Inward * 1f);
                Assert.IsTrue(Physics.SphereCast(origin, controller.radius, -window.Inward, out var hit, 2f, mask, QueryTriggerInteraction.Ignore), $"{window.Name}: nothing stops the player");
                Assert.AreSame(box, hit.collider, $"{window.Name}: the player is stopped by {hit.collider.name}");
            }
        }

        [UnityTest]
        public IEnumerator AJumpingPlayerCannotLeaveThroughTheWestWindow()
        {
            yield return _player.Load();
            yield return _player.Settle(new Vector3(-13f, 0f, -4.5f));
            _player.Look.LookAt(new Vector3(-15.25f, 1.7f, -4.5f));
            yield return null;

            Press(_keyboard.wKey);
            yield return PlayerTestSupport.Hold(0.25f, _ => { });
            Press(_keyboard.spaceKey);
            yield return null;
            Release(_keyboard.spaceKey);
            yield return PlayerTestSupport.Hold(0.6f, _ => { });
            Press(_keyboard.spaceKey);
            yield return null;
            Release(_keyboard.spaceKey);
            yield return PlayerTestSupport.Hold(1.2f, _ => { });
            Release(_keyboard.wKey);
            yield return PlayerTestSupport.Hold(0.5f, _ => { });

            var position = _player.Motor.transform.position;
            Assert.Less(position.x, -14f, $"the player never reached the west wall: {position}");
            Assert.Greater(position.x, -15f, $"the player went through the west window: {position}");
        }

        // LIGHT-2: indoor lights.

        [UnityTest]
        public IEnumerator TheFiveIndoorKindsHaveTheirLights()
        {
            yield return _player.Load();
            var index = 1;
            foreach (var z in new[] { -5f, 5f })
            {
                foreach (var x in new[] { -8f, 0f, 8f })
                {
                    var name = $"Downlight{index++:00}";
                    var spot = AssertFixture(name, new Vector3(x, 3.98f, z), LightType.Spot, 6f, 4f, LightShadows.None);
                    Assert.AreEqual(100f, spot.spotAngle, Tolerance, name);
                    Assert.AreEqual(60f, spot.innerSpotAngle, Tolerance, name);
                    Assert.Greater(Vector3.Dot(spot.transform.forward, Vector3.down), 0.999f, $"{name} does not point down");
                }
            }

            AssertFixture("CeilingFan", new Vector3(0f, 3.55f, 0f), LightType.Point, 9f, 3f, LightShadows.Soft);
            AssertFixture("Chandelier", new Vector3(0f, 3.2f, 17.5f), LightType.Point, 10f, 3.5f, LightShadows.Soft);
            var floorLamp = AssertFixture("FloorLamp", new Vector3(-3.7f, 0f, 23.9f), LightType.Point, 4f, 1.6f, LightShadows.None);
            Assert.AreEqual(1.4f, floorLamp.transform.position.y, Tolerance, "FloorLamp light height");
            var tableLamp = AssertFixture("TableLamp", new Vector3(9.75f, 1.0f, 19f), LightType.Point, 3.5f, 1.2f, LightShadows.None);
            Assert.AreEqual(1.35f, tableLamp.transform.position.y, Tolerance, "TableLamp light height");

            var lighting = GameObject.Find("Lighting");
            Assert.AreEqual(0, lighting.GetComponentsInChildren<Collider>(true).Length, "a light fixture has a collider");
        }

        [UnityTest]
        public IEnumerator EveryLightStaysTheSameForThreeSeconds()
        {
            yield return _player.Load();
            var lights = SceneManager.GetActiveScene().GetRootGameObjects().SelectMany(go => go.GetComponentsInChildren<Light>(true)).ToArray();
            Assert.GreaterOrEqual(lights.Length, 11, "expected the sun and ten indoor lights");
            var before = lights.Select(l => (l.enabled, l.intensity, l.color)).ToList();

            yield return PlayerTestSupport.Hold(3f, _ => { });

            for (var i = 0; i < lights.Length; i++)
            {
                var name = lights[i].transform.parent == null ? lights[i].name : $"{lights[i].transform.parent.name}/{lights[i].name}";
                Assert.AreEqual(before[i].enabled, lights[i].enabled, $"{name} enabled");
                Assert.AreEqual(before[i].intensity, lights[i].intensity, $"{name} intensity");
                Assert.AreEqual(before[i].color, lights[i].color, $"{name} color");
            }
        }

        // LIGHT-1 rule 3.4.3: the post-processing Volume. The tests assembly has no URP reference, so the Volume and camera data are read by name.

        [UnityTest]
        public IEnumerator AGlobalVolumeAppliesThePlaygroundProfileAndTheCameraRendersIt()
        {
            yield return _player.Load();
            var volumeObject = GameObject.Find("Lighting/Volume");
            Assert.IsNotNull(volumeObject, "the playground has no Lighting/Volume");
            var volume = volumeObject.GetComponents<Component>().FirstOrDefault(c => c.GetType().Name == "Volume");
            Assert.IsNotNull(volume, "Lighting/Volume has no Volume component");
            Assert.AreEqual(true, Property(volume!, "isGlobal"), "the Volume is global");
            var profile = Property(volume!, "sharedProfile") as Object;
            Assert.IsNotNull(profile, "the Volume has no profile");
            Assert.AreEqual("PlaygroundVolume", profile!.name, "the Volume's profile");

            var camera = Camera.main;
            Assert.IsNotNull(camera, "the player has no main camera");
            var cameraData = camera!.GetComponents<Component>().FirstOrDefault(c => c.GetType().Name == "UniversalAdditionalCameraData");
            Assert.IsNotNull(cameraData, "the camera has no UniversalAdditionalCameraData");
            Assert.AreEqual(true, Property(cameraData!, "renderPostProcessing"), "the camera renders post-processing");
        }

        private static object? Property(Component component, string name)
        {
            var type = component.GetType();
            var property = type.GetProperty(name);
            if (property != null)
            {
                return property.GetValue(component);
            }

            var field = type.GetField(name);
            Assert.IsNotNull(field, $"{type.Name} has no {name}");
            return field!.GetValue(component);
        }

        private static Light LightAt(string path)
        {
            var found = GameObject.Find(path);
            Assert.IsNotNull(found, $"the playground has no {path}");
            var light = found.GetComponent<Light>();
            Assert.IsNotNull(light, $"{path} has no Light");
            return light;
        }

        /// <summary>Checks a fixture's root position, that it glows, and its child light; returns the light.</summary>
        private static Light AssertFixture(string name, Vector3 position, LightType type, float range, float intensity, LightShadows shadows)
        {
            var fixture = GameObject.Find("Lighting/" + name);
            Assert.IsNotNull(fixture, $"the playground has no Lighting/{name}");
            AssertVector(position, fixture.transform.position, $"{name} position");
            Assert.IsTrue(
                fixture.GetComponentsInChildren<Renderer>(true).Any(r => r.sharedMaterial != null && r.sharedMaterial.name == "Emissive"),
                $"{name} has no Emissive part");

            var light = fixture.GetComponentInChildren<Light>(true);
            Assert.IsNotNull(light, $"{name} has no Light");
            Assert.AreEqual(type, light.type, $"{name} type");
            Assert.AreEqual(range, light.range, Tolerance, $"{name} range");
            Assert.AreEqual(intensity, light.intensity, Tolerance, $"{name} intensity");
            Assert.AreEqual(shadows, light.shadows, $"{name} shadows");
            Assert.IsTrue(light.enabled, $"{name} is off");
            AssertColor(Hex(0xFFD9A8), light.color, name);
            return light;
        }

        /// <summary>
        /// The nearest collider on the ray whose object renders and casts a shadow, or null when the ray reaches the sky. Colliders
        /// without a casting renderer (the window openings, the furniture roots) block the player but not light, so they are skipped.
        /// </summary>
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

        /// <summary>Every layer the physics matrix lets <paramref name="layer"/> collide with.</summary>
        private static int CollisionMask(int layer)
        {
            var mask = 0;
            for (var other = 0; other < 32; other++)
            {
                if (!Physics.GetIgnoreLayerCollision(layer, other))
                {
                    mask |= 1 << other;
                }
            }

            return mask;
        }

        private static Vector3 Abs(Vector3 v) => new Vector3(Mathf.Abs(v.x), Mathf.Abs(v.y), Mathf.Abs(v.z));

        private static void AssertVector(Vector3 expected, Vector3 actual, string what)
        {
            Assert.AreEqual(expected.x, actual.x, Tolerance, $"{what} x");
            Assert.AreEqual(expected.y, actual.y, Tolerance, $"{what} y");
            Assert.AreEqual(expected.z, actual.z, Tolerance, $"{what} z");
        }

        private static void AssertColor(Color expected, Color actual, string what)
        {
            Assert.AreEqual(expected.r, actual.r, ColorTolerance, $"{what} red");
            Assert.AreEqual(expected.g, actual.g, ColorTolerance, $"{what} green");
            Assert.AreEqual(expected.b, actual.b, ColorTolerance, $"{what} blue");
        }

        private static Color Hex(int rgb) =>
            new Color32((byte)((rgb >> 16) & 0xFF), (byte)((rgb >> 8) & 0xFF), (byte)(rgb & 0xFF), 0xFF);
    }
}
