using System;
using System.Collections;
using System.Linq;
using System.Text.RegularExpressions;
using Golden.Core.Ids;
using Golden.Core.Persistence;
using Golden.Core.Services.Fakes;
using Golden.DevTools.Commands;
using Golden.DevTools.Panel;
using Golden.Runtime.Root;
using Golden.Runtime.Tests.Player;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.TestTools;
using UnityEngine.UIElements;

namespace Golden.Runtime.Tests.DevTools
{
    /// <summary>docs/specs/10-hud-and-devtools.md section 8: the developer panel and every HUD-2 command.</summary>
    public sealed class DevPanelTests : InputTestFixture
    {
        private const string Pile02Id = "pg-pile-02";
        private Keyboard _keyboard = null!;
        private PlayerTestSupport _player = new PlayerTestSupport();
        private DevPanel _panel = null!;
        private Action<string> _open = OpenSavesFolderCommand.Open;

        public override void Setup()
        {
            base.Setup();
            _keyboard = InputSystem.AddDevice<Keyboard>();
            InputSystem.AddDevice<Mouse>();
            _player = new PlayerTestSupport();
            _open = OpenSavesFolderCommand.Open;
        }

        public override void TearDown()
        {
            Time.timeScale = 1f;
            PlayerTestSupport.RestoreTime();
            SaveIsolation.Reset();
            OpenSavesFolderCommand.Open = _open;
            base.TearDown();
        }

        private IEnumerator Load()
        {
            yield return _player.Load();
            _panel = UnityEngine.Object.FindAnyObjectByType<DevPanel>();
            Assert.IsNotNull(_panel, "the playground has no DevPanel");
            yield return null;
        }

        private IEnumerator TapF1()
        {
            Press(_keyboard.f1Key);
            yield return null;
            Release(_keyboard.f1Key);
            yield return null;
        }

        private void Run(string group, string name) => _panel.Execute(group, name);

        [UnityTest]
        public IEnumerator F1OpensThePanelAndFreesTheCursorThenClosesIt()
        {
            yield return Load();
            Assert.IsFalse(_panel.IsOpen);
            yield return TapF1();
            Assert.IsTrue(_panel.IsOpen, "F1 did not open the panel");
            Assert.IsTrue(_player.Reader.HasUiOwner);
            Assert.AreEqual(CursorLockMode.None, UnityEngine.Cursor.lockState);
            var tree = _panel.GetComponent<UIDocument>().rootVisualElement;
            Assert.AreEqual(DisplayStyle.Flex, tree.Q("dev-panel").resolvedStyle.display);
            var headings = tree.Query<Label>(className: "dev-heading").ToList().Select(l => l.text).ToArray();
            CollectionAssert.AreEqual(new[] { "Hair", "Doors", "Equipment", "Container", "Economy", "Time", "Save", "Pantry", "View", "Boss", "Rooms", "Finds" }, headings);
            Assert.AreEqual(DevCommandCatalog.All.Count, tree.Q("dev-panel").Query<Button>(className: "dev-button").ToList().Count);

            yield return TapF1();
            Assert.IsFalse(_panel.IsOpen, "F1 did not close the panel");
            Assert.IsFalse(_player.Reader.HasUiOwner);
        }

        [UnityTest]
        public IEnumerator HairDoorAndEquipmentCommandsDoWhatTheySay()
        {
            yield return Load();
            var session = _player.Session;
            yield return _player.Settle(new Vector3(2f, 0f, -4.5f));
            _player.Look.LookAt(new Vector3(2f, 0.3f, -3f));
            yield return null;
            Run("Hair", "Clear aimed zone");
            Assert.AreEqual(0, session.Hair.Remaining(new ZoneId(Pile02Id)), 1e-9, "Clear aimed zone did not clear the pile in view");

            Run("Hair", "Refill all zones");
            Assert.Greater(session.Hair.Remaining(new ZoneId(Pile02Id)), 0);

            Run("Doors", "Open all doors");
            Assert.IsTrue(session.Doors.IsOpen(new DoorId("pg-door-east")));
            Assert.IsTrue(session.Doors.IsOpen(new DoorId("pg-door-west")));

            Run("Equipment", "Grant all tools");
            foreach (var tool in session.Definition.Equipment.Items)
            {
                Assert.IsTrue(session.Loadout.Owns(tool.Id), $"{tool.Id} was not granted");
            }

            Assert.AreEqual(session.Definition.Level.StartingEquipmentId, session.Loadout.Equipped.Id);
        }

