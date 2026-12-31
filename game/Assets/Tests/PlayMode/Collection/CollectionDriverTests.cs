using System.Collections;
using Golden.Core.Collection;
using Golden.Runtime.Collection;
using Golden.Runtime.Hud;
using Golden.Runtime.Tests.Player;
using Golden.Runtime.Text;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.TestTools;

namespace Golden.Runtime.Tests.Collection
{
    /// <summary>docs/specs/05-collection-and-equipment.md section 8: the collection driver.</summary>
    public sealed class CollectionDriverTests : InputTestFixture
    {
        private static Vector3 Stand => new Vector3(2f, 0f, -4.5f);

        private static Vector3 PileTop => new Vector3(2f, 0.3f, -3f);

        private Mouse _mouse = null!;
        private Keyboard _keyboard = null!;
        private PlayerTestSupport _player = new PlayerTestSupport();
        private HudController _hud = null!;
        private CollectionDriver _driver = null!;

        public override void Setup()
        {
            base.Setup();
            _keyboard = InputSystem.AddDevice<Keyboard>();
            _mouse = InputSystem.AddDevice<Mouse>();
            _player = new PlayerTestSupport();
        }

        public override void TearDown()
        {
            PlayerTestSupport.RestoreTime();
            base.TearDown();
        }

        private IEnumerator Load(Vector3 lookAt)
        {
            yield return _player.Load();
            yield return _player.Settle(Stand);
            _player.Look.LookAt(lookAt);
            _driver = _player.Motor.GetComponent<CollectionDriver>();
            Assert.IsNotNull(_driver, "the player has no CollectionDriver");
            _hud = Object.FindAnyObjectByType<HudController>();
            yield return null;
            yield return null;
        }

        private IEnumerator Click()
        {
            Press(_mouse.leftButton);
            yield return null;
            Release(_mouse.leftButton);
            yield return null;
        }

        private static IEnumerator Wait(float seconds)
        {
            var waited = 0f;
            while (waited < seconds)
            {
                yield return null;
                waited += Time.deltaTime;
            }
        }

        [UnityTest]
        public IEnumerator FiveSpacedClicksAddTen()
        {
            yield return Load(PileTop);
            for (var i = 0; i < 5; i++)
            {
                yield return Click();
                Assert.AreEqual(CollectionOutcome.COLLECTED, _driver.LastResult.Outcome, $"click {i}");
                yield return Wait(0.3f);
            }

            Assert.AreEqual(10, _player.Session.Container.ContentsHair, 1e-9);
        }

        [UnityTest]
        public IEnumerator PressingCUsesTheToolAsAClickDoes()
        {
            // docs/specs/02-player-controller.md rule 3.1: UsePrimary is the left mouse button or the C key.
            yield return Load(PileTop);
            for (var i = 0; i < 3; i++)
            {
                Press(_keyboard.cKey);
                yield return null;
                Release(_keyboard.cKey);
                yield return null;
                Assert.AreEqual(CollectionOutcome.COLLECTED, _driver.LastResult.Outcome, $"press {i}");
                yield return Wait(0.3f);
            }

            Assert.AreEqual(6, _player.Session.Container.ContentsHair, 1e-9);
        }

        [UnityTest]
        public IEnumerator FiveFastClicksAddTwo()
        {
            yield return Load(PileTop);
            for (var i = 0; i < 5; i++)
            {
                yield return Click();
            }

            Assert.AreEqual(2, _player.Session.Container.ContentsHair, 1e-9);
        }

        [UnityTest]
        public IEnumerator CrosshairIsFilledOnThePileAndHollowOnAWall()
        {
            yield return Load(PileTop);
            Assert.IsTrue(_hud.CrosshairFilled);
            _player.Look.LookAt(new Vector3(2f, 1.6f, -10f));
            yield return null;
            yield return null;
            Assert.IsFalse(_hud.CrosshairFilled);
        }

        [UnityTest]
        public IEnumerator AFullContainerShowsTheMessageOnceInThreeSeconds()
        {
            yield return Load(PileTop);
            _player.Session.Container.DevFill();
            for (var i = 0; i < 4; i++)
            {
                yield return Click();
                yield return Wait(0.3f);
            }

            Assert.AreEqual(CollectionOutcome.CONTAINER_FULL, _driver.LastResult.Outcome);
            var shown = 0;
            foreach (var message in _hud.Messages)
            {
                if (message.Text == GameText.ContainerFull)
                {
                    shown++;
                }
            }

            Assert.AreEqual(1, shown);
        }
    }
}
