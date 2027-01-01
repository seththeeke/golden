using System.Collections;
using System.Linq;
using System.Text.RegularExpressions;
using Golden.Core.Ids;
using Golden.Core.Persistence;
using Golden.Core.Services.Fakes;
using Golden.DevTools.Panel;
using Golden.Presentation.Equipment;
using Golden.Presentation.Hair;
using Golden.Runtime.Tests.Player;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.TestTools;

namespace Golden.Runtime.Tests.DevTools
{
    /// <summary>docs/specs/10-hud-and-devtools.md section 8: the HUD-3 overlays and commands.</summary>
    public sealed class OverlayTests : InputTestFixture
    {
        private const string Pile02Id = "pg-pile-02";
        private const string Pile04Id = "pg-pile-04";
        private Mouse _mouse = null!;
        private PlayerTestSupport _player = new PlayerTestSupport();
        private DevPanel _panel = null!;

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

        private IEnumerator Load()
        {
            yield return _player.Load();
            _panel = Object.FindAnyObjectByType<DevPanel>();
            Assert.IsNotNull(_panel, "the playground has no DevPanel");
            yield return null;
        }

        private static IEnumerator Wait(float seconds)
        {
            var end = Time.unscaledTime + seconds;
            while (Time.unscaledTime < end)
            {
                yield return null;
            }
        }

        [UnityTest]
        public IEnumerator ZoneLabelsShowEveryZoneAndFallAsHairGoes()
        {
            yield return Load();
            var session = _player.Session;
            Assert.IsFalse(_panel.ZoneLabels.IsOn);
            _panel.Execute("Hair", "Toggle zone labels");
            Assert.IsTrue(_panel.ZoneLabels.IsOn);
            var labels = _panel.ZoneLabels.Labels;
            Assert.AreEqual(session.Definition.Level.Zones.Count, labels.Count);
            var pile04 = labels.Single(l => l.text.StartsWith(Pile04Id + "\n"));
            Assert.AreEqual($"{Pile04Id}\n150 / 150\n0% clean", pile04.text);
            Assert.AreEqual(0.04f, pile04.characterSize);

            session.Hair.Remove(new ZoneId(Pile04Id), 75);
            yield return Wait(0.3f);
            Assert.AreEqual($"{Pile04Id}\n75 / 150\n50% clean", pile04.text);

            _panel.Execute("Hair", "Toggle zone labels");
            yield return null;
            Assert.IsFalse(_panel.ZoneLabels.IsOn);
            Assert.AreEqual(0, _panel.ZoneLabels.Labels.Count);
        }

        [UnityTest]
        public IEnumerator TheStateInspectorShowsACurrentVersionSaveThatLoads()
        {
            yield return Load();
            _player.Session.Economy.DevAddCoins(12m);
            _panel.Execute("View", "Toggle state inspector");
            Assert.IsTrue(_panel.StateInspector.IsOn);
            var json = _panel.StateInspector.Json;
            StringAssert.Contains("\"schemaVersion\": " + Golden.Core.Persistence.SaveMigrations.CurrentSchemaVersion, json);

            var storage = new InMemorySaveStorage();
            var slot = _player.Session.Definition.Level.SaveSlot;
            storage.WriteAtomic(slot, json);
            var services = _player.Session.Services;
            var loaded = SaveLoader.Load(_player.Session.Definition, storage, services.Clock, services.Random, services.Log);
            Assert.AreEqual(LoadOutcome.LOADED, loaded.Outcome);
            Assert.AreEqual(12m, loaded.State.Wallet.BalanceCoins);

            _panel.StateInspector.Copy();
            Assert.AreEqual(json, GUIUtility.systemCopyBuffer);
            _panel.Execute("View", "Toggle state inspector");
            Assert.IsFalse(_panel.StateInspector.IsOn);
        }

