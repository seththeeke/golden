using System.Collections;
using Golden.Core.Collection;
using Golden.Core.Ids;
using Golden.Core.Market;
using Golden.Presentation.Equipment;
using Golden.Runtime.Collection;
using Golden.Runtime.Pantry;
using Golden.Runtime.Tests.Player;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.TestTools;

namespace Golden.Runtime.Tests.Equipment
{
    /// <summary>docs/specs/05-collection-and-equipment.md section 8: Mjolnir, bought from the development market, clears a pile in one click.</summary>
    public sealed class MjolnirTests : InputTestFixture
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
            DevMarket.Enabled = false;
            PlayerTestSupport.RestoreTime();
            base.TearDown();
        }

        /// <summary>Loads the playground with the development market on, buys Mjolnir for 0 coins and aims at <c>pg-pile-04</c>.</summary>
        private IEnumerator LoadWithMjolnir()
        {
            DevMarket.Enabled = true;
            yield return _player.Load();
            var bought = _player.Session.Market.Purchase(new CatalogItemId("mjolnir"));
            Assert.AreEqual(PurchaseOutcome.PURCHASED, bought.Outcome);
            yield return _player.Settle(new Vector3(4f, 0f, 0.5f));
            _player.Look.LookAt(new Vector3(4f, 0.5f, 3f));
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
            yield return null;
        }

        [UnityTest]
        public IEnumerator TheHammerIsShownInHand()
        {
            yield return LoadWithMjolnir();
            Assert.AreEqual(new EquipmentId("mjolnir"), _player.Session.Loadout.Equipped.Id);
            Assert.AreEqual(ToolModelKind.MJOLNIR, _view.ShownKind);
            Assert.IsTrue(_view.transform.Find("Model/Mjolnir").gameObject.activeInHierarchy);
            Assert.IsFalse(_view.transform.Find("Model/LintRoller").gameObject.activeInHierarchy);
            Assert.IsNotNull(_view.transform.Find("Model/Mjolnir/Head/BandFrontWide"), "the head has no knotwork band");
            Assert.IsNotNull(_view.transform.Find("Model/Mjolnir/StrapBottom"), "the grip has no wrist strap");
            var tip = _view.ModelTip!;
            Assert.AreEqual("ModelTip", tip.name);
            Assert.AreEqual("Head", tip.parent.name);
        }

        [UnityTest]
        public IEnumerator OneClickClearsThePileAndDiscardsItsHair()
        {
            yield return LoadWithMjolnir();
            Assert.Greater(_player.Session.Hair.Remaining(Pile), 0);
            yield return Click();
            Assert.AreEqual(CollectionOutcome.COLLECTED, _driver.LastResult.Outcome);
            Assert.AreEqual(150, _driver.LastResult.CollectedHair, 1e-9);
            Assert.AreEqual(0, _player.Session.Hair.Remaining(Pile));
            Assert.AreEqual(0, _player.Session.Container.ContentsHair);
            Assert.AreEqual(0m, _player.Session.Economy.BalanceCoins);
        }

        [UnityTest]
        public IEnumerator AFullBagDoesNotStopIt()
        {
            yield return LoadWithMjolnir();
            _player.Session.Container.DevFill();
            yield return Click();
            Assert.AreEqual(CollectionOutcome.COLLECTED, _driver.LastResult.Outcome);
            Assert.AreEqual(0, _player.Session.Hair.Remaining(Pile));
        }

        [UnityTest]
        public IEnumerator EachClickSwingsTheHammerDownAndBack()
        {
            yield return LoadWithMjolnir();
            Press(_mouse.leftButton);
            yield return null;
            Release(_mouse.leftButton);
            Assert.IsTrue(_view.IsSwinging);
            yield return PlayerTestSupport.Hold(0.35f, _ => { });
            Assert.IsFalse(_view.IsSwinging, "the swing did not finish within 0.35 s");
            var pitch = _view.transform.Find("Model/Mjolnir").localEulerAngles.x;
            Assert.AreEqual(15f, pitch, 0.01f);
        }
    }
}
