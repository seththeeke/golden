using System.Collections;
using System.Collections.Generic;
using Golden.Core.Ids;
using Golden.Runtime.Hud;
using Golden.Runtime.Pantry;
using Golden.Runtime.Tests.Player;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.Controls;
using UnityEngine.TestTools;

namespace Golden.Runtime.Tests.Pantry
{
    /// <summary>docs/specs/08-pantry-and-upgrades.md section 8: the pantry station and panel.</summary>
    public sealed class PantryTests : InputTestFixture
    {
        private Keyboard _keyboard = null!;
        private PlayerTestSupport _player = new PlayerTestSupport();
        private HudController _hud = null!;
        private PantryPanel _panel = null!;

        private static CatalogItemId LintRoller => new CatalogItemId("lint-roller");

        private static CatalogItemId ComfySlippers => new CatalogItemId("comfy-slippers");

        private static CatalogItemId LongReach => new CatalogItemId("long-reach");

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

        private IEnumerator LoadFacingThePantry()
        {
            yield return _player.Load();
            _player.Look.LookAt(new Vector3(1.5f, 1.0f, -9.3f));
            _hud = Object.FindAnyObjectByType<HudController>();
            _panel = Object.FindAnyObjectByType<PantryPanel>();
            Assert.IsNotNull(_panel, "the playground has no PantryPanel");
            yield return null;
            yield return null;
        }

        private IEnumerator Tap(KeyControl key)
        {
            Press(key);
            yield return null;
            Release(key);
            yield return null;
        }

        private IEnumerator OpenThePantry()
        {
            yield return LoadFacingThePantry();
            yield return Tap(_keyboard.eKey);
            Assert.IsTrue(_panel.IsOpen, "E did not open the pantry");
        }

        [UnityTest]
        public IEnumerator LookingAtThePantryShowsItsPrompt()
        {
            yield return LoadFacingThePantry();
            Assert.AreEqual("E  Open pantry", _hud.PromptText);
            Assert.IsTrue(_hud.PromptUsable);
            Assert.IsFalse(_panel.IsOpen);
        }

        [UnityTest]
        public IEnumerator EOpensThePanelOnUtensilsAndPlaytimeKeepsRunning()
        {
            yield return OpenThePantry();
            Assert.AreEqual("Utensils", _panel.SelectedCategory);
            CollectionAssert.AreEqual(new[] { "Utensils", "Bags", "Upgrades" }, _panel.TabNames);
            Assert.AreEqual("0.0 coins", _panel.BalanceText);
            Assert.IsTrue(_player.Reader.HasUiOwner);
            Assert.IsTrue(_player.Reader.Input.UI.enabled);
            Assert.IsFalse(_player.Reader.Input.Gameplay.enabled);
            Assert.AreEqual(CursorLockMode.None, Cursor.lockState);
            StringAssert.Contains("Lint Roller", _panel.RowText(LintRoller));
            StringAssert.Contains("1 coin", _panel.RowText(LintRoller));

            var before = _player.Session.State.ActivePlaytimeSeconds;
            yield return PlayerTestSupport.Hold(0.5f, _ => { });
            Assert.Greater(_player.Session.State.ActivePlaytimeSeconds, before + 0.4);
            Assert.IsTrue(_panel.IsOpen);
        }

        [UnityTest]
        public IEnumerator OneCoinBuysTheLintRoller()
        {
            yield return OpenThePantry();
            _player.Session.Economy.DevAddCoins(1m);
            yield return null;
            Assert.AreEqual("1.0 coins", _panel.BalanceText);

            _panel.ClickBuy(LintRoller);
            Assert.AreEqual(new EquipmentId("lint-roller"), _player.Session.Loadout.Equipped.Id);
            StringAssert.Contains("Owned", _panel.RowText(LintRoller));
            Assert.AreEqual("0.0 coins", _panel.BalanceText);
            Assert.IsTrue(_panel.IsFlashing);

            // The flash counts unscaled time so it runs while paused; wait real time, not captured frame time.
            yield return new WaitForSecondsRealtime(0.5f);
            Assert.IsFalse(_panel.IsFlashing);
        }

        [UnityTest]
        public IEnumerator BuyingWithoutCoinsShowsTheShortfall()
        {
            yield return OpenThePantry();
            _panel.SelectCategory("Upgrades");
            Assert.AreEqual("Upgrades", _panel.SelectedCategory);
            _panel.ClickBuy(ComfySlippers);
            StringAssert.Contains("Need 1.0 more coins.", _panel.RowText(ComfySlippers));
            Assert.AreEqual(0, _player.Session.Market.Level(ComfySlippers));
            Assert.AreEqual(string.Empty, _panel.RowText(LintRoller), "a row of another tab is listed");
        }

        [UnityTest]
        public IEnumerator ThreeLongReachBuysShowMaxed()
        {
            yield return OpenThePantry();
            _player.Session.Economy.DevAddCoins(3m);
            _panel.SelectCategory("Upgrades");
            StringAssert.Contains("Level 0/3", _panel.RowText(LongReach));
            for (var i = 0; i < 3; i++)
            {
                _panel.ClickBuy(LongReach);
            }

            Assert.AreEqual(3, _player.Session.Market.Level(LongReach));
            StringAssert.Contains("Level 3/3", _panel.RowText(LongReach));
            StringAssert.Contains("Maxed", _panel.RowText(LongReach));

            _panel.ClickBuy(LongReach);
            StringAssert.Contains("Already at max level.", _panel.RowText(LongReach));
        }

        [UnityTest]
        public IEnumerator EscClosesAndRestoresMovement()
        {
            yield return OpenThePantry();
            yield return Tap(_keyboard.escapeKey);
            Assert.IsFalse(_panel.IsOpen);
            Assert.IsFalse(_player.Reader.HasUiOwner);
            Assert.IsTrue(_player.Reader.Input.Gameplay.enabled);

            var start = _player.Motor.transform.position;
            Press(_keyboard.wKey);
            yield return PlayerTestSupport.Hold(0.3f, _ => { });
            Release(_keyboard.wKey);
            Assert.Greater(Vector3.Distance(start, _player.Motor.transform.position), 0.3f, "the player did not move after closing");
        }

        [UnityTest]
        public IEnumerator EClosesThePanelAndReopensOnTheFirstTab()
        {
            yield return LoadFacingThePantry();
            var toggles = new List<bool>();
            _panel.Toggled += toggles.Add;
            yield return Tap(_keyboard.eKey);
            Assert.IsTrue(_panel.IsOpen);
            _panel.SelectCategory("Bags");

            yield return Tap(_keyboard.eKey);
            Assert.IsFalse(_panel.IsOpen);
            Assert.IsFalse(_player.Reader.HasUiOwner);
            CollectionAssert.AreEqual(new[] { true, false }, toggles);

            yield return Tap(_keyboard.eKey);
            Assert.IsTrue(_panel.IsOpen);
            Assert.AreEqual("Utensils", _panel.SelectedCategory);
        }
    }
}
