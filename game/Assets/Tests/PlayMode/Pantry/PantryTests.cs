using System.Collections;
using System.Collections.Generic;
using Golden.Core.Ids;
using Golden.Core.Market;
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
    /// <summary>docs/specs/28-pantry-menu.md section 8: the pantry station and its upgrade grid.</summary>
    public sealed class PantryTests : InputTestFixture
    {
        private Keyboard _keyboard = null!;
        private PlayerTestSupport _player = new PlayerTestSupport();
        private HudController _hud = null!;
        private PantryPanel _panel = null!;

        private static CatalogItemId LintRoller => new CatalogItemId("lint-roller");

        private static CatalogItemId Broom => new CatalogItemId("broom");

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
        public IEnumerator EOpensTheGridWithTheLintRollerSelectedAndPlaytimeKeepsRunning()
        {
            yield return OpenThePantry();
            CollectionAssert.AreEqual(new[] { "Utensils", "Bags", "Comfy Slippers", "Long Reach", "Wide Sweep" }, _panel.ColumnTitles);
            Assert.AreEqual("0.0 coins", _panel.BalanceText);
            Assert.AreEqual(LintRoller, _panel.Selected!.OfferId);
            Assert.AreEqual(MarketCellState.NEXT, _panel.CellState(LintRoller, 1));
            Assert.AreEqual(MarketCellState.LOCKED, _panel.CellState(Broom, 1));
            Assert.AreEqual(MarketCellState.NEXT, _panel.CellState(LongReach, 1));
            Assert.AreEqual(MarketCellState.LOCKED, _panel.CellState(LongReach, 2));
            StringAssert.StartsWith("Lint Roller | ", _panel.DetailText);
            StringAssert.Contains("1 coin", _panel.DetailText);
            Assert.IsTrue(_panel.BuyEnabled);
            Assert.IsTrue(_player.Reader.HasUiOwner);
            Assert.IsTrue(_player.Reader.Input.UI.enabled);
            Assert.IsFalse(_player.Reader.Input.Gameplay.enabled);
            Assert.AreEqual(CursorLockMode.None, Cursor.lockState);

            var before = _player.Session.State.ActivePlaytimeSeconds;
            yield return PlayerTestSupport.Hold(0.5f, _ => { });
            Assert.Greater(_player.Session.State.ActivePlaytimeSeconds, before + 0.4);
            Assert.IsTrue(_panel.IsOpen);
        }

        [UnityTest]
        public IEnumerator OneCoinBuysTheLintRollerAndTheSelectionMovesToTheBroom()
        {
            yield return OpenThePantry();
            _player.Session.Economy.DevAddCoins(1m);
            yield return null;
            Assert.AreEqual("1.0 coins", _panel.BalanceText);

            _panel.ClickBuy();
            Assert.AreEqual(new EquipmentId("lint-roller"), _player.Session.Loadout.Equipped.Id);
            Assert.AreEqual(MarketCellState.OWNED, _panel.CellState(LintRoller, 1));
            Assert.AreEqual(MarketCellState.NEXT, _panel.CellState(Broom, 1));
            Assert.AreEqual(Broom, _panel.Selected!.OfferId, "the selection did not move down to the broom");
            Assert.AreEqual("0.0 coins", _panel.BalanceText);
            Assert.IsTrue(_panel.IsFlashing);

            _panel.Select(LintRoller, 1);
            StringAssert.Contains("Owned", _panel.DetailText);
            Assert.IsFalse(_panel.BuyEnabled);

            // The flash counts unscaled time so it runs while paused; wait real time, not captured frame time.
            yield return new WaitForSecondsRealtime(0.5f);
            Assert.IsFalse(_panel.IsFlashing);
        }

        [UnityTest]
        public IEnumerator BuyingWithoutCoinsShowsTheShortfall()
        {
            yield return OpenThePantry();
            _panel.Select(ComfySlippers, 1);
            Assert.IsTrue(_panel.BuyEnabled, "a too expensive next cell can still be tried");
            _panel.ClickBuy();
            StringAssert.Contains("Need 1.0 more coins.", _panel.DetailText);
            Assert.AreEqual(0, _player.Session.Market.Level(ComfySlippers));
            _panel.Navigate(1, 0);
            StringAssert.DoesNotContain("Need", _panel.DetailText, "the failure stayed after the selection moved");
        }

        [UnityTest]
        public IEnumerator ThreeLongReachBuysOwnItsThreeCells()
        {
            yield return OpenThePantry();
            _player.Session.Economy.DevAddCoins(3m);
            _panel.Select(LongReach, 1);
            StringAssert.StartsWith("Long Reach 1 | Level 1/3", _panel.DetailText);
            for (var i = 0; i < 3; i++)
            {
                _panel.ClickBuy();
            }

            Assert.AreEqual(3, _player.Session.Market.Level(LongReach));
            for (var level = 1; level <= 3; level++)
            {
                Assert.AreEqual(MarketCellState.OWNED, _panel.CellState(LongReach, level));
            }

            Assert.AreEqual(3, _panel.Selected!.Level, "the selection left the last cell");
            Assert.IsFalse(_panel.BuyEnabled);
        }

        [UnityTest]
        public IEnumerator ALockedCellRequiresTheCellAboveAndCannotBeBought()
        {
            yield return OpenThePantry();
            _panel.Select(Broom, 1);
            StringAssert.Contains("Requires Lint Roller", _panel.DetailText);
            Assert.IsFalse(_panel.BuyEnabled);
            _panel.Select(LongReach, 3);
            StringAssert.Contains("Requires Long Reach 2", _panel.DetailText);
            _panel.ClickBuy();
            Assert.AreEqual(0, _player.Session.Market.Level(LongReach));
        }

        [UnityTest]
        public IEnumerator ArrowsMoveTheSelectionAndEnterBuys()
        {
            yield return OpenThePantry();
            yield return Tap(_keyboard.downArrowKey);
            Assert.AreEqual(Broom, _panel.Selected!.OfferId);
            yield return Tap(_keyboard.upArrowKey);
            yield return Tap(_keyboard.upArrowKey);
            Assert.AreEqual(LintRoller, _panel.Selected!.OfferId, "up went past the top of the column");
            yield return Tap(_keyboard.rightArrowKey);
            Assert.AreEqual(new CatalogItemId("laundry-sack"), _panel.Selected!.OfferId);
            for (var i = 0; i < 6; i++)
            {
                yield return Tap(_keyboard.downArrowKey);
            }

            Assert.AreEqual(new CatalogItemId("pocket-dimension"), _panel.Selected!.OfferId, "down went past the bottom of the column");
            yield return Tap(_keyboard.rightArrowKey);
            Assert.AreEqual(ComfySlippers, _panel.Selected!.OfferId);
            Assert.AreEqual(3, _panel.Selected!.Level, "moving into a shorter column did not stop at its last cell");
            for (var i = 0; i < 6; i++)
            {
                yield return Tap(_keyboard.leftArrowKey);
            }

            Assert.AreEqual(new CatalogItemId("hand-vacuum"), _panel.Selected!.OfferId, "left did not keep the row");
            yield return Tap(_keyboard.upArrowKey);
            yield return Tap(_keyboard.upArrowKey);
            Assert.AreEqual(LintRoller, _panel.Selected!.OfferId);

            _player.Session.Economy.DevAddCoins(1m);
            yield return Tap(_keyboard.enterKey);
            Assert.AreEqual(1, _player.Session.Market.Level(LintRoller), "Enter did not buy");
            Assert.IsTrue(_panel.IsOpen);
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
        public IEnumerator EClosesTheMenuAndReopensOnTheFirstColumn()
        {
            yield return LoadFacingThePantry();
            var toggles = new List<bool>();
            _panel.Toggled += toggles.Add;
            yield return Tap(_keyboard.eKey);
            Assert.IsTrue(_panel.IsOpen);
            _panel.Navigate(1, 0);

            yield return Tap(_keyboard.eKey);
            Assert.IsFalse(_panel.IsOpen);
            Assert.IsFalse(_player.Reader.HasUiOwner);
            CollectionAssert.AreEqual(new[] { true, false }, toggles);

            yield return Tap(_keyboard.eKey);
            Assert.IsTrue(_panel.IsOpen);
            Assert.AreEqual(LintRoller, _panel.Selected!.OfferId, "the menu did not reopen on the first column");
        }
    }
}
