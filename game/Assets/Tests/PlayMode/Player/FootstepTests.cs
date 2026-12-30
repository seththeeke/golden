using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using Golden.Core.Shell;
using Golden.Presentation.Audio;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.TestTools;

namespace Golden.Runtime.Tests.Player
{
    /// <summary>docs/specs/12-audio-feedback.md section 8: footsteps, jumps and landings.</summary>
    public sealed class FootstepTests : InputTestFixture
    {
        private static Vector3 OpenFloor => new Vector3(8f, 0f, -8f);

        private Keyboard _keyboard = null!;
        private PlayerTestSupport _player = new PlayerTestSupport();
        private readonly List<IDisposable> _subscriptions = new List<IDisposable>();
        private readonly List<double> _landings = new List<double>();
        private int _steps;
        private int _jumps;

        public override void Setup()
        {
            base.Setup();
            _keyboard = InputSystem.AddDevice<Keyboard>();
            InputSystem.AddDevice<Mouse>();
            _player = new PlayerTestSupport();
            _steps = 0;
            _jumps = 0;
            _landings.Clear();
        }

        public override void TearDown()
        {
            foreach (var subscription in _subscriptions)
            {
                subscription.Dispose();
            }

            _subscriptions.Clear();
            PlayerTestSupport.RestoreTime();
            base.TearDown();
        }

        /// <summary>Settles at <paramref name="position"/>, then starts counting the shell events.</summary>
        private IEnumerator LoadAt(Vector3 position)
        {
            yield return _player.Load();
            yield return _player.Settle(position);
            var events = _player.Session.Events;
            _subscriptions.Add(events.Subscribe<PlayerStepped>(_ => _steps++));
            _subscriptions.Add(events.Subscribe<PlayerJumped>(_ => _jumps++));
            _subscriptions.Add(events.Subscribe<PlayerLanded>(landed => _landings.Add(landed.FallMeters)));
        }

        private IEnumerator StepsForward(float seconds, bool sprint, Action<int> result)
        {
            if (sprint)
            {
                Press(_keyboard.leftShiftKey);
            }

            Press(_keyboard.wKey);
            yield return PlayerTestSupport.Hold(seconds, _ => { });
            var steps = _steps;
            Release(_keyboard.wKey);
            if (sprint)
            {
                Release(_keyboard.leftShiftKey);
            }

            result(steps);
        }

        [UnityTest]
        public IEnumerator WalkingForTwoSecondsTakesFiveOrSixSteps()
        {
            yield return LoadAt(OpenFloor);
            var steps = 0;
            yield return StepsForward(2f, false, s => steps = s);
            Assert.That(steps, Is.InRange(5, 6));
        }

        [UnityTest]
        public IEnumerator SprintingForTwoSecondsTakesMoreSteps()
        {
            yield return LoadAt(OpenFloor);
            var steps = 0;
            yield return StepsForward(2f, true, s => steps = s);
            Assert.Greater(steps, 6);
        }

        [UnityTest]
        public IEnumerator AJumpPublishesPlayerJumped()
        {
            yield return LoadAt(OpenFloor);
            Press(_keyboard.spaceKey);
            yield return null;
            Release(_keyboard.spaceKey);
            yield return null;
            Assert.AreEqual(1, _jumps);
            yield return PlayerTestSupport.Hold(1f, _ => { });
            Assert.AreEqual(1, _landings.Count, "the jump did not land once");
            Assert.AreEqual(0, _steps, "a standing jump took a step");
        }

        [UnityTest]
        public IEnumerator LandingFromBoxLowFallsAboutOneMetreAndPlaysLand()
        {
            yield return LoadAt(new Vector3(13f, 1.05f, -3f));
            var audio = UnityEngine.Object.FindAnyObjectByType<AudioCuePlayer>();
            Assert.IsNotNull(audio, "the playground has no AudioCuePlayer");
            audio.ClearHistory();
            Press(_keyboard.dKey);
            var waited = 0f;
            while (waited < 2f && _player.Motor.IsGrounded)
            {
                yield return null;
                waited += Time.deltaTime;
            }

            Release(_keyboard.dKey);
            Assert.IsFalse(_player.Motor.IsGrounded, "never walked off BoxLow");
            waited = 0f;
            while (waited < 2f && !(_player.Motor.IsGrounded && _player.Motor.transform.position.y < 0.1f))
            {
                yield return null;
                waited += Time.deltaTime;
            }

            Assert.IsNotEmpty(_landings, "never landed");
            Assert.AreEqual(1.0, _landings.Max(), 0.15);
            CollectionAssert.Contains(audio.History, AudioCueId.LAND);
            Assert.AreEqual(0, _jumps);
        }

        [UnityTest]
        public IEnumerator StandingStillPublishesNothing()
        {
            yield return LoadAt(OpenFloor);
            yield return PlayerTestSupport.Hold(1f, _ => { });
            Assert.AreEqual(0, _steps);
            Assert.AreEqual(0, _jumps);
            CollectionAssert.IsEmpty(_landings);
        }

        [UnityTest]
        public IEnumerator TheFirstStepComesAfterAFullStrideAndPlaysAFootstep()
        {
            yield return LoadAt(OpenFloor);
            var audio = UnityEngine.Object.FindAnyObjectByType<AudioCuePlayer>();
            Assert.IsNotNull(audio, "the playground has no AudioCuePlayer");
            audio.ClearHistory();
            var start = _player.Motor.transform.position;
            Press(_keyboard.wKey);
            var waited = 0f;
            while (waited < 2f && _steps == 0)
            {
                yield return null;
                waited += Time.deltaTime;
            }

            var firstStep = Vector3.Distance(start, _player.Motor.transform.position);
            Release(_keyboard.wKey);
            Assert.AreEqual(1.6f, firstStep, 0.2f);
            CollectionAssert.Contains(audio.History, AudioCueId.FOOTSTEP);
            Assert.IsFalse(audio.History.Contains(AudioCueId.LAND), "a settled spawn played a landing");
        }
    }
}