        [UnityTest]
        public IEnumerator ContainerEconomyAndTimeCommandsDoWhatTheySay()
        {
            yield return Load();
            var session = _player.Session;
            Run("Container", "Fill");
            Assert.AreEqual(session.Container.CapacityHair, session.Container.ContentsHair, 1e-9);
            var coins = session.Economy.BalanceCoins;
            Run("Container", "Empty without payout");
            Assert.AreEqual(0, session.Container.ContentsHair, 1e-9);
            Assert.AreEqual(coins, session.Economy.BalanceCoins, "Empty paid out");

            var containers = session.Definition.Containers.Items;
            var start = containers.ToList().FindIndex(c => c.Id.Equals(session.Container.Current.Id));
            Run("Container", "Next container");
            Assert.AreEqual(containers[(start + 1) % containers.Count].Id, session.Container.Current.Id);
            for (var i = 1; i < containers.Count; i++)
            {
                Run("Container", "Next container");
            }

            Assert.AreEqual(containers[start].Id, session.Container.Current.Id, "Next container did not wrap");

            Run("Economy", "Add 100 coins");
            Assert.AreEqual(coins + 100m, session.Economy.BalanceCoins);
            Run("Economy", "Add 1,000 coins");
            Assert.AreEqual(coins + 1100m, session.Economy.BalanceCoins);
            Run("Economy", "Set coins to 0");
            Assert.AreEqual(0m, session.Economy.BalanceCoins);

            Run("Time", "Time scale 0.25");
            Assert.AreEqual(0.25f, Time.timeScale);
            Run("Time", "Time scale 4");
            Assert.AreEqual(4f, Time.timeScale);
            Run("Time", "Time scale 1");
            Assert.AreEqual(1f, Time.timeScale);
        }

        [UnityTest]
        public IEnumerator SaveCommandsSaveReloadDeleteAndOpenTheFolder()
        {
            var storage = new InMemorySaveStorage();
            GameRoot.SaveStorageOverride = () => storage;
            yield return Load();
            var slot = _player.Session.Definition.Level.SaveSlot;
            _player.Session.Economy.DevAddCoins(42m);
            Run("Save", "Save now");
            Assert.IsNotNull(storage.Read(slot));

            _player.Session.Economy.DevAddCoins(8m);
            Run("Save", "Reload");
            yield return null;
            yield return null;
            var root = UnityEngine.Object.FindAnyObjectByType<GameRoot>();
            Assert.AreEqual(LoadOutcome.LOADED, root.LoadOutcome);
            Assert.AreEqual(50m, root.Session!.Economy.BalanceCoins, "Reload did not save first");

            _panel = UnityEngine.Object.FindAnyObjectByType<DevPanel>();
            Run("Save", "Delete save and restart");
            Assert.IsNull(storage.Read(slot));
            yield return null;
            yield return null;
            root = UnityEngine.Object.FindAnyObjectByType<GameRoot>();
            Assert.AreEqual(LoadOutcome.NEW_GAME, root.LoadOutcome);
            Assert.AreEqual(0m, root.Session!.Economy.BalanceCoins);

            _panel = UnityEngine.Object.FindAnyObjectByType<DevPanel>();
            string? opened = null;
            OpenSavesFolderCommand.Open = path => opened = path;
            Run("Save", "Open saves folder");
            Assert.AreEqual(GameRoot.SavesFolder, opened);
        }

        [UnityTest]
        public IEnumerator AThrowingCommandLogsAnErrorAndThePanelStaysUsable()
        {
            yield return Load();
            _panel.Commands = DevCommandCatalog.All.Append(new ThrowingCommand()).ToList();
            yield return TapF1();
            LogAssert.Expect(LogType.Error, new Regex("Test/Throw failed: boom"));
            Run("Test", "Throw");
            Assert.IsTrue(_panel.IsOpen);
            var coins = _player.Session.Economy.BalanceCoins;
            Run("Economy", "Add 100 coins");
            Assert.AreEqual(coins + 100m, _player.Session.Economy.BalanceCoins);
            yield return TapF1();
        }

        private sealed class ThrowingCommand : IDevCommand
        {
            public string Group => "Test";

            public string Name => "Throw";

            public void Execute(DevContext context) => throw new InvalidOperationException("boom");
        }
    }
}
