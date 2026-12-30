using System.Collections;
using Golden.Runtime.Hud;
using Golden.Runtime.Interaction;
using Golden.Runtime.Tests.Player;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.TestTools;

namespace Golden.Runtime.Tests.Interaction
{
    /// <summary>docs/specs/03-interaction.md section 8. Test stations are built in front of the player's camera in an empty part of the playground.</summary>
    public sealed class InteractionTests : InputTestFixture
    {
        private static Vector3 TestSpot => new Vector3(8f, 0f, -6f);

        private Keyboard _keyboard = null!;
        private PlayerTestSupport _player = new PlayerTestSupport();
        private InteractionScanner _scanner = null!;
        private HudController _hud = null!;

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

        private IEnumerator Load()
        {
            yield return _player.Load();
            yield return _player.Settle(TestSpot);
            _player.Motor.transform.rotation = Quaternion.identity;
            _scanner = _player.Motor.GetComponent<InteractionScanner>();
            Assert.IsNotNull(_scanner, "the player has no InteractionScanner");
            _hud = Object.FindAnyObjectByType<HudController>();
            Assert.IsNotNull(_hud, "the playground has no Hud");
            yield return null;
        }

        private static IEnumerator Frames(int count)
        {
            for (var i = 0; i < count; i++)
            {
                yield return null;
            }
        }

        /// <summary>A 0.5 m cube centered <paramref name="distance"/> meters along the camera's view.</summary>
        private GameObject Cube(string name, float distance, int layer)
        {
            var view = _player.Look.ViewCamera.transform;
            var cube = GameObject.CreatePrimitive(PrimitiveType.Cube);
            cube.name = name;
            cube.layer = layer;
            cube.transform.localScale = Vector3.one * 0.5f;
            cube.transform.position = view.position + (view.forward * distance);
            Physics.SyncTransforms();
            return cube;
        }

        private TestInteractable Station(float distance)
        {
            var cube = Cube("TestStation", distance, InteractionScanner.StationLayer);
            cube.AddComponent<InteractableHighlight>().Configure(new[] { cube.GetComponent<Renderer>() });
            return cube.AddComponent<TestInteractable>();
        }

        private static bool Highlighted(TestInteractable station) => station.GetComponent<InteractableHighlight>().IsHighlighted;

        [UnityTest]
        public IEnumerator AStationWithinReachIsFocusedAndHighlighted()
        {
            yield return Load();
            var changes = 0;
            _scanner.FocusChanged += _ => changes++;
            var station = Station(2.0f);
            yield return Frames(2);

            Assert.AreSame(station, _scanner.Focused);
            Assert.IsTrue(Highlighted(station));
            Assert.IsTrue(station.GetComponent<Renderer>().HasPropertyBlock());
            Assert.AreEqual(1, changes);
            Assert.AreEqual("E  Test", _hud.PromptText);
            Assert.IsTrue(_hud.PromptUsable);
        }

        [UnityTest]
        public IEnumerator AStationBeyondReachIsNotFocused()
        {
            yield return Load();
            var station = Station(3.0f);
            yield return Frames(2);

            Assert.IsNull(_scanner.Focused);
            Assert.IsFalse(Highlighted(station));
            Assert.IsNull(_hud.PromptText);
        }

        [UnityTest]
        public IEnumerator AnEnvironmentWallBlocksAStation()
        {
            yield return Load();
            Cube("TestWall", 1.0f, InteractionScanner.EnvironmentLayer);
            var station = Station(2.0f);
            yield return Frames(2);

            Assert.IsNull(_scanner.Focused);
            Assert.IsFalse(Highlighted(station));
        }

        [UnityTest]
        public IEnumerator OfTwoStationsInLineTheNearerIsFocused()
        {
            yield return Load();
            var near = Station(1.5f);
            var far = Station(2.2f);
            yield return Frames(2);

            Assert.AreSame(near, _scanner.Focused);
            Assert.IsTrue(Highlighted(near));
            Assert.IsFalse(Highlighted(far));
        }

        [UnityTest]
        public IEnumerator OnePressInteractsOnceAndHoldingDoesNotRepeat()
        {
            yield return Load();
            var station = Station(2.0f);
            yield return Frames(2);
            Assert.AreSame(station, _scanner.Focused);

            Press(_keyboard.eKey);
            yield return null;
            Assert.AreEqual(1, station.InteractCount);

            yield return Frames(30);
            Release(_keyboard.eKey);
            yield return null;
            Assert.AreEqual(1, station.InteractCount);
        }

        [UnityTest]
        public IEnumerator AnUnusableStationShowsItsReasonAndIgnoresE()
        {
            yield return Load();
            var station = Station(2.0f);
            station.Usable = false;
            station.Reason = "Nothing to do";
            yield return Frames(2);

            Assert.AreSame(station, _scanner.Focused);
            Assert.AreEqual("Nothing to do", _hud.PromptText);
            Assert.IsFalse(_hud.PromptUsable);

            Press(_keyboard.eKey);
            yield return null;
            Release(_keyboard.eKey);
            yield return null;
            Assert.AreEqual(0, station.InteractCount);
        }

        [UnityTest]
        public IEnumerator WhilePausedNothingIsFocusedAndThePromptIsHidden()
        {
            yield return Load();
            var station = Station(2.0f);
            yield return Frames(2);
            Assert.AreSame(station, _scanner.Focused);

            _player.Session.Paused = true;
            yield return Frames(2);

            Assert.IsNull(_scanner.Focused);
            Assert.IsFalse(Highlighted(station));
            Assert.IsNull(_hud.PromptText);
            _player.Session.Paused = false;
        }

        [UnityTest]
        public IEnumerator TurningAwayClearsTheHighlight()
        {
            yield return Load();
            var station = Station(2.0f);
            yield return Frames(2);
            Assert.IsTrue(Highlighted(station));

            _player.Motor.transform.rotation = Quaternion.Euler(0f, 180f, 0f);
            yield return Frames(2);

            Assert.IsNull(_scanner.Focused);
            Assert.IsFalse(Highlighted(station));
            Assert.IsFalse(station.GetComponent<Renderer>().HasPropertyBlock());
            Assert.IsNull(_hud.PromptText);
        }
    }
}
