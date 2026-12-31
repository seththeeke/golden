using System.Collections;
using Golden.Core.Session;
using Golden.Core.Stats;
using Golden.Runtime.Hair;
using Golden.Runtime.Player;
using Golden.Runtime.Root;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace Golden.Runtime.Tests.Player
{
    /// <summary>Loads the playground and finds the player for movement tests.</summary>
    public sealed class PlayerTestSupport
    {
        public PlayerMotor Motor { get; private set; } = null!;
        public PlayerLook Look { get; private set; } = null!;
        public PlayerInputReader Reader { get; private set; } = null!;
        public GameSession Session { get; private set; } = null!;

        /// <summary>Expected distance after holding a direction for <paramref name="seconds"/> from rest: v t - v^2 / (2 a).</summary>
        public static float FromRest(float speed, float acceleration, float seconds) =>
            (speed * seconds) - (speed * speed / (2f * acceleration));

        /// <summary>Every frame of a movement test lasts exactly this long, so results do not depend on the machine's frame rate.</summary>
        public const float FrameSeconds = 1f / 60f;

        public IEnumerator Load() => Load("Playground");

        /// <summary>Loads the scene named <paramref name="scene"/> with hair on and finds its player and session.</summary>
        public IEnumerator Load(string scene) => Load(scene, true);

        /// <summary>Sets <see cref="HairSwitch.Enabled"/> to <paramref name="hair"/>, loads the scene named <paramref name="scene"/> from the Editor's scene list and finds its player and session.</summary>
        public IEnumerator Load(string scene, bool hair)
        {
            HairSwitch.Enabled = hair;
            Time.captureDeltaTime = FrameSeconds;
            yield return SceneManager.LoadSceneAsync(scene, LoadSceneMode.Single);
            yield return null;
            Motor = Object.FindAnyObjectByType<PlayerMotor>();
            Look = Motor.GetComponent<PlayerLook>();
            Reader = Motor.GetComponent<PlayerInputReader>();
            var root = Object.FindAnyObjectByType<GameRoot>();
            Assert.IsNotNull(root.Session, $"the {scene} session did not start");
            Session = root.Session!;
        }

        /// <summary>Teleports to <paramref name="position"/> and waits until the player stands on the ground.</summary>
        public IEnumerator Settle(Vector3 position)
        {
            Motor.Teleport(position);
            var waited = 0f;
            while (waited < 1f && !Motor.IsGrounded)
            {
                yield return null;
                waited += Time.deltaTime;
            }

            yield return Hold(0.1f, _ => { });

            Assert.IsTrue(Motor.IsGrounded, $"not grounded at {position}");
        }

        /// <summary>Returns frame timing to real time and turns hair back on; call from the fixture's TearDown.</summary>
        public static void RestoreTime()
        {
            Time.captureDeltaTime = 0f;
            HairSwitch.Enabled = true;
        }

        /// <summary>Waits until at least <paramref name="seconds"/> of frame time has passed; reports the exact sum.</summary>
        public static IEnumerator Hold(float seconds, System.Action<float> elapsed)
        {
            var t = 0f;
            while (t < seconds)
            {
                yield return null;
                t += Time.deltaTime;
            }

            elapsed(t);
        }
    }

    /// <summary>Adds a fixed percent to one stat.</summary>
    public sealed class PercentModifier : IStatModifierSource
    {
        private readonly StatId _stat;
        private readonly double _percent;

        public PercentModifier(StatId stat, double percent)
        {
            _stat = stat;
            _percent = percent;
        }

        public void Accumulate(StatId stat, ref double percentSum, ref double flatSum)
        {
            if (stat == _stat)
            {
                percentSum += _percent;
            }
        }
    }
}
