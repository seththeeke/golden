using System.Collections;
using Golden.Runtime.Hud;
using Golden.Runtime.Text;
using Golden.Runtime.Tests.Player;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.TestTools;
using UnityEngine.UIElements;

namespace Golden.Runtime.Tests.Hud
{
    /// <summary>
    /// Guards that the HUD and the help prompt draw readable glyphs in the playground, not only hold strings:
    /// each label resolves a font that has its characters, lays out with a real size, and sits on screen.
    /// </summary>
    public sealed class HudReadabilityTests : InputTestFixture
    {
        private const float MinimumPixelsAt720 = 14f;
        private const float ReferenceScreenHeight = 720f;

        private readonly string[] _corners = { "coins", "cleanliness-label", "playtime", "container-label", "equipment" };
        private PlayerTestSupport _player = new PlayerTestSupport();
        private UIDocument _document = null!;

        private Mouse _mouse = null!;

        public override void Setup()
        {
            base.Setup();
            InputSystem.AddDevice<Keyboard>();
            _mouse = InputSystem.AddDevice<Mouse>();
        }

        public override void TearDown()
        {
            PlayerTestSupport.RestoreTime();
            base.TearDown();
        }

        private IEnumerator Load()
        {
            _player = new PlayerTestSupport();
            yield return _player.Load();
            var hud = Object.FindAnyObjectByType<HudController>();
            Assert.IsNotNull(hud, "the playground has no Hud");
            _document = hud.GetComponent<UIDocument>();
            yield return null;
            yield return null;
        }

        private void AssertReadable(string name)
        {
            var label = _document.rootVisualElement.Q<Label>(name);
            Assert.IsNotNull(label, $"Hud.uxml has no {name}");
            AssertReadable(label, name);
        }

        private void AssertReadable(Label label, string name)
        {
            Assert.IsFalse(string.IsNullOrWhiteSpace(label.text), $"{name} is empty");
            Assert.AreEqual(DisplayStyle.Flex, label.resolvedStyle.display, $"{name} is hidden");
            Assert.AreEqual(Visibility.Visible, label.resolvedStyle.visibility, $"{name} is invisible");
            Assert.Greater(label.resolvedStyle.opacity, 0.5f, $"{name} is transparent");
            Assert.Greater(label.resolvedStyle.color.a, 0.5f, $"{name} text color is transparent");

            var font = label.resolvedStyle.unityFont;
            var fontAsset = label.resolvedStyle.unityFontDefinition.fontAsset;
            Assert.IsTrue(font != null || fontAsset != null, $"{name} resolves no font, so its text draws nothing");
            if (font != null)
            {
                foreach (var character in label.text)
                {
                    Assert.IsTrue(char.IsWhiteSpace(character) || font.HasCharacter(character), $"{name} font {font.name} has no glyph for '{character}'");
                }
            }

            var measured = label.MeasureTextSize(label.text, 0, VisualElement.MeasureMode.Undefined, 0, VisualElement.MeasureMode.Undefined);
            Assert.Greater(measured.x, 1f, $"{name} measures no text width");

            var bounds = label.worldBound;
            var root = _document.rootVisualElement.worldBound;
            Assert.Greater(bounds.width, 1f, $"{name} has no width");
            Assert.IsTrue(root.Contains(bounds.min) && root.Contains(bounds.max - Vector2.one), $"{name} at {bounds} is outside the screen {root}");

            // Judged as a share of the screen height, so the batch runner's small window and a Retina Game view agree.
            var pixelsAt720 = label.resolvedStyle.fontSize / root.height * ReferenceScreenHeight;
            Assert.GreaterOrEqual(pixelsAt720, MinimumPixelsAt720, $"{name} draws at {pixelsAt720:0.0} pixels on a 720-pixel-high screen");
        }

        [UnityTest]
        public IEnumerator EveryCornerLabelDrawsReadableText()
        {
            yield return Load();
            foreach (var name in _corners)
            {
                AssertReadable(name);
            }
        }

        [UnityTest]
        public IEnumerator TheBinPromptDrawsReadableHelpText()
        {
            yield return Load();
            _player.Session.Container.Add(37);
            yield return _player.Settle(new Vector3(-1.5f, 0f, -7.9f));
            _player.Look.LookAt(new Vector3(-1.5f, 0.5f, -9.3f));
            yield return null;
            yield return null;
            yield return null;
            var prompt = _document.rootVisualElement.Q<Label>("prompt");
            StringAssert.Contains("Deposit hair", prompt.text);
            AssertReadable("prompt");
        }

        [UnityTest]
        public IEnumerator ADeniedClickDrawsReadableHelpText()
        {
            yield return Load();
            _player.Session.Container.DevFill();
            yield return _player.Settle(new Vector3(2f, 0f, -4.5f));
            _player.Look.LookAt(new Vector3(2f, 0.3f, -3f));
            yield return null;
            Press(_mouse.leftButton);
            yield return null;
            Release(_mouse.leftButton);
            yield return null;
            var shown = _document.rootVisualElement.Q("messages").Query<Label>().Where(l => l.text == GameText.ContainerFull && l.resolvedStyle.display == DisplayStyle.Flex).First();
            Assert.IsNotNull(shown, "a denied click shows no help message");
            AssertReadable(shown, "the container full message");
        }
    }
}
