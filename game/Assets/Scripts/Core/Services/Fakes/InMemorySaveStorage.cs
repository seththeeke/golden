using System;
using System.Collections.Generic;
using System.Globalization;
using Golden.Core.Ids;

namespace Golden.Core.Services.Fakes
{
    /// <summary>Save storage in a dictionary keyed by file name, for tests and sessions that must not touch disk.</summary>
    public sealed class InMemorySaveStorage : ISaveStorage
    {
        private readonly Dictionary<string, string> _files = new Dictionary<string, string>(StringComparer.Ordinal);

        /// <summary>Every stored file's text, by file name: <c>&lt;slot&gt;.json</c>, <c>&lt;slot&gt;.json.bak</c> and quarantined files.</summary>
        public IReadOnlyDictionary<string, string> Files => _files;

        /// <summary>While true, <see cref="WriteAtomic"/> throws <see cref="SaveStorageException"/> and changes nothing.</summary>
        public bool FailWrites { get; set; }

        /// <inheritdoc/>
        public ServiceStatus Status { get; } = ServiceStatus.Available(nameof(InMemorySaveStorage));

        /// <inheritdoc/>
        public string? Read(string slot) => _files.TryGetValue(MainFile(slot), out var text) ? text : null;

        /// <inheritdoc/>
        public string? ReadBackup(string slot) => _files.TryGetValue(BackupFile(slot), out var text) ? text : null;

        /// <inheritdoc/>
        public void WriteAtomic(string slot, string text)
        {
            var main = MainFile(slot);
            if (FailWrites)
            {
                throw new SaveStorageException($"Could not write {main}: writes are failing.");
            }

            if (_files.TryGetValue(main, out var old))
            {
                _files[BackupFile(slot)] = old;
            }

            _files[main] = text;
        }

        /// <inheritdoc/>
        public void Quarantine(string slot, SaveFileKind kind, DateTimeOffset atUtc)
        {
            var name = kind == SaveFileKind.MAIN ? MainFile(slot) : BackupFile(slot);
            if (!_files.TryGetValue(name, out var text))
            {
                return;
            }

            var stem = (kind == SaveFileKind.MAIN ? slot : slot + ".bak") + ".corrupt-" +
                atUtc.UtcDateTime.ToString("yyyyMMdd'T'HHmmss'Z'", CultureInfo.InvariantCulture);
            var target = stem + ".json";
            for (var n = 1; _files.ContainsKey(target); n++)
            {
                target = $"{stem}-{n}.json";
            }

            _files.Remove(name);
            _files[target] = text;
        }

        /// <inheritdoc/>
        public void Delete(string slot)
        {
            _files.Remove(MainFile(slot));
            _files.Remove(BackupFile(slot));
        }

        private static string MainFile(string slot) => IdFormat.Require(slot, "save slot") + ".json";

        private static string BackupFile(string slot) => MainFile(slot) + ".bak";
    }
}
