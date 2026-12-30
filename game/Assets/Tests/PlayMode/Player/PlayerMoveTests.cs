using System.Collections;
using Golden.Core.Stats;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.TestTools;

namespace Golden.Runtime.Tests.Player
{
    /// <summary>docs/specs/02-player-controller.md section 8: walking.</summary>
    public sealed class PlayerMoveTests : InputTestFixture
    {
        private const float Acceleration = 40f;
        private const float Tolerance = 0.15f;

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
            base.TearDown();
        }

        private IEnumerator WalkForward(float seconds, System.Action<float, float> result)
        {
            var start = _player.Motor.transform.position.z;
            Press(_keyboard.wKey);
            var elapsed = 0f;
            yield return PlayerTestSupport.Hold(seconds, t => elapsed = t);
            var distance = _player.Motor.transform.position.z - start;
            Release(_keyboard.wKey);
            result(distance, elapsed);
        }

        [UnityTest]
        public IEnumerator HoldingWMovesTheAcceleratedDistance()
        {
            yield return _player.Load();
            yield return _player.Settle(new Vector3(0f, 0f, -8f));
            var distance = 0f;
            var elapsed = 0f;
            yield return WalkForward(1f, (d, t) => (distance, elapsed) = (d, t));
            Assert.AreEqual(PlayerTestSupport.FromRest(4.5f, Acceleration, elapsed), distance, Tolerance);
        }

        [UnityTest]
        public IEnumerator WallNorthStopsThePlayer()
        {
            yield return _player.Load();
            yield return _player.Settle(new Vector3(0f, 0f, 8f));
            yield return WalkForward(1.5f, (_, _) => { });
            var z = _player.Motor.transform.position.z;
            Assert.That(z, Is.InRange(9.5f, 10f - 0.35f));
        }

        [UnityTest]
        public IEnumerator MoveSpeedModifierChangesGroundSpeed()
        {
            yield return _player.Load();
            _player.Session.Stats.AddSource(new PercentModifier(StatId.MOVE_SPEED, 1.0));
            yield return _player.Settle(new Vector3(0f, 0f, -8f));
            var distance = 0f;
            var elapsed = 0f;
            yield return WalkForward(1f, (d, t) => (distance, elapsed) = (d, t));
            Assert.AreEqual(PlayerTestSupport.FromRest(9f, Acceleration, elapsed), distance, Tolerance);
        }

        [UnityTest]
        public IEnumerator MouseTurnsTheBodyAndPitchesTheCamera()
        {
            yield return _player.Load();
            var mouse = Mouse.current;
            var yaw = _player.Motor.transform.eulerAngles.y;
            Set(mouse.delta, new Vector2(100f, 50f));
            yield return null;
            Set(mouse.delta, Vector2.zero);
            yield return null;
            var sensitivity = (float)_player.Session.Definition.Player.LookSensitivityDegreesPerCount;
            Assert.AreEqual(Mathf.Repeat(yaw + (100f * sensitivity), 360f), _player.Motor.transform.eulerAngles.y, 0.5f);
            Assert.AreEqual(-50f * sensitivity, _player.Look.Pitch, 0.5f);
        }
    }
}