        [UnityTest]
        public IEnumerator TheServiceListNamesEveryService()
        {
            yield return Load();
            _panel.Execute("View", "Toggle service list");
            Assert.IsTrue(_panel.ServiceList.IsOn);
            var lines = _panel.ServiceList.Lines;
            Assert.AreEqual(4, lines.Count);
            StringAssert.StartsWith("Clock: SystemClock, ", lines[0]);
            StringAssert.StartsWith("Random: SeededRandom, ", lines[1]);
            StringAssert.StartsWith("Log: UnityGameLog, ", lines[2]);
            // PlayMode tests run on in-memory saves (docs/specs/09-persistence.md rule 3.8).
            StringAssert.StartsWith("SaveStorage: InMemorySaveStorage, ", lines[3]);
        }

        [UnityTest]
        public IEnumerator TheFpsOverlayReportsFramesAndTheWorstFrame()
        {
            yield return Load();
            _panel.Execute("View", "Toggle FPS");
            Assert.IsTrue(_panel.FpsOverlay.IsOn);
            yield return Wait(0.7f);
            StringAssert.IsMatch(@"^\d+ FPS  worst \d+\.\d ms$", _panel.FpsOverlay.Text);
            _panel.Execute("View", "Toggle FPS");
            Assert.IsFalse(_panel.FpsOverlay.IsOn);
        }

        [UnityTest]
        public IEnumerator HidingPresentationKeepsTheGamePlayableAndRestoresExactly()
        {
            yield return Load();
            var session = _player.Session;
            var presentation = Object.FindObjectsByType<MonoBehaviour>(FindObjectsInactive.Exclude)
                .Where(b => b.enabled && b.GetType().Assembly.GetName().Name == "Golden.Presentation")
                .ToList();
            Assert.Greater(presentation.Count, 0);
            var pile = Object.FindObjectsByType<HairPileVisual>(FindObjectsInactive.Exclude).First();
            var held = Object.FindAnyObjectByType<HeldToolView>();

            _panel.Execute("View", "Toggle presentation");
            Assert.IsTrue(_panel.PresentationToggle.PresentationHidden);
            yield return null;
            foreach (var behaviour in presentation)
            {
                Assert.IsFalse(behaviour.enabled, $"{behaviour.GetType().Name} on {behaviour.name} stayed enabled");
            }

            Assert.IsTrue(pile.GetComponentsInChildren<Renderer>().All(r => !r.enabled), "a pile renderer stayed visible");
            Assert.IsTrue(held.GetComponentsInChildren<Renderer>().All(r => !r.enabled), "a held tool renderer stayed visible");

            yield return _player.Settle(new Vector3(2f, 0f, -4.5f));
            _player.Look.LookAt(new Vector3(2f, 0.3f, -3f));
            yield return null;
            var before = session.Hair.Remaining(new ZoneId(Pile02Id));
            Press(_mouse.leftButton);
            yield return null;
            Release(_mouse.leftButton);
            yield return Wait(0.2f);
            Assert.Less(session.Hair.Remaining(new ZoneId(Pile02Id)), before, "collection stopped with presentation hidden");
            Assert.Greater(session.Container.ContentsHair, 0);
            Assert.AreEqual(Golden.Core.Economy.DepositOutcome.DEPOSITED, session.Economy.Deposit().Outcome);

            _panel.Execute("View", "Toggle presentation");
            Assert.IsFalse(_panel.PresentationToggle.PresentationHidden);
            yield return null;
            foreach (var behaviour in presentation)
            {
                Assert.IsTrue(behaviour.enabled, $"{behaviour.GetType().Name} on {behaviour.name} was not restored");
            }

            Assert.IsTrue(pile.GetComponentsInChildren<Renderer>().Any(r => r.enabled), "the pile did not come back");
        }

        [UnityTest]
        public IEnumerator GrantEverythingRaisesEveryOfferToItsMaximum()
        {
            yield return Load();
            var session = _player.Session;
            _panel.Execute("Pantry", "Grant everything");
            foreach (var offer in session.Definition.Market.Items.Where(o => !o.Common.DevOnly || session.Market.DevMarketEnabled))
            {
                Assert.AreEqual(offer.Common.CostsCoins.Count, session.Market.Level(offer.Common.Id), $"{offer.Common.Id} is below its maximum");
            }
        }
    }
}
