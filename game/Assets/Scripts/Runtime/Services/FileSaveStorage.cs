using System;
using System.Globalization;
using System.IO;
using System.Text;
using Golden.Core.Services;

namespace Golden.Runtime.Services
{
    /// <summary><see cref="ISaveStorage"/> on the file system: <c>&lt;root&gt;/&lt;slot&gt;.json</c> and its <c>.bak</c>, written atomically (docs/specs/09-persistence.md rule 3.4.6).</summary>
    public sealed class FileSaveStorage : ISaveStorage
    {
        private const string Extension = ".json";
        private const string BackupSuffix = ".bak";
        private const string TempSuffix = ".tmp";
        private readonly string _root;

        /// <summary>Creates the storage over <paramref name="rootDirectory"/>, creating the folder when missing.</summary>
        public FileSaveStorage(string rootDirectory)
        {
            _root = rootDirectory;
            Directory.CreateDirectory(rootDirectory);
            Status = ServiceStatus.Available($"{nameof(FileSaveStorage)} {rootDirectory}");
        }

        /// <inheritdoc/>
        public ServiceStatus Status { get; }

        /// <inheritdoc/>
        public string? Read(string slot) => ReadFile(Main(slot));

        /// <inheritdoc/>
        public string? ReadBackup(string slot) => ReadFile(Backup(slot));

        /// <inheritdoc/>
        public void WriteAtomic(string slot, string text)
        {
            var main = Main(slot);
            var temp = main + TempSuffix;
            try
            {
                var bytes = new UTF8Encoding(false).GetBytes(text);
                using (var stream = new FileStream(temp, FileMode.Create, FileAccess.Write, FileShare.None))
                {
                    stream.Write(bytes, 0, bytes.Length);
                    stream.Flush(true);
                }

                if (File.Exists(main))
                {
                    File.Replace(temp, main, Backup(slot));
                }
                else
                {
                    File.Move(temp, main);
                }
            }
            catch (Exception exception) when (exception is IOException || exception is UnauthorizedAccessException)
            {
                TryDelete(temp);
                throw new SaveStorageException($"Could not write {main}: {exception.Message}", exception);
            }
        }

        /// <inheritdoc/>
        public void Quarantine(string slot, SaveFileKind kind, DateTimeOffset atUtc)
        {
            var source = kind == SaveFileKind.MAIN ? Main(slot) : Backup(slot);
            if (!File.Exists(source))
            {
                return;
            }

            var stamp = atUtc.UtcDateTime.ToString("yyyyMMdd'T'HHmmss'Z'", CultureInfo.InvariantCulture);
            var name = kind == SaveFileKind.MAIN ? $"{slot}.corrupt-{stamp}{Extension}" : $"{slot}{BackupSuffix}.corrupt-{stamp}{Extension}";
            var target = Path.Combine(_root, name);
            try
            {
                if (File.Exists(target))
                {
                    target = Path.Combine(_root, Path.GetFileNameWithoutExtension(name) + "-" + Guid.NewGuid().ToString("N") + Extension);
                }

                File.Move(source, target);
            }
            catch (Exception exception) when (exception is IOException || exception is UnauthorizedAccessException)
            {
                throw new SaveStorageException($"Could not quarantine {source}: {exception.Message}", exception);
            }
        }

        /// <inheritdoc/>
        public void Delete(string slot)
        {
            try
            {
                File.Delete(Main(slot));
                File.Delete(Backup(slot));
            }
            catch (Exception exception) when (exception is IOException || exception is UnauthorizedAccessException)
            {
                throw new SaveStorageException($"Could not delete {slot}: {exception.Message}", exception);
            }
        }

        private static string? ReadFile(string path)
        {
            try
            {
                return File.Exists(path) ? File.ReadAllText(path, Encoding.UTF8) : null;
            }
            catch (Exception exception) when (exception is IOException || exception is UnauthorizedAccessException)
            {
                throw new SaveStorageException($"Could not read {path}: {exception.Message}", exception);
            }
        }

        private static void TryDelete(string path)
        {
            try
            {
                File.Delete(path);
            }
            catch (IOException)
            {
                // The temp file is overwritten on the next write.
            }
        }

        private string Main(string slot) => Path.Combine(_root, slot + Extension);

        private string Backup(string slot) => Main(slot) + BackupSuffix;
    }
}
