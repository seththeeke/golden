using System.Collections;
using System.Linq;
using Golden.Runtime.Player;
using Golden.Runtime.Text;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.Controls;
using UnityEngine.TestTools;
using UnityEngine.UIElements;

namespace Golden.Runtime.Tests.Player
{
    /// <summary>docs/specs/02-player-controller.md section 8: the pause menu (rules 3.2.3 and 3.5).</summary>
    public sealed class PauseTests : InputTestFixture
    {
        private const float MinimumPixelsAt720 = 24f;
        private const float ReferenceScreenHeight = 720f;

        private Keyboard _keyboard = null!;
        private PlayerTestSupport _player = new PlayerTestSupport();
        private PauseController _pause = null!;
        private UIDocument _document = null!;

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
            Time.timeScale = 1f;
            base.TearDown();
        }

        private VisualElement Root => _document.rootVisualElement;

        private Button MenuButton(string name)
        {
            var button = Root.Q<Button>(name);
            Assert.IsNotNull(button, $"PauseMenu.uxml has no {name} button");
            return button;
        }

        private IEnumerator Load()
        {
            yield return _player.Load();
            _pause = Object.FindAnyObjectByType<PauseController>();
            Assert.IsNotNull(_pause, "the playground has no PauseController");
            _document = _pause.GetComponent<UIDocument>();
            Assert.IsNotNull(_document, "PauseController has no UIDocument");
            yield return null;
        }

        /// <summary>Waits <paramref name="count"/> frames; frame time is zero while paused, so waits count frames, not seconds.</summary>
        private static IEnumerator Frames(int count)
        {
            for (var i = 0; i < count; i++)
            {
                yield return null;
            }
        }

        private IEnumerator Tap(KeyControl key)
        {
            Press(key);
            yield return null;
            Release(key);
            yield return null;
        }

        private IEnumerator EscToPause()
        {
            yield return Tap(_keyboard.escapeKey);
            Assert.IsTrue(_pause.IsPaused, "Esc did not pause");
            yield return Frames(3);
        }

        /// <summary>Presses <paramref name="button"/> the way Enter on a focused button does.</summary>
        private static IEnumerator Click(Button button)
        {
            using (var submit = NavigationSubmitEvent.GetPooled())
            {
                submit.target = button;
                button.SendEvent(submit);
            }

            yield return Frames(2);
        }

        private void AssertReadable(TextElement element, string name)
        {
            Assert.IsFalse(string.IsNullOrWhiteSpace(element.text), $"{name} is empty");
            Assert.AreEqual(DisplayStyle.Flex, element.resolvedStyle.display, $"{name} is hidden");
            Assert.AreEqual(Visibility.Visible, element.resolvedStyle.visibility, $"{name} is invisible");
            Assert.Greater(element.resolvedStyle.opacity, 0.5f, $"{name} is transparent");
            Assert.Greater(element.resolvedStyle.color.a, 0.5f, $"{name} text color is transparent");

            var font = element.resolvedStyle.unityFont;
            var fontAsset = element.resolvedStyle.unityFontDefinition.fontAsset;
            Assert.IsTrue(font != null || fontAsset != null, $"{name} resolves no font, so its text draws nothing");
            if (font != null)
            {
                foreach (var character in element.text)
                {
                    Assert.IsTrue(char.IsWhiteSpace(character) || font.HasCharacter(character), $"{name} font {font.name} has no glyph for '{character}'");
                }
            }

            var measured = element.MeasureTextSize(element.text, 0, VisualElement.MeasureMode.Undefined, 0, VisualElement.MeasureMode.Undefined);
            Assert.Greater(measured.x, 1f, $"{name} measures no text width");

            var bounds = element.worldBound;
            var root = Root.worldBound;
            Assert.Greater(bounds.width, 1f, $"{name} has no width");
            Assert.IsTrue(root.Contains(bounds.min) && root.Contains(bounds.max - Vector2.one), $"{name} at {bounds} is outside the screen {root}");

            // Judged as a share of the screen height, so the batch runner's small window and a Retina Game view agree.
            var pixelsAt720 = element.resolvedStyle.fontSize / root.height * ReferenceScreenHeight;
            Assert.GreaterOrEqual(pixelsAt720, MinimumPixelsAt720, $"{name} draws at {pixelsAt720:0.0} pixels on a 720-pixel-high screen");
        }

