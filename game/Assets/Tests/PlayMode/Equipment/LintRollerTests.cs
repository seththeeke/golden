using System.Collections;
using Golden.Core.Collection;
using Golden.Core.Ids;
using Golden.Presentation.Equipment;
using Golden.Runtime.Collection;
using Golden.Runtime.Tests.Player;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.TestTools;

namespace Golden.Runtime.Tests.Equipment
{
    /// <summary>docs/specs/05-collection-and-equipment.md section 8: the lint roller.</summary>
    public sealed class LintRollerTests : InputTestFixture
    {
        private Mouse _mouse = null!;
        private PlayerTestSupport _player = new PlayerTestSupport();
        private HeldToolView _view = null!;
        private CollectionDriver _driver = null!;

        public override void Setup()
        {
            base.Setup();
            InputSystem.AddDevice<Keyboard>();
            _mouse = InputSystem.AddDevice<Mouse>();
            _player = new PlayerTestSupport();
        }

        public override void TearDown()
        {
            PlayerTestSupport.RestoreTime();
            base.TearDown();
        }

        private IEnumerator Load(Vector3 stand, Vector3 lookAt)
        {
            yield return _player.Load();
            _player.Session.Loadout.Grant(new EquipmentId("lint-roller"));
            yield return _player.Settle(stand);
            _player.Look.LookAt(lookAt);
            _view = Object.FindAnyObjectByType<HeldToolView>();
            _driver = _player.Motor.GetComponent<CollectionDriver>();
            yield return null;
            yield return null;
        }

        private IEnumerator Click()
        {
            Press(_mouse.leftButton);
            yield return null;
            Release(_mouse.leftButton);
        }

        [UnityTest]
        public IEnumerator TheLintRollerModelIsShown()
        {
            yield return Load(new Vector3(4f, 0f, 0.5f), new Vector3(4f, 0.5f, 3f));
            Assert.AreEqual(ToolModelKind.LINT_ROLLER, _view.ShownKind);
            Assert.IsTrue(_view.transform.Find("Model/LintRoller").gameObject.activeInHierarchy);
            Assert.IsFalse(_view.transform.Find("Model/Tweezers").gameObject.activeInHierarchy);
            Assert.AreEqual("Drum", _view.ModelTip!.name);
        }

        [UnityTest]
        public IEnumerator AClickOnNothingRollsForwardAndBackAndTakesNoHair()
        {
            yield return Load(new Vector3(10f, 0f, -6f), new Vector3(10f, 1.6f, -10f));
            yield return Click();
            Assert.AreEqual(CollectionOutcome.NO_TARGET, _driver.LastResult.Outcome);
            Assert.IsTrue(_view.IsRolling);
            var furthest = 0f;
            var waited = 0f;
            while (waited < 0.35f)
            {
                yield return null;
                waited += Time.deltaTime;
                furthest = Mathf.Max(furthest, _view.DrumAngleDegrees);
            }

            Assert.Greater(furthest, 200f, "the drum never rolled forward");
            Assert.IsFalse(_view.IsRolling, "the stroke did not finish within 0.35 s");
            Assert.AreEqual(0f, _view.DrumAngleDegrees, 0.01f);
            Assert.AreEqual(0, _player.Session.Container.ContentsHair);
        }

        [UnityTest]
        public IEnumerator ARollOnAPileTakesSixAndBuildsUpHairUntilADeposit()
        {
            yield return Load(new Vector3(4f, 0f, 0.5f), new Vector3(4f, 0.5f, 3f));
            yield return Click();
            Assert.AreEqual(CollectionOutcome.COLLECTED, _driver.LastResult.Outcome);
            Assert.AreEqual(6, _player.Session.Container.ContentsHair, 1e-9);
            Assert.AreEqual(0.15f, _view.RollerBuildup, 1e-4f);
            _player.Session.Economy.Deposit();
            Assert.AreEqual(0f, _view.RollerBuildup);
        }
    }
}
