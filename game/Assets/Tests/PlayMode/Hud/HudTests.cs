using System.Collections;
using Golden.Core.Ids;
using Golden.Runtime.Hud;
using Golden.Runtime.Tests.Player;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;
using UnityEngine.UIElements;

namespace Golden.Runtime.Tests.Hud
{
    /// <summary>docs/specs/10-hud-and-devtools.md section 8: the HUD elements that exist without PLR-3.</summary>
    public sealed class HudTests
    {
        private PlayerTestSupport _player = new PlayerTestSupport();
        private HudController _hud = null!;

        private IEnumerator Load()
        {
            _player = new PlayerTestSupport();
            yield return _player.Load();
            _hud = Object.FindAnyObjectByType<HudController>();
            Assert.IsNotNull(_hud, "the playground has no Hud");
            yield return null;
        }

        [TearDown]
        public void TearDown() => PlayerTestSupport.RestoreTime();

        private T Element<T>(string name) where T : VisualElement
        {
            var element = _hud.GetComponent<UIDocument>().rootVisualElement.Q<T>(name);
            Assert.IsNotNull(element, $"Hud.uxml has no {name}");
            return element;
        }

        private static void AssertColor(Color expected, Color actual)
        {
            Assert.AreEqual(expected.r, actual.r, 0.01f, $"red of {actual}");
            Assert.AreEqual(expected.g, actual.g, 0.01f, $"green of {actual}");
            Assert.AreEqual(expected.b, actual.b, 0.01f, $"blue of {actual}");
        }

        [UnityTest]
        public IEnumerator ShowsStartingValues()
        {
            yield return Load();
            Assert.IsTrue(_hud.IsVisible);
            Assert.AreEqual("0.0 coins", _hud.CoinsText);
            Assert.AreEqual("Clean 0%", _hud.CleanlinessText);
            Assert.AreEqual("Phanny Pack  0 / 100", _hud.ContainerText);
            Assert.AreEqual("Tweezers  Targeted, Click", _hud.EquipmentText);
            Assert.IsNull(_hud.PromptText);

            Assert.AreEqual("0.0 coins", Element<Label>("coins").text);
            Assert.AreEqual("Clean 0%", Element<Label>("cleanliness-label").text);
            Assert.AreEqual("Phanny Pack  0 / 100", Element<Label>("container-label").text);
            Assert.AreEqual("Tweezers  Targeted, Click", Element<Label>("equipment").text);
        }

        [UnityTest]
        public IEnumerator CoinsRoundDownToOneDecimal()
        {
            yield return Load();
            _player.Session.Economy.DevAddCoins(9.57m);
            Assert.AreEqual("9.5 coins", _hud.CoinsText);
            yield return null;
            Assert.AreEqual("9.5 coins", Element<Label>("coins").text);
        }

        [UnityTest]
        public IEnumerator AFullContainerShowsItsCapacityAndARedBar()
        {
            yield return Load();
            _player.Session.Container.DevFill();
            Assert.AreEqual("Phanny Pack  100 / 100", _hud.ContainerText);
            yield return null;
            var fill = Element<VisualElement>("container-fill");
            AssertColor(new Color32(0xE5, 0x39, 0x35, 0xFF), fill.style.backgroundColor.value);
            Assert.AreEqual(100f, fill.style.width.value.value, 0.01f);
            Assert.AreEqual(LengthUnit.Percent, fill.style.width.value.unit);
        }

        [UnityTest]
        public IEnumerator ClearingHalfTheHairShowsHalfClean()
        {
            yield return Load();

            // 300 + 200 + 60 + 80 = 640 of the playground's 1,270 hair, 50.4% (docs/specs/14-furniture.md section 5).
            _player.Session.Hair.DevClear(new ZoneId("pg-pile-05"));
            _player.Session.Hair.DevClear(new ZoneId("pg-pile-09"));
            _player.Session.Hair.DevClear(new ZoneId("pg-pile-07"));
            _player.Session.Hair.DevClear(new ZoneId("pg-drape-couch"));
            Assert.AreEqual("Clean 50%", _hud.CleanlinessText);
            yield return null;
            Assert.AreEqual("Clean 50%", Element<Label>("cleanliness-label").text);
            Assert.AreEqual(50f, Element<VisualElement>("cleanliness-fill").style.width.value.value, 0.01f);
        }

