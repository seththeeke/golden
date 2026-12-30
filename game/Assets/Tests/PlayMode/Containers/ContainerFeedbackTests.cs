using System.Collections;
using System.Linq;
using Golden.Runtime.Hud;
using Golden.Runtime.Tests.Player;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.TestTools;

namespace Golden.Runtime.Tests.Containers
{
    /// <summary>docs/specs/06-container.md section 8: container feedback.</summary>
    public sealed class ContainerFeedbackTests : InputTestFixture
    {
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

        private static string[] Messages() => Object.FindAnyObjectByType<HudController>().Messages.Select(m => m.Text).ToArray();

        [UnityTest]
        public IEnumerator DevFillShowsContainerFull()
        {
            yield return _player.Load();
            _player.Session.Container.DevFill();
            yield return null;
            CollectionAssert.Contains(Messages(), "Container full. Empty it at the bin.");
        }

        [UnityTest]
        public IEnumerator SeventySixShowsSeventyFivePercent()
        {
            yield return _player.Load();
            _player.Session.Container.Add(76);
            yield return null;
            CollectionAssert.AreEqual(new[] { "Container 75% full." }, Messages());
        }

        [UnityTest]
        public IEnumerator AFullContainerDoesNotSlowThePlayer()
        {
            yield return _player.Load();
            var empty = 0f;
            var full = 0f;
            for (var pass = 0; pass < 2; pass++)
            {
                if (pass == 1)
                {
                    _player.Session.Container.DevFill();
                }

                yield return _player.Settle(new Vector3(10f, 0f, 4f));
                _player.Motor.transform.rotation = Quaternion.identity;
                var start = _player.Motor.transform.position;
                Press(_keyboard.wKey);
                yield return PlayerTestSupport.Hold(1f, _ => { });
                Release(_keyboard.wKey);
                var moved = Vector3.Distance(start, _player.Motor.transform.position);
                if (pass == 0)
                {
                    empty = moved;
                }
                else
                {
                    full = moved;
                }
            }

            Assert.AreEqual(empty, full, 0.01f);
        }
    }
}
