using System;

namespace Golden.Core.Services
{
    /// <summary>Stores save text by slot (docs/specs/09-persistence.md rule 3.4). Golden.Core never touches files directly.</summary>
    public interface ISaveStorage
    {
        /// <summary>The service's status.</summary>
        ServiceStatus Status { get; }

        /// <summary>The main file's text, or null when there is none.</summary>
        string? Read(string slot);

        /// <summary>The backup's text, or null when there is none.</summary>
        string? ReadBackup(string slot);

        /// <summary>Replaces the main file with <paramref name="text"/>, never leaving a partial file; the replaced main file becomes the backup. Throws <see cref="SaveStorageException"/> and leaves the main file unchanged on failure.</summary>
        void WriteAtomic(string slot, string text);

        /// <summary>Renames the main file or the backup, by <paramref name="kind"/>, to a quarantine name stamped with <paramref name="atUtc"/>; a missing file does nothing.</summary>
        void Quarantine(string slot, SaveFileKind kind, DateTimeOffset atUtc);

        /// <summary>Removes the main file and the backup, and keeps quarantined files.</summary>
        void Delete(string slot);
    }
}