        [UnityTest]
        public IEnumerator PlaytimeCountsWholeSeconds()
        {
            yield return Load();
            var state = _player.Session.State;
            Assert.Less(state.ActivePlaytimeSeconds, 1.0, "the playground took too long to start");
            var waited = 0f;
            while (waited < 5f && state.ActivePlaytimeSeconds < 2.0)
            {
                yield return null;
                waited += Time.deltaTime;
            }

            yield return null;
            Assert.Less(state.ActivePlaytimeSeconds, 3.0);
            Assert.AreEqual("0:00:02", _hud.PlaytimeText);
            Assert.AreEqual("0:00:02", Element<Label>("playtime").text);
        }

        [UnityTest]
        public IEnumerator OpeningAUiHidesTheHud()
        {
            yield return Load();
            var owner = new object();
            _player.Reader.OpenUi(owner);
            yield return null;
            Assert.IsFalse(_hud.IsVisible);
            Assert.AreEqual(DisplayStyle.None, _hud.GetComponent<UIDocument>().rootVisualElement.style.display.value);

            _player.Reader.CloseUi(owner);
            yield return null;
            Assert.IsTrue(_hud.IsVisible);
            Assert.AreEqual(DisplayStyle.Flex, _hud.GetComponent<UIDocument>().rootVisualElement.style.display.value);
        }

        [UnityTest]
        public IEnumerator ThreeMessagesStackAndAFourthDropsTheFirst()
        {
            yield return Load();
            _hud.ShowMessage("one");
            _hud.ShowMessage("two");
            _hud.ShowMessage("three");
            yield return null;
            Assert.AreEqual(3, _hud.Messages.Count);
            Assert.AreEqual("one", _hud.Messages[0].Text);
            Assert.AreEqual("three", _hud.Messages[2].Text);
            Assert.AreEqual(3, Element<VisualElement>("messages").childCount);

            _hud.ShowMessage("four");
            yield return null;
            Assert.AreEqual(3, _hud.Messages.Count);
            Assert.AreEqual("two", _hud.Messages[0].Text);
            Assert.AreEqual("three", _hud.Messages[1].Text);
            Assert.AreEqual("four", _hud.Messages[2].Text);
            var labels = Element<VisualElement>("messages");
            Assert.AreEqual("two", ((Label)labels[0]).text);
            Assert.AreEqual("four", ((Label)labels[2]).text);
        }

        [UnityTest]
        public IEnumerator MessagesExpireAfterMessageSeconds()
        {
            yield return Load();
            _hud.ShowMessage("one");
            var waited = 0f;
            while (waited < 10f && _hud.Messages.Count > 0)
            {
                yield return null;
                waited += Time.unscaledDeltaTime;
            }

            Assert.AreEqual(0, _hud.Messages.Count);
            Assert.AreEqual(3f, waited, 0.1f);
        }

        [UnityTest]
        public IEnumerator SetPromptAndSetCrosshairUpdateTheElements()
        {
            yield return Load();
            _player.Motor.GetComponent<Golden.Runtime.Interaction.InteractionScanner>().enabled = false;
            _player.Motor.GetComponent<Golden.Runtime.Collection.CollectionDriver>().enabled = false;
            _hud.SetPrompt("E  Test", true);
            _hud.SetCrosshair(true, 0.5f);
            yield return null;
            var prompt = Element<Label>("prompt");
            Assert.AreEqual("E  Test", prompt.text);
            Assert.AreEqual(DisplayStyle.Flex, prompt.style.display.value);
            Assert.IsTrue(_hud.CrosshairFilled);
            Assert.IsTrue(Element<VisualElement>("crosshair").ClassListContains("crosshair--filled"));
            Assert.AreEqual(DisplayStyle.Flex, Element<VisualElement>("crosshair-cooldown").style.display.value);

            _hud.SetPrompt("Not now", false);
            Assert.IsFalse(_hud.PromptUsable);
            AssertColor(new Color32(0x9E, 0x9E, 0x9E, 0xFF), prompt.style.color.value);

            _hud.SetPrompt(null, false);
            _hud.SetCrosshair(false, 0f);
            Assert.IsNull(_hud.PromptText);
            Assert.AreEqual(DisplayStyle.None, prompt.style.display.value);
            Assert.IsTrue(Element<VisualElement>("crosshair").ClassListContains("crosshair--hollow"));
            Assert.AreEqual(DisplayStyle.None, Element<VisualElement>("crosshair-cooldown").style.display.value);
        }
    }
}
