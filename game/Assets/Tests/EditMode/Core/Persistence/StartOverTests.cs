using System;
using Golden.Core.Persistence;
using Golden.Core.Services;
using Golden.Core.Services.Fakes;
using Golden.Core.Testing;
using Golden.Core.Tests.Support;
using NUnit.Framework;

namespace Golden.Core.Tests.Persistence
{
    /// <summary>docs/specs/09-persistence.md rule 3.6.6: Start Over deletes the save and stops every later write.</summary>
    public sealed class StartOverTests
    {
        private const string Slot = "test-level";

        [Test]
        public void StartOverDeletesTheSaveAndBackupAndStopsWriting()
        {
            var storage = new InMemorySaveStorage();
            var session = TestDefinitions.Session(services: TestDefinitions.Services(storage: storage));
            var events = new EventRecorder(session.Events).Track<SaveDeleted>().Track<GameSaved>();
            session.Saves.SaveNow(SaveTrigger.MANUAL);
            session.Saves.SaveNow(SaveTrigger.MANUAL);
            Assert.IsNotNull(storage.ReadBackup(Slot));
            session.Saves.RequestSave(SaveTrigger.PAUSE);

            session.Saves.StartOver();

            Assert.IsTrue(session.Saves.IsStopped);
            Assert.IsFalse(session.Saves.IsPending);
            Assert.IsNull(storage.Read(Slot));
            Assert.IsNull(storage.ReadBackup(Slot));
            Assert.AreEqual(1, events.Of<SaveDeleted>().Count);
            Assert.AreEqual(Slot, events.Of<SaveDeleted>()[0].Slot);

            session.Saves.SaveNow(SaveTrigger.QUIT);
            session.Saves.RequestSave(SaveTrigger.DEPOSIT);
            session.Saves.Flush();
            session.Saves.Tick(1000);
            session.Saves.Flush();
            Assert.IsNull(storage.Read(Slot), "a write after Start Over brought the old progress back");
            Assert.AreEqual(2, events.Of<GameSaved>().Count);
        }

        [Test]
        public void AFailedDeletePublishesSaveFailedAndStillStopsWriting()
        {
            var log = new RecordingGameLog();
            var storage = new UndeletableStorage();
            var session = TestDefinitions.Session(services: TestDefinitions.Services(log, storage));
            var events = new EventRecorder(session.Events).Track<SaveFailed>().Track<SaveDeleted>();

            session.Saves.StartOver();

            Assert.IsTrue(session.Saves.IsStopped);
            Assert.AreEqual(1, events.Of<SaveFailed>().Count);
            Assert.AreEqual(0, events.Of<SaveDeleted>().Count);
            Assert.AreEqual("delete refused", events.Of<SaveFailed>()[0].Detail);
            session.Saves.SaveNow(SaveTrigger.MANUAL);
            Assert.AreEqual(0, storage.Writes);
        }

        /// <summary>A storage whose delete always fails.</summary>
        private sealed class UndeletableStorage : ISaveStorage
        {
            public int Writes { get; private set; }

            public ServiceStatus Status { get; } = ServiceStatus.Available(nameof(UndeletableStorage));

            public string? Read(string slot) => null;

            public string? ReadBackup(string slot) => null;

            public void WriteAtomic(string slot, string text) => Writes++;

            public void Quarantine(string slot, SaveFileKind kind, DateTimeOffset atUtc)
            {
            }

            public void Delete(string slot) => throw new SaveStorageException("delete refused");
        }
    }
}
