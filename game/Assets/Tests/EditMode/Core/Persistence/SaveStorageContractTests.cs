using System;
using System.Collections.Generic;
using Golden.Core.Services;
using Golden.Core.Services.Fakes;
using Golden.Core.Testing;
using NUnit.Framework;

namespace Golden.Core.Tests.Persistence
{
    public sealed class SaveStorageContractTests
    {
        private static IEnumerable<string> Cases() => SaveStorageContract.CaseNames;

        [TestCaseSource(nameof(Cases))]
        public void InMemorySaveStoragePasses(string caseName)
        {
            SaveStorageContract.Run(caseName, () => new InMemorySaveStorage());
        }

        [Test]
        public void CaseNamesAreDistinct()
        {
            CollectionAssert.AllItemsAreUnique(SaveStorageContract.CaseNames);
            Assert.AreEqual(14, SaveStorageContract.CaseNames.Count);
        }

        [Test]
        public void UnknownCaseThrows()
        {
            Assert.Throws<ArgumentException>(() => SaveStorageContract.Run("No such case", () => new InMemorySaveStorage()));
        }

        [TestCaseSource(nameof(Cases))]
        public void BrokenStorageFails(string caseName)
        {
            var error = Assert.Throws<ContractViolationException>(() => SaveStorageContract.Run(caseName, () => new BrokenStorage()));
            StringAssert.StartsWith(caseName + ":", error!.Message);
        }

        /// <summary>Breaks every case: reads return stale text and the status is unavailable.</summary>
        private sealed class BrokenStorage : ISaveStorage
        {
            public ServiceStatus Status => ServiceStatus.Unavailable("broken");

            public string? Read(string slot) => "stale";

            public string? ReadBackup(string slot) => "stale";

            public void WriteAtomic(string slot, string text)
            {
            }

            public void Quarantine(string slot, SaveFileKind kind, DateTimeOffset atUtc)
            {
            }

            public void Delete(string slot)
            {
            }
        }
    }
}
