using System;
using Golden.Core.Economy;
using Golden.Core.Equipment;
using Golden.Core.Ids;
using Golden.Core.Market;
using Golden.Core.Persistence;
using Golden.Core.Services.Fakes;
using Golden.Core.Session;
using Golden.Core.Testing;
using Golden.Core.Tests.Support;
using NUnit.Framework;

namespace Golden.Core.Tests.Persistence
{
    public sealed class SaveSystemTests
    {
        private const string Slot = "test-level";
        private InMemorySaveStorage _storage = null!;
        private RecordingGameLog _log = null!;
        private GameSession _session = null!;
        private EventRecorder _events = null!;

        [SetUp]
        public void Create()
        {
            _storage = new InMemorySaveStorage();
            _log = new RecordingGameLog();
            _session = TestDefinitions.Session(services: TestDefinitions.Services(_log, _storage));
            _events = new EventRecorder(_session.Events).Track<GameSaved>().Track<SaveFailed>();
        }

        private void Deposit(double hair)
        {
            _session.State.Container.ContentsHair = hair;
            Assert.AreEqual(DepositOutcome.DEPOSITED, _session.Economy.Deposit().Outcome);
        }

        [Test]
        public void ADepositRequestsASaveAndFlushWritesOnce()
        {
            Deposit(50);
            Assert.IsTrue(_session.Saves.IsPending);
            CollectionAssert.IsEmpty(_storage.Files);
            _session.Saves.Flush();
            Assert.IsFalse(_session.Saves.IsPending);
            CollectionAssert.AreEqual(new[] { new GameSaved(Slot, SaveTrigger.DEPOSIT) }, _events.Recorded);
            var saved = SaveJson.ToSaveData(SaveJson.Parse(_storage.Read(Slot)!));
            Assert.AreEqual(5m, saved.Wallet.BalanceCoins);
            Assert.AreEqual(TestDefinitions.Epoch, saved.LastSavedAtUtc);
            _session.Saves.Flush();
            Assert.AreEqual(1, _events.Recorded.Count);
            Assert.IsNull(_storage.ReadBackup(Slot));
        }

        [Test]
        public void APurchaseRequestsASave()
        {
            _session.State.Wallet.BalanceCoins = 5;
            Assert.AreEqual(PurchaseOutcome.PURCHASED, _session.Market.Purchase(new CatalogItemId("long-reach")).Outcome);
            _session.Saves.Flush();
            CollectionAssert.AreEqual(new[] { new GameSaved(Slot, SaveTrigger.PURCHASE) }, _events.Recorded);
        }

        [Test]
        public void AnEquipRequestsASave()
        {
            _session.Loadout.Grant(new EquipmentId("lint-roller"));
            _session.Saves.Flush();
            _events.Clear();
            Assert.AreEqual(EquipResult.EQUIPPED, _session.Loadout.Equip(new EquipmentId("tweezers")));
            _session.Saves.Flush();
            CollectionAssert.AreEqual(new[] { new GameSaved(Slot, SaveTrigger.EQUIP) }, _events.Recorded);
        }

        [Test]
        public void ThreeTriggersInOneFrameWriteOnceWithTheFirstTrigger()
        {
            Deposit(50);
            _session.Saves.RequestSave(SaveTrigger.PAUSE);
            _session.Saves.RequestSave(SaveTrigger.AUTOSAVE);
            _session.Saves.Flush();
            CollectionAssert.AreEqual(new[] { new GameSaved(Slot, SaveTrigger.DEPOSIT) }, _events.Recorded);
            Assert.IsNull(_storage.ReadBackup(Slot));
        }

        [Test]
        public void AutosaveAfterSixtySecondsOfTicks()
        {
            for (var i = 0; i < 59; i++)
            {
                _session.Tick(1);
            }

            Assert.IsFalse(_session.Saves.IsPending);
            _session.Tick(1);
            Assert.IsTrue(_session.Saves.IsPending);
            _session.Saves.Flush();
            CollectionAssert.AreEqual(new[] { new GameSaved(Slot, SaveTrigger.AUTOSAVE) }, _events.Recorded);
            _session.Tick(59.5);
            Assert.IsFalse(_session.Saves.IsPending);
            _session.Tick(0.5);
            Assert.IsTrue(_session.Saves.IsPending);
        }

