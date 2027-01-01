using System;
using System.Linq;
using Golden.Core.Persistence;
using Golden.Core.Services;
using Golden.Core.Services.Fakes;
using Golden.Core.Testing;
using NUnit.Framework;

namespace Golden.Core.Tests.Persistence
{
    public sealed class SaveLoaderTests
    {
        private const string Slot = "test-level";
        private InMemorySaveStorage _storage = null!;
        private RecordingGameLog _log = null!;
        private FixedClock _clock = null!;

        [SetUp]
        public void Create()
        {
            _storage = new InMemorySaveStorage();
            _log = new RecordingGameLog();
            _clock = new FixedClock(new DateTimeOffset(2026, 12, 31, 9, 30, 15, TimeSpan.Zero));
        }

        private LoadResult Load() => SaveLoader.Load(SaveFixtures.Definition(), _storage, _clock, new SeededRandom(3), _log);

        private string Played() => SaveJson.Serialize(SaveMapper.ToSave(SaveFixtures.PlayedState(), SaveFixtures.SavedAt));

        private void Put(string? main, string? backup)
        {
            if (backup != null)
            {
                _storage.WriteAtomic(Slot, backup);
            }

            if (main != null)
            {
                _storage.WriteAtomic(Slot, main);
            }
        }

        [Test]
        public void NoFileStartsANewGame()
        {
            var result = Load();
            Assert.AreEqual(LoadOutcome.NEW_GAME, result.Outcome);
            Assert.AreEqual(_clock.UtcNow, result.State.CreatedAtUtc);
            Assert.AreEqual(0m, result.State.Wallet.BalanceCoins);
            CollectionAssert.IsEmpty(_log.Entries);
            CollectionAssert.IsEmpty(_storage.Files);
        }

        [Test]
        public void ValidMainIsLoaded()
        {
            Put(Played(), null);
            var result = Load();
            Assert.AreEqual(LoadOutcome.LOADED, result.Outcome);
            SaveFixtures.AssertEqual(SaveFixtures.PlayedState(), result.State);
            CollectionAssert.IsEmpty(_log.Entries);
        }

        [Test]
        public void FixLogLinesAreLoggedAsWarnings()
        {
            Put(Played().Replace("\"zone-b\": 87.5", "\"zone-b\": 250.0"), null);
            var result = Load();
            Assert.AreEqual(LoadOutcome.LOADED, result.Outcome);
            Assert.AreEqual(200, result.State.Zones[new Golden.Core.Ids.ZoneId("zone-b")].RemainingHair);
            CollectionAssert.AreEqual(new[] { new LogEntry(LogLevel.WARN, "Save", "Clamped zone zone-b from 250 to 200") }, _log.Entries);
        }

        [Test]
        public void CorruptMainWithValidBackupRestoresTheBackup()
        {
            Put("garbage", Played());
            var result = Load();
            Assert.AreEqual(LoadOutcome.RESTORED_BACKUP, result.Outcome);
            SaveFixtures.AssertEqual(SaveFixtures.PlayedState(), result.State);
            Assert.IsNull(_storage.Read(Slot));
            Assert.AreEqual("garbage", _storage.Files["test-level.corrupt-20261231T093015Z.json"]);
            Assert.AreEqual(Played(), _storage.ReadBackup(Slot));
            Assert.AreEqual(1, _log.Entries.Count);
            Assert.AreEqual(LogLevel.ERROR, _log.Entries[0].Level);
            Assert.AreEqual("Save", _log.Entries[0].Category);
            StringAssert.StartsWith("Main save rejected: The save is not valid JSON", _log.Entries[0].Message);
        }

        [Test]
        public void CorruptMainAndBackupStartNewAndQuarantineBoth()
        {
            Put("garbage", "{}");
            var result = Load();
            Assert.AreEqual(LoadOutcome.NEW_AFTER_CORRUPTION, result.Outcome);
            Assert.AreEqual(0m, result.State.Wallet.BalanceCoins);
            CollectionAssert.AreEquivalent(
                new[] { "test-level.corrupt-20261231T093015Z.json", "test-level.bak.corrupt-20261231T093015Z.json" },
                _storage.Files.Keys);
            Assert.AreEqual(2, _log.Entries.Count);
            StringAssert.StartsWith("Main save rejected: The save is not valid JSON", _log.Entries[0].Message);
            Assert.AreEqual("Backup save rejected: The save has no schemaVersion.", _log.Entries[1].Message);
            Assert.IsTrue(_log.Entries.All(e => e.Level == LogLevel.ERROR && e.Category == "Save"));
        }