        private static bool IsShown(VisualElement element)
        {
            for (var current = element; current != null; current = current.parent)
            {
                if (current.resolvedStyle.display == DisplayStyle.None)
                {
                    return false;
                }
            }

            return true;
        }

        [UnityTest]
        public IEnumerator EscPausesAndShowsTheMenuWithResumeFocused()
        {
            yield return Load();
            yield return _player.Settle(new Vector3(0f, 0f, -8f));
            var paused = 0;
            _pause.Paused += () => paused++;
            yield return EscToPause();

            Assert.AreEqual(1, paused);
            Assert.IsTrue(_player.Session.Paused);
            Assert.AreEqual(0f, Time.timeScale);
            Assert.IsTrue(_player.Reader.HasUiOwner);
            Assert.IsFalse(_player.Reader.Input.Gameplay.enabled);
            Assert.AreEqual(CursorLockMode.None, UnityEngine.Cursor.lockState);

            var playtime = _player.Session.State.ActivePlaytimeSeconds;
            var start = _player.Motor.transform.position;
            Press(_keyboard.wKey);
            yield return Frames(30);
            Release(_keyboard.wKey);
            Assert.AreEqual(playtime, _player.Session.State.ActivePlaytimeSeconds, "playtime ran while paused");
            Assert.Less(Vector3.Distance(start, _player.Motor.transform.position), 0.001f, "W moved the player while paused");

            AssertReadable(Root.Q<Label>("title"), "the pause title");
            Assert.AreEqual(GameText.PauseTitle, Root.Q<Label>("title").text);
            var buttons = Root.Q("pause-main").Query<Button>().ToList();
            CollectionAssert.AreEqual(
                new[] { GameText.PauseResume, GameText.PauseHelp, GameText.PauseStartOver, GameText.PauseSaveAndExit },
                buttons.Select(b => b.text).ToArray());
            foreach (var button in buttons)
            {
                AssertReadable(button, button.text);
            }

            var resume = MenuButton("resume");
            Assert.AreSame(resume, resume.focusController.focusedElement, "Resume does not have focus");
            Assert.IsFalse(IsShown(Root.Q("pause-help")), "the help page shows on the main page");
        }

        [UnityTest]
        public IEnumerator ClickingResumeResumes()
        {
            yield return Load();
            var resumed = 0;
            _pause.Resumed += () => resumed++;
            yield return EscToPause();
            yield return Click(MenuButton("resume"));

            Assert.AreEqual(1, resumed);
            Assert.IsFalse(_pause.IsPaused);
            Assert.IsFalse(_player.Session.Paused);
            Assert.AreEqual(1f, Time.timeScale);
            Assert.IsFalse(_player.Reader.HasUiOwner);
            Assert.IsTrue(_player.Reader.Input.Gameplay.enabled);
            // A batch-mode player has no window, so it never reports a locked cursor; the Editor does.
            if (!Application.isBatchMode)
            {
                Assert.AreEqual(CursorLockMode.Locked, UnityEngine.Cursor.lockState);
            }

            Assert.IsFalse(IsShown(Root.Q("pause-screen")), "the menu still shows");
        }

        [UnityTest]
        public IEnumerator EscOnTheMainPageResumesToThePreviousTimeScale()
        {
            yield return Load();
            Time.timeScale = 0.5f;
            yield return EscToPause();
            Assert.AreEqual(0f, Time.timeScale);

            yield return Tap(_keyboard.escapeKey);
            Assert.IsFalse(_pause.IsPaused, "Esc on the main page did not resume");
            Assert.AreEqual(0.5f, Time.timeScale);
            Assert.IsFalse(_player.Session.Paused);
            Assert.IsTrue(_player.Reader.Input.Gameplay.enabled);

            var before = _player.Session.State.ActivePlaytimeSeconds;
            yield return PlayerTestSupport.Hold(0.2f, _ => { });
            Assert.Greater(_player.Session.State.ActivePlaytimeSeconds, before, "playtime did not run after resuming");
        }

