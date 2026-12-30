using System.Collections;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.TestTools;

namespace Golden.Runtime.Tests.Player
{
    /// <summary>docs/specs/02-player-controller.md section 8: sprinting and jumping.</summary>
    public sealed class PlayerJumpTests : InputTestFixture
    {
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

        private Vector3 Position => _player.Motor.transform.position;

        private IEnumerator Frames(int count)
        {
            for (var i = 0; i < count; i++)
            {
                yield return null;
            }
        }

        [UnityTest]
        public IEnumerator SprintMovesTheSprintDistance()
        {
            yield return _player.Load();
            yield return _player.Settle(new Vector3(0f, 0f, -8f));
            var start = Position.z;
            Press(_keyboard.leftShiftKey);
            Press(_keyboard.wKey);
            var elapsed = 0f;
            yield return PlayerTestSupport.Hold(1f, t => elapsed = t);
            var distance = Position.z - start;
            Release(_keyboard.wKey);
            Release(_keyboard.leftShiftKey);
            Assert.AreEqual(PlayerTestSupport.FromRest(4.5f * 1.6f, 40f, elapsed), distance, Tolerance);
        }

        [UnityTest]
        public IEnumerator WalkingClimbsTheSteps()
        {
            yield return _player.Load();
            yield return _player.Settle(new Vector3(13f, 0f, -7.5f));
            Press(_keyboard.wKey);
            yield return PlayerTestSupport.Hold(0.9f, _ => { });
            Release(_keyboard.wKey);
            yield return Frames(10);
            Assert.AreEqual(1f, Position.y, 0.1f, $"stopped at {Position}");
            Assert.IsTrue(_player.Motor.IsGrounded);
        }

        [UnityTest]
        public IEnumerator RunningJumpLandsOnBoxLow()
        {
            yield return _player.Load();
            yield return _player.Settle(new Vector3(10f, 0f, -3f));
            Press(_keyboard.dKey);
            yield return PlayerTestSupport.Hold(0.35f, _ => { });
            Press(_keyboard.spaceKey);
            yield return null;
            Release(_keyboard.spaceKey);
            yield return PlayerTestSupport.Hold(0.35f, _ => { });
            Release(_keyboard.dKey);
            yield return PlayerTestSupport.Hold(0.5f, _ => { });
            Assert.AreEqual(1f, Position.y, 0.1f, $"landed at {Position}");
            Assert.That(Position.x, Is.InRange(12.4f, 13.6f));
        }

        [UnityTest]
        public IEnumerator BoxHighCannotBeClimbed()
        {
            yield return _player.Load();
            yield return _player.Settle(new Vector3(10f, 0f, -1.2f));
            Press(_keyboard.dKey);
            yield return PlayerTestSupport.Hold(0.35f, _ => { });
            Press(_keyboard.spaceKey);
            yield return null;
            Release(_keyboard.spaceKey);
            yield return PlayerTestSupport.Hold(0.6f, _ => { });
            Release(_keyboard.dKey);
            yield return PlayerTestSupport.Hold(0.5f, _ => { });
            Assert.Less(Position.y, 0.1f, $"ended at {Position}");
            Assert.Less(Position.x, 12.4f);
        }

        [UnityTest]
        public IEnumerator JumpInTheCoyoteWindowAfterWalkingOffBoxLow()
        {
            yield return _player.Load();
            yield return _player.Settle(new Vector3(13f, 1.05f, -3f));
            Press(_keyboard.dKey);
            var waited = 0f;
            while (waited < 2f && _player.Motor.IsGrounded)
            {
                yield return null;
                waited += Time.deltaTime;
            }

            Assert.IsFalse(_player.Motor.IsGrounded, "never walked off BoxLow");
            Press(_keyboard.spaceKey);
            yield return null;
            Release(_keyboard.spaceKey);
            Release(_keyboard.dKey);
            Assert.Greater(_player.Motor.Velocity.y, 0f, "the coyote jump did not start");
        }
    }
}
