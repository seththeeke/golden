using System.Collections;
using System.Diagnostics;
using System.Linq;
using Golden.Core.Ids;
using Golden.Core.Persistence;
using Golden.Core.Services.Fakes;
using Golden.Runtime.Persistence;
using Golden.Runtime.Player;
using Golden.Runtime.Root;
using Golden.Runtime.Tests.Player;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;

namespace Golden.Runtime.Tests.Persistence
{
    /// <summary>docs/specs/09-persistence.md section 8: saving and loading in the playground across scene reloads.</summary>
    public sealed class SavePlayTests
    {
        private const string Garbage = "{ not a save";
        private PlayerTestSupport _player = new PlayerTestSupport();
        private InMemorySaveStorage _storage = new InMemorySaveStorage();

        private string Slot => _player.Session.Definition.Level.SaveSlot;

        [SetUp]
        public void ShareOneStorage()
        {
            _player = new PlayerTestSupport();
            _storage = new InMemorySaveStorage();
            var storage = _storage;
            GameRoot.SaveStorageOverride = () => storage;
        }

        [TearDown]
        public void Isolate()
        {
            SaveIsolation.Reset();
            PlayerTestSupport.RestoreTime();
        }

        private static GameRoot Root => Object.FindAnyObjectByType<GameRoot>();

        [UnityTest]
        public IEnumerator ProgressSurvivesAReload()
        {
            yield return _player.Load();
            Assert.AreEqual(LoadOutcome.NEW_GAME, Root.LoadOutcome);
            var session = _player.Session;
            session.Economy.DevAddCoins(5m);
            Assert.AreEqual(Golden.Core.Market.PurchaseOutcome.PURCHASED, session.Market.Purchase(new CatalogItemId("lint-roller")).Outcome);
            var zone = new ZoneId("pg-pile-02");
            session.Hair.DevClear(zone);
            var balance = session.Economy.BalanceCoins;
            yield return null;
            Assert.IsNotNull(_storage.Read(Slot), "the purchase did not save by the end of the frame");

            yield return _player.Load();
            session = _player.Session;
            Assert.AreEqual(LoadOutcome.LOADED, Root.LoadOutcome);
            Assert.AreEqual(balance, session.Economy.BalanceCoins);
            Assert.IsTrue(session.Loadout.Owns(new EquipmentId("lint-roller")));
            Assert.AreEqual(new EquipmentId("lint-roller"), session.Loadout.Equipped.Id);
            Assert.AreEqual(0, session.Hair.Remaining(zone), 1e-9);
            Assert.AreEqual(1, session.Market.Level(new CatalogItemId("lint-roller")));
        }

        [UnityTest]
        public IEnumerator AGarbageMainWithAValidBackupRestoresAndSaysSo()
        {
            yield return _player.Load();
            _player.Session.Economy.DevAddCoins(7m);
            _player.Session.Saves.SaveNow(SaveTrigger.MANUAL);
            _storage.WriteAtomic(Slot, Garbage);

            // The loader logs the rejected main file as an error (rule 3.5.4).
            LogAssert.ignoreFailingMessages = true;
            yield return _player.Load();
            LogAssert.ignoreFailingMessages = false;
            Assert.AreEqual(LoadOutcome.RESTORED_BACKUP, Root.LoadOutcome);
            Assert.AreEqual(7m, _player.Session.Economy.BalanceCoins);
            Assert.AreEqual(1, Root.GetComponent<SaveLifecycle>().MessagesShown);
            Assert.IsTrue(_storage.Files.Keys.Any(name => name.Contains("corrupt")), "the damaged main file was not kept");
        }

        [UnityTest]
        public IEnumerator GarbageInBothStartsNewAndKeepsBothDamagedFiles()
        {
            yield return _player.Load();
            _storage.WriteAtomic(Slot, Garbage);
            _storage.WriteAtomic(Slot, Garbage);
            LogAssert.ignoreFailingMessages = true;
            yield return _player.Load();
            LogAssert.ignoreFailingMessages = false;
            Assert.AreEqual(LoadOutcome.NEW_AFTER_CORRUPTION, Root.LoadOutcome);
            Assert.AreEqual(1, Root.GetComponent<SaveLifecycle>().MessagesShown);
            Assert.AreEqual(2, _storage.Files.Keys.Count(name => name.Contains("corrupt")));
        }

        [UnityTest]
        public IEnumerator PausingWritesASave()
        {
            yield return _player.Load();
            SaveTrigger? trigger = null;
            using (_player.Session.Events.Subscribe<GameSaved>(saved => trigger = saved.Trigger))
            {
                var pause = Object.FindAnyObjectByType<PauseController>();
                pause.Pause();
                yield return null;
                Assert.AreEqual(SaveTrigger.PAUSE, trigger);
                Assert.IsNotNull(_storage.Read(Slot));
                pause.Resume();
            }
        }

        [UnityTest]
        public IEnumerator StartOverDeletesTheSaveAndReloadsIntoANewGame()
        {
            yield return _player.Load();
            var session = _player.Session;
            session.Economy.DevAddCoins(5m);
            Assert.AreEqual(Golden.Core.Market.PurchaseOutcome.PURCHASED, session.Market.Purchase(new CatalogItemId("lint-roller")).Outcome);
            session.Hair.DevClear(new ZoneId("pg-pile-02"));
            session.Saves.SaveNow(SaveTrigger.MANUAL);
            session.Saves.SaveNow(SaveTrigger.MANUAL);

            var pause = Object.FindAnyObjectByType<PauseController>();
            pause.Pause();
            pause.ConfirmStartOver();
            Assert.IsNotNull(_storage.Read(Slot), "Start Over acted without the confirmation");
            pause.ShowStartOver();
            Assert.IsTrue(pause.ConfirmShowing);
            pause.ShowMain();
            Assert.IsFalse(pause.ConfirmShowing);
            pause.ShowStartOver();
            pause.ConfirmStartOver();
            Assert.IsNull(_storage.Read(Slot));
            Assert.IsNull(_storage.ReadBackup(Slot));
            Assert.AreEqual(1f, Time.timeScale, "Start Over left time stopped");

            yield return null;
            yield return null;
            var root = Root;
            Assert.IsNotNull(root.Session);
            Assert.AreEqual(LoadOutcome.NEW_GAME, root.LoadOutcome);
            session = root.Session!;
            Assert.AreEqual(0m, session.Economy.BalanceCoins);
            Assert.IsFalse(session.Loadout.Owns(new EquipmentId("lint-roller")));
            Assert.Greater(session.Hair.Remaining(new ZoneId("pg-pile-02")), 0);
            Assert.AreEqual(0, session.Market.Level(new CatalogItemId("lint-roller")));
        }

        [UnityTest]
        public IEnumerator SavingTheWholePlaygroundTakesUnderFiveMilliseconds()
        {
            yield return _player.Load();
            var saves = _player.Session.Saves;
            for (var i = 0; i < 3; i++)
            {
                saves.SaveNow(SaveTrigger.MANUAL);
            }

            const int Runs = 20;
            var watch = Stopwatch.StartNew();
            for (var i = 0; i < Runs; i++)
            {
                saves.SaveNow(SaveTrigger.MANUAL);
            }

            var milliseconds = watch.Elapsed.TotalMilliseconds / Runs;
            UnityEngine.Debug.Log($"[Save] one playground save took {milliseconds:0.000} ms");
            Assert.Less(milliseconds, 5.0);
        }
    }
}
