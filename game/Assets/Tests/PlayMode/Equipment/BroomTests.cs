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
    /// <summary>docs/specs/16-equipment-tiers.md section 8: the broom and dustpan.</summary>
    public sealed class BroomTests : InputTestFixture
    {
        private Mouse _mouse = null!;
        private PlayerTestSupport _player = new PlayerTestSupport();
        private HeldToolView _view = null!;
        private CollectionDriver _driver = null!;

        private static ZoneId Pile => new ZoneId("pg-pile-04");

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

        /// <summary>Loads the playground with the broom and aims at <c>pg-pile-04</c>.</summary>
        private IEnumerator LoadWithBroom()
        {
            yield return _player.Load();
            _player.Session.Loadout.Grant(new EquipmentId("broom"));
            yield return _player.Settle(new Vector3(4f, 0f, 0.8f));
            _player.Look.LookAt(new Vector3(4f, 0.4f, 3f));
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
        public IEnumerator TheBroomRigIsShown()
        {
            yield return LoadWithBroom();
            var rig = _view.ShownRig;
            Assert.IsNotNull(rig, "no rig is shown for the broom");
            Assert.AreEqual(ToolModelKind.BROOM, rig!.Kind);
            Assert.IsTrue(rig.Root!.gameObject.activeInHierarchy);
            Assert.AreSame(rig.Tip, _view.ModelTip);
            Assert.AreEqual("Dustpan", rig.Tip!.parent.name, "the tip is not the dustpan's lip");
            Assert.IsFalse(_view.transform.Find("Model/LintRoller").gameObject.activeInHierarchy);
        }

        [UnityTest]
        public IEnumerator AClickOnAPileSweepsEighteenAndTheSweepEnds()
        {
            yield return LoadWithBroom();
            var before = _player.Session.Hair.Remaining(Pile);
            yield return Click();
            Assert.AreEqual(CollectionOutcome.COLLECTED, _driver.LastResult.Outcome);
            Assert.AreEqual(18, _driver.LastResult.CollectedHair, 1e-9);
            Assert.AreEqual(18, _player.Session.Container.ContentsHair, 1e-9);
            Assert.AreEqual(before - 18, _player.Session.Hair.Remaining(Pile), 1e-9);
            var rig = _view.ShownRig!;
            Assert.IsTrue(rig.IsMoving, "the click did not start a sweep");
            var pivot = rig.Root!.Find("BroomPivot");
            var furthest = 0f;
            var waited = 0f;
            while (waited < 0.35f)
            {
                yield return null;
                waited += Time.deltaTime;
                furthest = Mathf.Max(furthest, Quaternion.Angle(Quaternion.identity, pivot.localRotation));
            }

            Assert.Greater(furthest, 30f, "the broom never swept toward the pan");
            Assert.IsFalse(rig.IsMoving, "the sweep did not finish within 0.35 s");
            Assert.AreEqual(0f, Quaternion.Angle(Quaternion.identity, pivot.localRotation), 0.01f);
        }

        [UnityTest]
        public IEnumerator ThePanFillsWithEachSweepAndEmptiesAtTheBin()
        {
            yield return LoadWithBroom();
            var rig = _view.ShownRig!;
            Assert.AreEqual(0f, rig.Fill);
            yield return Click();
            Assert.AreEqual(CollectionOutcome.COLLECTED, _driver.LastResult.Outcome);
            var first = rig.Fill;
            Assert.Greater(first, 0f, "the pan did not fill");
            yield return PlayerTestSupport.Hold(0.4f, _ => { });
            yield return Click();
            Assert.AreEqual(CollectionOutcome.COLLECTED, _driver.LastResult.Outcome);
            Assert.Greater(rig.Fill, first, "the mound did not grow with the second sweep");
            Assert.Less(rig.Fill, 1f);
            _player.Session.Economy.Deposit();
            Assert.AreEqual(0f, rig.Fill);
        }
    }
}
