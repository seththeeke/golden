using System.Collections;
using Golden.Core.Persistence;
using Golden.Core.Services.Fakes;
using Golden.DevTools.Panel;
using Golden.Runtime.Boss;
using Golden.Runtime.Root;
using Golden.Runtime.Tests.Player;
using Golden.Runtime.Text;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.TestTools;

namespace Golden.Runtime.Tests.Boss
{
    /// <summary>docs/specs/27-final-boss.md section 8 and leg BOSS-5: the victory, the final shot, the credits and the end screen.</summary>
    public sealed class EndSequenceTests : InputTestFixture
    {
        private Keyboard _keyboard = null!;
        private PlayerTestSupport _player = new PlayerTestSupport();
        private InMemorySaveStorage _storage = new InMemorySaveStorage();
        private DevPanel _panel = null!;
        private EndSequence _end = null!;

        private string Slot => _player.Session.Definition.Level.SaveSlot;

        public override void Setup()
        {
            base.Setup();
            _keyboard = InputSystem.AddDevice<Keyboard>();
            InputSystem.AddDevice<Mouse>();
            _player = new PlayerTestSupport();
            _storage = new InMemorySaveStorage();
            var storage = _storage;
            GameRoot.SaveStorageOverride = () => storage;
        }

        public override void TearDown()
        {
            SaveIsolation.Reset();
            PlayerTestSupport.RestoreTime();
            base.TearDown();
        }

        private IEnumerator Load()
        {
            yield return _player.Load();
            _panel = Object.FindAnyObjectByType<DevPanel>();
            _end = Object.FindAnyObjectByType<EndSequence>();
            Assert.IsNotNull(_panel, "the playground has no DevPanel");
            Assert.IsNotNull(_end, "the playground has no EndSequence");
        }

        private static IEnumerator Wait(float seconds) => PlayerTestSupport.Hold(seconds, _ => { });

        [UnityTest]
        public IEnumerator VictoryFadesToTheFinalShotShowsTitleAndCreditsSkipsOnEscAfterThreeSecondsAndShowsTheEndScreen()
        {
            yield return Load();
            Assert.AreEqual(EndStage.NONE, _end.Stage);
            _panel.Execute("Boss", "Complete campaign");
            Assert.IsTrue(_player.Session.State.Boss.CampaignComplete);
            Assert.AreEqual(EndStage.FADING, _end.Stage);
            Assert.IsTrue(_player.Reader.HasUiOwner, "the player still has control in the fade");

            var fader = Object.FindAnyObjectByType<ScreenFader>();
            yield return Wait(EndSequence.WhiteFadeSeconds * 0.5f);
            Assert.Greater(fader.Alpha, 0.2f, "the screen is not fading to white");
            Assert.AreEqual(Color.white.r, fader.Color.r, 1e-3f);

            yield return Wait((EndSequence.WhiteFadeSeconds * 0.5f) + 0.1f);
            Assert.AreEqual(EndStage.FINAL_SHOT, _end.Stage);
            Assert.IsTrue(_end.FinalShotActive, "the final shot camera is not on");
            var shot = _player.Session.Definition.Level.Boss!.FinalShotPosition;
            var camera = Object.FindObjectsByType<Camera>();
            var found = false;
            foreach (var c in camera)
            {
                found |= c.enabled && Vector3.Distance(c.transform.position, new Vector3(shot.X, shot.Y, shot.Z)) < 0.01f;
            }

            Assert.IsTrue(found, "no camera looks from the final shot's position");

            yield return Wait(EndSequence.TitleDelaySeconds + 1.2f);
            Assert.AreEqual(EndStage.TITLE, _end.Stage);
            Assert.Greater(_end.TitleOpacity, 0.5f, "the title card does not show");

            yield return Wait(EndSequence.TitleSeconds);
            Assert.AreEqual(EndStage.CREDITS, _end.Stage);
            Assert.IsTrue(_end.CreditsShowing);
            Assert.IsFalse(_end.SkipPromptShowing, "the skip prompt shows at once");

            Press(_keyboard.escapeKey);
            yield return null;
            Release(_keyboard.escapeKey);
            yield return null;
            Assert.AreEqual(EndStage.CREDITS, _end.Stage, "Esc skipped the credits before 3 s");

            yield return Wait(EndSequence.SkipAfterSeconds);
            Assert.IsTrue(_end.SkipPromptShowing);
            Press(_keyboard.escapeKey);
            yield return null;
            Release(_keyboard.escapeKey);
            yield return null;
            Assert.AreEqual(EndStage.END_SCREEN, _end.Stage, "Esc did not skip the credits");
            Assert.IsTrue(_end.EndScreenShowing);
            Assert.AreEqual(3, _end.StatLines.Count);
            StringAssert.StartsWith("Campaign time ", _end.StatLines[0]);
            StringAssert.StartsWith("Hair collected ", _end.StatLines[1]);
            Assert.AreEqual(GameText.FinalBattleAttempts(_player.Session.State.Boss.Attempts), _end.StatLines[2]);
        }

        [UnityTest]
        public IEnumerator NewGameStartsOver()
        {
            yield return Load();
            _panel.Execute("Boss", "Complete campaign");
            _player.Session.Saves.SaveNow(SaveTrigger.MANUAL);
            Assert.IsNotNull(_storage.Read(Slot));
            _end.Skip();
            Assert.AreNotEqual(EndStage.END_SCREEN, _end.Stage, "Skip worked outside the credits");

            var reloads = 0;
            _end.ReloadHook = () => reloads++;
            _end.NewGame();
            Assert.AreEqual(0, reloads, "New Game worked before the end screen");

            yield return Wait(EndSequence.WhiteFadeSeconds + 1.2f + EndSequence.TitleDelaySeconds + 1.2f + EndSequence.TitleSeconds + EndSequence.SkipAfterSeconds + 0.2f);
            _end.Skip();
            Assert.IsTrue(_end.EndScreenShowing);
            _end.NewGame();
            _end.NewGame();
            Assert.AreEqual(1, reloads);
            Assert.IsNull(_storage.Read(Slot), "New Game kept the save");
            Assert.IsFalse(_player.Reader.HasUiOwner, "New Game kept the player's input");
        }

        [UnityTest]
        public IEnumerator LoadingACompleteSaveShowsTheEndScreen()
        {
            yield return Load();
            _panel.Execute("Boss", "Complete campaign");
            _player.Session.Saves.SaveNow(SaveTrigger.MANUAL);

            yield return Load();
            Assert.IsTrue(_player.Session.State.Boss.CampaignComplete, "the save lost the complete campaign");
            Assert.IsTrue(_end.EndScreenShowing, "a complete save did not open on the end screen");
            Assert.IsTrue(_end.FinalShotActive);
            Assert.IsTrue(_player.Reader.HasUiOwner);
        }
    }
}