        [Test]
        public void NoAutosaveWhilePaused()
        {
            _session.Tick(30);
            _session.Paused = true;
            _session.Tick(600);
            Assert.IsFalse(_session.Saves.IsPending);
            _session.Paused = false;
            _session.Tick(30);
            Assert.IsTrue(_session.Saves.IsPending);
        }

        [Test]
        public void TheAutosaveIntervalComesFromTheDefinition()
        {
            var definition = TestDefinitions.Game() with { Persistence = new PersistenceDefinition(5) };
            var session = TestDefinitions.Session(definition);
            session.Tick(4.9);
            Assert.IsFalse(session.Saves.IsPending);
            session.Tick(0.1);
            Assert.IsTrue(session.Saves.IsPending);
        }

        [Test]
        public void SaveNowWritesAndClearsPending()
        {
            Deposit(50);
            _session.Saves.SaveNow(SaveTrigger.QUIT);
            Assert.IsFalse(_session.Saves.IsPending);
            CollectionAssert.AreEqual(new[] { new GameSaved(Slot, SaveTrigger.QUIT) }, _events.Recorded);
            _session.Saves.Flush();
            Assert.AreEqual(1, _events.Recorded.Count);
            _session.Saves.SaveNow(SaveTrigger.FOCUS_LOST);
            Assert.AreEqual(new GameSaved(Slot, SaveTrigger.FOCUS_LOST), _events.Recorded[1]);
            Assert.IsNotNull(_storage.ReadBackup(Slot));
        }

        [Test]
        public void AFailingStoragePublishesSaveFailedAndTheNextTriggerRetries()
        {
            _storage.FailWrites = true;
            Deposit(50);
            _session.Saves.Flush();
            Assert.IsFalse(_session.Saves.IsPending);
            var failed = _events.Of<SaveFailed>();
            Assert.AreEqual(1, failed.Count);
            Assert.AreEqual(Slot, failed[0].Slot);
            StringAssert.Contains("writes are failing", failed[0].Detail);
            Assert.AreEqual(new LogEntry(LogLevel.ERROR, "Save", failed[0].Detail), _log.Entries[_log.Entries.Count - 1]);
            CollectionAssert.IsEmpty(_events.Of<GameSaved>());
            Assert.IsNull(_storage.Read(Slot));

            _storage.FailWrites = false;
            _session.Saves.RequestSave(SaveTrigger.MANUAL);
            _session.Saves.Flush();
            CollectionAssert.AreEqual(new[] { new GameSaved(Slot, SaveTrigger.MANUAL) }, _events.Of<GameSaved>());
            Assert.IsNotNull(_storage.Read(Slot));
        }

        [Test]
        public void GameSavedCarriesTheTrigger()
        {
            foreach (SaveTrigger trigger in Enum.GetValues(typeof(SaveTrigger)))
            {
                _session.Saves.RequestSave(trigger);
                _session.Saves.Flush();
            }

            var count = Enum.GetValues(typeof(SaveTrigger)).Length;
            Assert.AreEqual(9, count);
            Assert.AreEqual(count, _events.Recorded.Count);
            for (var i = 0; i < count; i++)
            {
                Assert.AreEqual((SaveTrigger)i, ((GameSaved)_events.Recorded[i]).Trigger);
                Assert.AreEqual(Slot, ((GameSaved)_events.Recorded[i]).Slot);
            }
        }

        [Test]
        public void TheSessionBuildsItsSaveSystem()
        {
            Assert.IsNotNull(_session.Saves);
            Assert.IsFalse(_session.Saves.IsPending);
            Assert.AreSame(_storage, _session.Services.SaveStorage);
        }
    }
}
