using System.Collections;
using Golden.Presentation.Stations;
using Golden.Runtime.Hud;
using Golden.Runtime.Tests.Player;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.TestTools;

namespace Golden.Runtime.Tests.Stations
{
    /// <summary>docs/specs/07-economy-and-disposal.md section 8: the garbage bin.</summary>
    public sealed class GarbageBinTests : InputTestFixture
    {
        private Keyboard _keyboard = null!;
        private PlayerTestSupport _player = new PlayerTestSupport();
        private HudController _hud = null!;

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

        private IEnumerator LoadFacingTheBin()
        {
            yield return _player.Load();
            _player.Look.LookAt(new Vector3(-1.5f, 0.6f, -9.3f));
            _hud = Object.FindAnyObjectByType<HudController>();
            yield return null;
            yield return null;
        }

        private IEnumerator PressE()
        {
            Press(_keyboard.eKey);
            yield return null;
            Release(_keyboard.eKey);
            yield return null;
        }

        [UnityTest]
        public IEnumerator AFullBagDepositsForTenCoins()
        {
            yield return LoadFacingTheBin();
            _player.Session.Container.DevFill();
            yield return null;
            Assert.AreEqual("E  Deposit hair (100)", _hud.PromptText);
            Assert.IsTrue(_hud.PromptUsable);
            yield return PressE();
            Assert.AreEqual(10m, _player.Session.Economy.BalanceCoins);
            Assert.AreEqual(0, _player.Session.Container.ContentsHair);
            Assert.AreEqual("10.0 coins", _hud.CoinsText);
        }

        [UnityTest]
        public IEnumerator AnEmptyBagShowsTheReasonAndPaysNothing()
        {
            yield return LoadFacingTheBin();
            Assert.AreEqual("Container is empty", _hud.PromptText);
            Assert.IsFalse(_hud.PromptUsable);
            yield return PressE();
            Assert.AreEqual(0m, _player.Session.Economy.BalanceCoins);
        }

        [UnityTest]
        public IEnumerator TheLidOpensAfterADeposit()
        {
            yield return LoadFacingTheBin();
            var feedback = Object.FindAnyObjectByType<GarbageBinFeedback>();
            _player.Session.Container.Add(40);
            yield return PressE();
            yield return null;
            Assert.IsTrue(feedback.IsAnimating);
            Assert.Greater(feedback.LidAngleDegrees, 0f);
        }
    }
}