        [Test]
        public void CorruptMainWithNoBackupStartsNew()
        {
            Put("garbage", null);
            var result = Load();
            Assert.AreEqual(LoadOutcome.NEW_AFTER_CORRUPTION, result.Outcome);
            CollectionAssert.AreEqual(new[] { "test-level.corrupt-20261231T093015Z.json" }, _storage.Files.Keys);
        }

        [Test]
        public void NewerSchemaIsTreatedAsCorrupt()
        {
            Put(Played().Replace("\"schemaVersion\": 2", "\"schemaVersion\": 3"), null);
            var result = Load();
            Assert.AreEqual(LoadOutcome.NEW_AFTER_CORRUPTION, result.Outcome);
            StringAssert.Contains("schemaVersion 3 is not supported", _log.Entries.Single().Message);
        }

        [Test]
        public void InvalidDocumentIsRejectedWithItsProblems()
        {
            Put(Played().Replace("\"balanceCoins\": 42.35", "\"balanceCoins\": -1.0"), null);
            var result = Load();
            Assert.AreEqual(LoadOutcome.NEW_AFTER_CORRUPTION, result.Outcome);
            Assert.AreEqual(new LogEntry(LogLevel.ERROR, "Save", "Main save rejected: wallet.balanceCoins is below 0"), _log.Entries.Single());
        }

        [Test]
        public void MultipleProblemsAreJoined()
        {
            Put(Played().Replace("\"balanceCoins\": 42.35", "\"balanceCoins\": -1.0").Replace("\"levelId\": \"test-level\"", "\"levelId\": \"elsewhere\""), null);
            Load();
            Assert.AreEqual("Main save rejected: levelId elsewhere is not test-level; wallet.balanceCoins is below 0", _log.Entries.Single().Message);
        }

        [Test]
        public void BackupFixLinesAreLoggedAfterTheMainRejection()
        {
            Put("garbage", Played().Replace("\"pg-door-west\"", "\"pg-door-gone\""));
            var result = Load();
            Assert.AreEqual(LoadOutcome.RESTORED_BACKUP, result.Outcome);
            CollectionAssert.IsEmpty(result.State.OpenDoors);
            Assert.AreEqual(new LogEntry(LogLevel.WARN, "Save", "Dropped unknown door pg-door-gone"), _log.Entries[1]);
        }

        [Test]
        public void TheLoadedSessionSavesBackToTheSameSlot()
        {
            Put(Played(), null);
            var result = Load();
            var services = TestDefinitions.Services(_log, _storage);
            var session = new Golden.Core.Session.GameSession(SaveFixtures.Definition(), result.State, services);
            session.Saves.SaveNow(SaveTrigger.MANUAL);
            Assert.AreEqual(Played().Replace("2026-12-30T18:12:30+00:00", "2026-01-01T00:00:00+00:00"), _storage.Read(Slot));
            Assert.AreEqual(Played(), _storage.ReadBackup(Slot));
        }

        [Test]
        public void LoadResultHoldsItsValues()
        {
            var state = SaveFixtures.PlayedState();
            var result = new LoadResult(LoadOutcome.LOADED, state);
            Assert.AreSame(state, result.State);
            Assert.AreEqual(new GameLoaded(Slot, LoadOutcome.RESTORED_BACKUP), new GameLoaded(Slot, LoadOutcome.RESTORED_BACKUP));
            Assert.AreEqual(LoadOutcome.RESTORED_BACKUP, new GameLoaded(Slot, LoadOutcome.RESTORED_BACKUP).Outcome);
            Assert.AreEqual(Slot, new GameLoaded(Slot, LoadOutcome.LOADED).Slot);
        }
    }
}
