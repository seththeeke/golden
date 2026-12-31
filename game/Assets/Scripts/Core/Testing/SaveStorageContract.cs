using System;
using System.Collections.Generic;
using Golden.Core.Services;

namespace Golden.Core.Testing
{
    /// <summary>The cases every <see cref="ISaveStorage"/> passes (docs/specs/09-persistence.md rules 3.4.2 to 3.4.5), each run on a fresh, empty storage.</summary>
    public static class SaveStorageContract
    {
        private const string Slot = "contract-slot";
        private const string OtherSlot = "contract-other";
        private const string ReadAbsent = "Read of an absent slot is null";
        private const string ReadBackupAbsent = "ReadBackup of an absent slot is null";
        private const string WriteThenRead = "WriteAtomic then Read returns the text";
        private const string FirstWriteNoBackup = "The first write leaves no backup";
        private const string SecondWriteBacksUp = "A second write makes the old main file the backup";
        private const string ThirdWriteReplacesBackup = "A third write replaces the backup with the second text";
        private const string SlotsAreSeparate = "Slots are separate";
        private const string QuarantineMain = "Quarantine of the main file removes it and keeps the backup";
        private const string QuarantineBackup = "Quarantine of the backup removes it and keeps the main file";
        private const string QuarantineMissing = "Quarantine of a missing file does nothing";
        private const string WriteAfterQuarantine = "A write after quarantining the main file leaves the backup";
        private const string DeleteBoth = "Delete removes the main file and the backup";
        private const string DeleteAbsent = "Delete of an absent slot does nothing";
        private const string StatusAvailable = "Status is available";

        /// <summary>The names of every case, in run order.</summary>
        public static IReadOnlyList<string> CaseNames => new[]
        {
            ReadAbsent, ReadBackupAbsent, WriteThenRead, FirstWriteNoBackup, SecondWriteBacksUp, ThirdWriteReplacesBackup,
            SlotsAreSeparate, QuarantineMain, QuarantineBackup, QuarantineMissing, WriteAfterQuarantine, DeleteBoth, DeleteAbsent,
            StatusAvailable,
        };

        /// <summary>Runs <paramref name="caseName"/> on a storage from <paramref name="createEmpty"/>; throws <see cref="ContractViolationException"/> when the storage breaks it and <see cref="ArgumentException"/> for an unknown case.</summary>
        public static void Run(string caseName, Func<ISaveStorage> createEmpty)
        {
            var at = new DateTimeOffset(2026, 12, 30, 18, 0, 0, TimeSpan.Zero);
            var storage = createEmpty();
            switch (caseName)
            {
                case ReadAbsent:
                    Expect(caseName, null, storage.Read(Slot));
                    break;
                case ReadBackupAbsent:
                    Expect(caseName, null, storage.ReadBackup(Slot));
                    break;
                case WriteThenRead:
                    storage.WriteAtomic(Slot, "one");
                    Expect(caseName, "one", storage.Read(Slot));
                    break;
                case FirstWriteNoBackup:
                    storage.WriteAtomic(Slot, "one");
                    Expect(caseName, null, storage.ReadBackup(Slot));
                    break;
                case SecondWriteBacksUp:
                    storage.WriteAtomic(Slot, "one");
                    storage.WriteAtomic(Slot, "two");
                    Expect(caseName, "two", storage.Read(Slot));
                    Expect(caseName, "one", storage.ReadBackup(Slot));
                    break;
                case ThirdWriteReplacesBackup:
                    storage.WriteAtomic(Slot, "one");
                    storage.WriteAtomic(Slot, "two");
                    storage.WriteAtomic(Slot, "three");
                    Expect(caseName, "three", storage.Read(Slot));
                    Expect(caseName, "two", storage.ReadBackup(Slot));
                    break;
                case SlotsAreSeparate:
                    storage.WriteAtomic(Slot, "one");
                    storage.WriteAtomic(OtherSlot, "other");
                    Expect(caseName, "one", storage.Read(Slot));
                    Expect(caseName, "other", storage.Read(OtherSlot));
                    Expect(caseName, null, storage.ReadBackup(OtherSlot));
                    break;
                case QuarantineMain:
                    storage.WriteAtomic(Slot, "one");
                    storage.WriteAtomic(Slot, "two");
                    storage.Quarantine(Slot, SaveFileKind.MAIN, at);
                    Expect(caseName, null, storage.Read(Slot));
                    Expect(caseName, "one", storage.ReadBackup(Slot));
                    break;
                case QuarantineBackup:
                    storage.WriteAtomic(Slot, "one");
                    storage.WriteAtomic(Slot, "two");
                    storage.Quarantine(Slot, SaveFileKind.BACKUP, at);
                    Expect(caseName, "two", storage.Read(Slot));
                    Expect(caseName, null, storage.ReadBackup(Slot));
                    break;
                case QuarantineMissing:
                    storage.Quarantine(Slot, SaveFileKind.MAIN, at);
                    storage.Quarantine(Slot, SaveFileKind.BACKUP, at);
                    Expect(caseName, null, storage.Read(Slot));
                    Expect(caseName, null, storage.ReadBackup(Slot));
                    break;
                case WriteAfterQuarantine:
                    storage.WriteAtomic(Slot, "one");
                    storage.WriteAtomic(Slot, "two");
                    storage.Quarantine(Slot, SaveFileKind.MAIN, at);
                    storage.WriteAtomic(Slot, "three");
                    Expect(caseName, "three", storage.Read(Slot));
                    Expect(caseName, "one", storage.ReadBackup(Slot));
                    break;
                case DeleteBoth:
                    storage.WriteAtomic(Slot, "one");
                    storage.WriteAtomic(Slot, "two");
                    storage.Delete(Slot);
                    Expect(caseName, null, storage.Read(Slot));
                    Expect(caseName, null, storage.ReadBackup(Slot));
                    break;
                case DeleteAbsent:
                    storage.Delete(Slot);
                    Expect(caseName, null, storage.Read(Slot));
                    break;
                case StatusAvailable:
                    if (!storage.Status.IsAvailable)
                    {
                        throw new ContractViolationException($"{caseName}: the status is unavailable ({storage.Status.Detail}).");
                    }

                    break;
                default:
                    throw new ArgumentException($"No save storage contract case named '{caseName}'.", nameof(caseName));
            }
        }

        private static void Expect(string caseName, string? expected, string? actual)
        {
            if (!string.Equals(expected, actual, StringComparison.Ordinal))
            {
                throw new ContractViolationException($"{caseName}: expected {Show(expected)}, got {Show(actual)}.");
            }
        }

        private static string Show(string? text) => text == null ? "null" : $"\"{text}\"";
    }
}
