using System.Collections;
using Golden.Runtime.Player;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.Controls;
using UnityEngine.TestTools;

namespace Golden.Runtime.Tests.Player
{
    /// <summary>docs/specs/02-player-controller.md section 8: looking with the arrow keys (rule 3.4.3).</summary>
    public sealed class KeyLookTests : InputTestFixture
    {
        private const float DegreesPerSecond = 120f;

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
            Time.timeScale = 1f;
            base.TearDown();
        }

        private float Yaw => _player.Motor.transform.eulerAngles.y;

        private IEnumerator HoldKey(KeyControl key, float seconds, System.Action<float> elapsed)
        {
            Press(key);
            yield return PlayerTestSupport.Hold(seconds, elapsed);
            Release(key);
            yield return null;
        }

        [UnityTest]
        public IEnumerator TheConfiguredRateIs120DegreesPerSecond()
        {
            yield return _player.Load();
            Assert.AreEqual(DegreesPerSecond, _player.Session.Definition.Player.KeyLookDegreesPerSecond, 1e-9);
        }

        [UnityTest]
        public IEnumerator HoldingRightTurnsYawAt120DegreesPerSecond()
        {
            yield return _player.Load();
            var start = Yaw;
            var elapsed = 0f;
            yield return HoldKey(_keyboard.rightArrowKey, 1f, t => elapsed = t);
            Assert.AreEqual(Mathf.Repeat(start + (DegreesPerSecond * elapsed), 360f), Yaw, 1f);
            Assert.AreEqual(0f, _player.Look.Pitch, 0.01f, "Right changed the pitch");
        }

        [UnityTest]
        public IEnumerator HoldingLeftTurnsTheOtherWay()
        {
            yield return _player.Load();
            var start = Yaw;
            var elapsed = 0f;
            yield return HoldKey(_keyboard.leftArrowKey, 0.5f, t => elapsed = t);
            Assert.AreEqual(Mathf.Repeat(start - (DegreesPerSecond * elapsed), 360f), Yaw, 1f);
        }

        [UnityTest]
        public IEnumerator UpRaisesTheView()
        {
            yield return _player.Load();
            var elapsed = 0f;
            yield return HoldKey(_keyboard.upArrowKey, 0.25f, t => elapsed = t);
            Assert.AreEqual(-DegreesPerSecond * elapsed, _player.Look.Pitch, 1f);
            Assert.Less(_player.Look.Pitch, 0f, "Up did not raise the view");
        }

        [UnityTest]
        public IEnumerator DownPastTheLimitStopsAt85()
        {
            yield return _player.Load();
            yield return HoldKey(_keyboard.downArrowKey, 1f, _ => { });
            Assert.AreEqual(85f, _player.Look.Pitch, 0.01f);
        }

        [UnityTest]
        public IEnumerator MouseAndArrowsAddTogether()
        {
            yield return _player.Load();
            var start = Yaw;
            var sensitivity = (float)_player.Session.Definition.Player.LookSensitivityDegreesPerCount;
            Press(_keyboard.rightArrowKey);
            Set(Mouse.current.delta, new Vector2(100f, 0f));
            yield return null;
            var frame = Time.deltaTime;
            Set(Mouse.current.delta, Vector2.zero);
            Release(_keyboard.rightArrowKey);
            yield return null;
            Assert.AreEqual(Mathf.Repeat(start + (100f * sensitivity) + (DegreesPerSecond * frame), 360f), Yaw, 0.5f);
        }

        [UnityTest]
        public IEnumerator ArrowsDoNothingWhilePaused()
        {
            yield return _player.Load();
            var pause = Object.FindAnyObjectByType<PauseController>();
            Assert.IsNotNull(pause, "the playground has no PauseController");
            pause.Pause();
            var start = Yaw;
            Press(_keyboard.rightArrowKey);
            Press(_keyboard.upArrowKey);
            for (var i = 0; i < 30; i++)
            {
                yield return null;
            }

            Release(_keyboard.rightArrowKey);
            Release(_keyboard.upArrowKey);
            yield return null;
            Assert.AreEqual(start, Yaw, 0.01f);
            Assert.AreEqual(0f, _player.Look.Pitch, 0.01f);
            pause.Resume();
        }
    }
}