        [UnityTest]
        public IEnumerator HelpShowsEveryLineAndEscOrBackReturns()
        {
            yield return Load();
            yield return EscToPause();
            yield return Click(MenuButton("help"));
            Assert.IsTrue(_pause.HelpShowing, "Help did not show the help page");
            yield return Frames(2);

            Assert.IsFalse(IsShown(Root.Q("pause-main")), "the buttons still show on the help page");
            var heading = Root.Q<Label>("help-title");
            Assert.AreEqual(GameText.HelpTitle, heading.text);
            AssertReadable(heading, "the help heading");
            var lines = Root.Q("help-lines").Query<Label>().ToList();
            CollectionAssert.AreEqual(GameText.HelpLines.ToArray(), lines.Select(l => l.text).ToArray());
            foreach (var line in lines)
            {
                AssertReadable(line, line.text);
            }

            var back = MenuButton("back");
            Assert.AreEqual(GameText.HelpBack, back.text);
            AssertReadable(back, "the Back button");
            Assert.AreSame(back, back.focusController.focusedElement, "Back does not have focus");

            yield return Tap(_keyboard.escapeKey);
            Assert.IsFalse(_pause.HelpShowing, "Esc on the help page did not return");
            Assert.IsTrue(_pause.IsPaused, "Esc on the help page resumed");
            yield return Frames(2);
            Assert.IsTrue(IsShown(MenuButton("resume")), "the buttons did not come back");

            yield return Click(MenuButton("help"));
            Assert.IsTrue(_pause.HelpShowing);
            yield return Click(back);
            Assert.IsFalse(_pause.HelpShowing, "Back did not return");
            Assert.IsTrue(_pause.IsPaused);
        }

        [UnityTest]
        public IEnumerator SaveAndExitRaisesExitingOnce()
        {
            yield return Load();
            var exiting = 0;
            var quits = 0;
            _pause.Exiting += () => exiting++;
            _pause.QuitHook = () => quits++;
            yield return EscToPause();
            yield return Click(MenuButton("save-and-exit"));
            _pause.SaveAndExit();

            Assert.AreEqual(1, exiting);
            Assert.AreEqual(1, quits);
        }

        [UnityTest]
        public IEnumerator FocusLossPausesOnce()
        {
            yield return Load();
            var paused = 0;
            _pause.Paused += () => paused++;
            _pause.OnFocusChanged(true);
            Assert.IsFalse(_pause.IsPaused, "gaining focus paused");

            _pause.OnFocusChanged(false);
            Assert.IsTrue(_pause.IsPaused, "focus loss did not pause");
            Assert.IsTrue(_player.Session.Paused);
            _pause.OnFocusChanged(false);
            _pause.Pause();
            Assert.AreEqual(1, paused);
        }

        [UnityTest]
        public IEnumerator MenuCallsOutsideThePauseDoNothing()
        {
            yield return Load();
            var resumed = 0;
            _pause.Resumed += () => resumed++;
            _pause.Resume();
            _pause.ShowHelp();
            _pause.ShowMain();
            Assert.AreEqual(0, resumed);
            Assert.IsFalse(_pause.IsPaused);
            Assert.IsFalse(_pause.HelpShowing);
            Assert.IsFalse(_player.Reader.HasUiOwner);
        }

        [UnityTest]
        public IEnumerator OpenUiStopsMovementAndCloseUiRestoresIt()
        {
            yield return Load();
            yield return _player.Settle(new Vector3(0f, 0f, -8f));
            var owner = new object();

            _player.Reader.OpenUi(owner);
            _player.Reader.OpenUi(owner);
            Assert.AreEqual(CursorLockMode.None, UnityEngine.Cursor.lockState);
            Assert.IsFalse(_player.Reader.Input.Gameplay.enabled);
            Assert.IsTrue(_player.Reader.Input.UI.enabled);
            var start = _player.Motor.transform.position;
            Press(_keyboard.wKey);
            yield return PlayerTestSupport.Hold(0.3f, _ => { });
            Release(_keyboard.wKey);
            yield return null;
            Assert.Less(Vector3.Distance(start, _player.Motor.transform.position), 0.001f, "W moved the player while a UI owner held input");

            _player.Reader.CloseUi(owner);
            _player.Reader.CloseUi(owner);
            Assert.IsFalse(_player.Reader.HasUiOwner);
            // A batch-mode player has no window, so it never reports a locked cursor; the Editor does.
            if (!Application.isBatchMode)
            {
                Assert.AreEqual(CursorLockMode.Locked, UnityEngine.Cursor.lockState);
            }

            Assert.IsTrue(_player.Reader.Input.Gameplay.enabled);
            start = _player.Motor.transform.position;
            Press(_keyboard.wKey);
            yield return PlayerTestSupport.Hold(0.3f, _ => { });
            Release(_keyboard.wKey);
            Assert.Greater(Vector3.Distance(start, _player.Motor.transform.position), 0.3f, "the player did not move after CloseUi");
        }
    }
}
