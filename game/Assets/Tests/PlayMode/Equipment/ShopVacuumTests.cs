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
    /// <summary>docs/specs/16-equipment-tiers.md section 8: the shop vacuum and its hose.</summary>
    public sealed class ShopVacuumTests : InputTestFixture
    {
        private const double RatePerSecond = 432;

        private Mouse _mouse = null!;
        private PlayerTestSupport _player = new PlayerTestSupport();
        private HeldToolView _view = null!;
        private CollectionDriver _driver = null!;

        private static ZoneId Table => new ZoneId("pg-drape-table");

        private static ZoneId Couch => new ZoneId("pg-drape-couch");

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

        /// <summary>Loads the playground with the shop vacuum and the portable bin, stands south of the coffee table and aims at its drape, which lies 1.5 m from the couch's.</summary>
        private IEnumerator LoadWithShopVacuum()
        {
            yield return _player.Load();
            _player.Session.Loadout.Grant(new EquipmentId("shop-vacuum"));
            _player.Session.Container.Replace(new ContainerId("portable-bin"));
            yield return _player.Settle(new Vector3(-6f, 0f, 20.5f));
            Assert.IsTrue(_player.Session.Definition.Level.Zones.TryGet(Table, out var table));
            _player.Look.LookAt(new Vector3(table.Center.X, table.Center.Y, table.Center.Z));
            _view = Object.FindAnyObjectByType<HeldToolView>();
            _driver = _player.Motor.GetComponent<CollectionDriver>();
            yield return null;
            yield return null;
        }

        private ShopVacuumRig Rig()
        {
            var rig = _view.ShownRig as ShopVacuumRig;
            Assert.IsNotNull(rig, "the shop vacuum rig is not shown");
            return rig!;
        }

        [UnityTest]
        public IEnumerator TheShopVacuumRigIsShown()
        {
            yield return LoadWithShopVacuum();
            var rig = Rig();
            Assert.AreEqual(ToolModelKind.SHOP_VACUUM, rig.Kind);
            Assert.IsTrue(rig.Root!.gameObject.activeInHierarchy);
            Assert.AreSame(rig.Tip, _view.ModelTip);
            var hose = rig.Root!.Find("Hose");
            Assert.IsNotNull(hose, "the rig has no Hose");
            Assert.IsNotNull(hose.GetComponent<Renderer>(), "the hose is not drawn");
        }

        [UnityTest]
        public IEnumerator TheHoseHangsBelowTheHandleAndSettles()
        {
            yield return LoadWithShopVacuum();
            var rig = Rig();
            yield return PlayerTestSupport.Hold(2f, _ => { });
            Assert.Greater(rig.HoseSag, 0.05f, "the hose does not hang below the handle");
            var mount = rig.Root!.Find("Wand/HoseMount").position;
            Assert.Less(rig.HoseEnd.y, mount.y, "the hose's end is not below the handle");
            var settled = rig.HoseEnd;
            yield return PlayerTestSupport.Hold(0.25f, _ => { });
            Assert.Less(Vector3.Distance(settled, rig.HoseEnd), 0.01f, "the hose is still swinging 2 s after the player stopped");
        }

        [UnityTest]
        public IEnumerator TurningSwingsTheHose()
        {
            yield return LoadWithShopVacuum();
            var rig = Rig();
            yield return PlayerTestSupport.Hold(1f, _ => { });
            var before = rig.HoseEnd;
            _player.Look.LookAt(new Vector3(-9f, 1f, 20.5f));
            yield return PlayerTestSupport.Hold(0.5f, _ => { });
            Assert.Greater(Vector3.Distance(before, rig.HoseEnd), 0.5f, "the hose did not follow the turn");
        }

        [UnityTest]
        public IEnumerator HoldingCollectsFromEveryPileInItsRadius()
        {
            yield return LoadWithShopVacuum();
            var rig = Rig();
            var hair = _player.Session.Hair;
            var tableBefore = hair.Remaining(Table);
            var couchBefore = hair.Remaining(Couch);
            var elapsed = 0f;
            Press(_mouse.leftButton);
            yield return PlayerTestSupport.Hold(0.15f, t => elapsed = t);
            Assert.AreEqual(CollectionOutcome.COLLECTED, _driver.LastResult.Outcome);
            Assert.Greater(rig.StreamParticleCount, 0, "no hair streams into the nozzle");
            CollectionAssert.Contains(_player.Session.Collection.LastTouchedZones, Table);
            CollectionAssert.Contains(_player.Session.Collection.LastTouchedZones, Couch);
            Release(_mouse.leftButton);
            yield return null;

            Assert.Less(hair.Remaining(Table), tableBefore, "the coffee table's hair was not pulled");
            Assert.Less(hair.Remaining(Couch), couchBefore, "the couch's hair was not pulled");
            var collected = _player.Session.Container.ContentsHair;
            Assert.AreEqual(RatePerSecond * elapsed, collected, RatePerSecond * 2.5 * PlayerTestSupport.FrameSeconds);
            Assert.AreEqual(tableBefore + couchBefore - hair.Remaining(Table) - hair.Remaining(Couch), collected, 1e-6);
        }
    }
}
