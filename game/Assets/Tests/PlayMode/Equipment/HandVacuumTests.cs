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
    /// <summary>docs/specs/16-equipment-tiers.md section 8: the hand vacuum.</summary>
    public sealed class HandVacuumTests : InputTestFixture
    {
        private const double RatePerSecond = 144;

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

        /// <summary>Loads the playground with the hand vacuum and the portable bin, and aims at <c>pg-pile-04</c>.</summary>
        private IEnumerator LoadWithHandVacuum()
        {
            yield return _player.Load();
            _player.Session.Loadout.Grant(new EquipmentId("hand-vacuum"));
            _player.Session.Container.Replace(new ContainerId("portable-bin"));
            yield return _player.Settle(new Vector3(4f, 0f, 0.8f));
            _player.Look.LookAt(new Vector3(4f, 0.4f, 3f));
            _view = Object.FindAnyObjectByType<HeldToolView>();
            _driver = _player.Motor.GetComponent<CollectionDriver>();
            yield return null;
            yield return null;
        }

        [UnityTest]
        public IEnumerator TheHandVacuumRigIsShown()
        {
            yield return LoadWithHandVacuum();
            var rig = _view.ShownRig;
            Assert.IsNotNull(rig, "no rig is shown for the hand vacuum");
            Assert.AreEqual(ToolModelKind.HAND_VACUUM, rig!.Kind);
            Assert.IsTrue(rig.Root!.gameObject.activeInHierarchy);
            Assert.AreSame(rig.Tip, _view.ModelTip);
            Assert.AreEqual(0, rig.StreamParticleCount);
        }

        [UnityTest]
        public IEnumerator HoldingOnAPileCollectsAtItsRateWithAStreamAndFillsTheCup()
        {
            yield return LoadWithHandVacuum();
            var rig = _view.ShownRig!;
            var before = _player.Session.Hair.Remaining(Pile);
            var elapsed = 0f;
            Press(_mouse.leftButton);
            yield return PlayerTestSupport.Hold(0.5f, t => elapsed = t);
            Assert.AreEqual(CollectionOutcome.COLLECTED, _driver.LastResult.Outcome);
            Assert.IsTrue(_player.Session.Collection.IsCollecting);
            Assert.Greater(rig.StreamParticleCount, 0, "no hair streams into the nozzle");
            Release(_mouse.leftButton);
            yield return null;

            var collected = _player.Session.Container.ContentsHair;
            Assert.AreEqual(RatePerSecond * elapsed, collected, RatePerSecond * 2.5 * PlayerTestSupport.FrameSeconds);
            Assert.AreEqual(before - collected, _player.Session.Hair.Remaining(Pile), 1e-6);
            Assert.Greater(rig.Fill, 0f, "the dust cup did not fill");
            Assert.Less(rig.Fill, 1f);
            _player.Session.Economy.Deposit();
            Assert.AreEqual(0f, rig.Fill);
        }

        [UnityTest]
        public IEnumerator TheStreamDrainsAfterRelease()
        {
            yield return LoadWithHandVacuum();
            var rig = _view.ShownRig!;
            Press(_mouse.leftButton);
            yield return PlayerTestSupport.Hold(0.4f, _ => { });
            Assert.Greater(rig.StreamParticleCount, 0);
            Release(_mouse.leftButton);
            yield return PlayerTestSupport.Hold(4.5f, _ => { });
            Assert.IsFalse(_player.Session.Collection.IsCollecting);
            Assert.AreEqual(0, rig.StreamParticleCount, "particles lingered after the hold");
        }
    }
}
