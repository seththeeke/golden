using System;
using Golden.Core.Services;
using Golden.Core.Services.Fakes;
using NUnit.Framework;

namespace Golden.Core.Tests.Services
{
    public sealed class InMemorySaveStorageTests
    {
        private readonly DateTimeOffset _at = new DateTimeOffset(2026, 12, 30, 18, 0, 5, TimeSpan.FromHours(1));

        [Test]
        public void FilesAreKeyedByFileName()
        {
            var storage = new InMemorySaveStorage();
            storage.WriteAtomic("playground", "one");
            storage.WriteAtomic("playground", "two");
            CollectionAssert.AreEquivalent(new[] { "playground.json", "playground.json.bak" }, storage.Files.Keys);
            Assert.AreEqual("two", storage.Files["playground.json"]);
            Assert.IsTrue(storage.Status.IsAvailable);
            Assert.AreEqual(nameof(InMemorySaveStorage), storage.Status.Detail);
        }

        [Test]
        public void QuarantineNamesCarryTheUtcStamp()
        {
            var storage = new InMemorySaveStorage();
            storage.WriteAtomic("playground", "one");
            storage.WriteAtomic("playground", "two");
            storage.Quarantine("playground", SaveFileKind.MAIN, _at);
            storage.Quarantine("playground", SaveFileKind.BACKUP, _at);
            CollectionAssert.AreEquivalent(
                new[] { "playground.corrupt-20261230T170005Z.json", "playground.bak.corrupt-20261230T170005Z.json" },
                storage.Files.Keys);
            Assert.AreEqual("two", storage.Files["playground.corrupt-20261230T170005Z.json"]);
            Assert.AreEqual("one", storage.Files["playground.bak.corrupt-20261230T170005Z.json"]);
        }

        [Test]
        public void QuarantineInTheSameSecondKeepsBothFiles()
        {
            var storage = new InMemorySaveStorage();
            storage.WriteAtomic("playground", "one");
            storage.Quarantine("playground", SaveFileKind.MAIN, _at);
            storage.WriteAtomic("playground", "two");
            storage.Quarantine("playground", SaveFileKind.MAIN, _at);
            storage.WriteAtomic("playground", "three");
            storage.Quarantine("playground", SaveFileKind.MAIN, _at);
            Assert.AreEqual("one", storage.Files["playground.corrupt-20261230T170005Z.json"]);
            Assert.AreEqual("two", storage.Files["playground.corrupt-20261230T170005Z-1.json"]);
            Assert.AreEqual("three", storage.Files["playground.corrupt-20261230T170005Z-2.json"]);
        }

        [Test]
        public void DeleteKeepsQuarantinedFiles()
        {
            var storage = new InMemorySaveStorage();
            storage.WriteAtomic("playground", "one");
            storage.Quarantine("playground", SaveFileKind.MAIN, _at);
            storage.WriteAtomic("playground", "two");
            storage.WriteAtomic("playground", "three");
            storage.Delete("playground");
            CollectionAssert.AreEqual(new[] { "playground.corrupt-20261230T170005Z.json" }, storage.Files.Keys);
        }

        [Test]
        public void FailingWritesThrowAndChangeNothing()
        {
            var storage = new InMemorySaveStorage();
            storage.WriteAtomic("playground", "one");
            storage.FailWrites = true;
            var error = Assert.Throws<SaveStorageException>(() => storage.WriteAtomic("playground", "two"));
            StringAssert.Contains("playground.json", error!.Message);
            Assert.AreEqual("one", storage.Read("playground"));
            Assert.IsNull(storage.ReadBackup("playground"));
            storage.FailWrites = false;
            storage.WriteAtomic("playground", "two");
            Assert.AreEqual("two", storage.Read("playground"));
        }

        [TestCase("Not A Slot")]
        [TestCase("")]
        [TestCase("../escape")]
        public void SlotsMustMatchTheIdFormat(string slot)
        {
            var storage = new InMemorySaveStorage();
            Assert.Throws<ArgumentException>(() => storage.Read(slot));
            Assert.Throws<ArgumentException>(() => storage.WriteAtomic(slot, "text"));
        }

        [Test]
        public void StorageExceptionKeepsTheCause()
        {
            var cause = new InvalidOperationException("disk full");
            var error = new SaveStorageException("Could not write", cause);
            Assert.AreSame(cause, error.InnerException);
            Assert.IsNull(new SaveStorageException("Could not write").InnerException);
        }
    }
}
