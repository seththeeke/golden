using System;
using System.Collections.Generic;
using System.IO;
using Golden.Core.Testing;
using Golden.Runtime.Services;
using NUnit.Framework;

namespace Golden.Runtime.Tests.Persistence
{
    /// <summary>docs/specs/09-persistence.md section 8: every storage contract case on <see cref="FileSaveStorage"/> in a temporary folder.</summary>
    public sealed class FileSaveStorageContractTests
    {
        private readonly List<string> _folders = new List<string>();

        private static IEnumerable<string> Cases => SaveStorageContract.CaseNames;

        [TearDown]
        public void RemoveFolders()
        {
            foreach (var folder in _folders)
            {
                if (Directory.Exists(folder))
                {
                    Directory.Delete(folder, true);
                }
            }

            _folders.Clear();
        }

        [TestCaseSource(nameof(Cases))]
        public void FileStorageMeetsTheContract(string caseName)
        {
            SaveStorageContract.Run(caseName, () =>
            {
                var folder = Path.Combine(Path.GetTempPath(), "golden-saves-" + Guid.NewGuid().ToString("N"));
                _folders.Add(folder);
                return new FileSaveStorage(folder);
            });
        }

        [Test]
        public void TheStorageCreatesItsFolderAndWritesNoTempFileOnSuccess()
        {
            var folder = Path.Combine(Path.GetTempPath(), "golden-saves-" + Guid.NewGuid().ToString("N"));
            _folders.Add(folder);
            var storage = new FileSaveStorage(folder);
            Assert.IsTrue(Directory.Exists(folder));
            storage.WriteAtomic("slot", "one");
            storage.WriteAtomic("slot", "two");
            Assert.AreEqual("two", storage.Read("slot"));
            Assert.AreEqual("one", storage.ReadBackup("slot"));
            CollectionAssert.AreEquivalent(new[] { "slot.json", "slot.json.bak" }, Array.ConvertAll(Directory.GetFiles(folder), Path.GetFileName));
            Assert.IsTrue(storage.Status.IsAvailable);
        }
    }
}
