using System.Collections.Generic;

namespace Golden.Core.Services.Fakes
{
    /// <summary>A log for tests that records every call and writes nothing.</summary>
    public sealed class RecordingGameLog : IGameLog
    {
        private readonly List<LogEntry> _entries = new List<LogEntry>();

        /// <summary>Every call, in order.</summary>
        public IReadOnlyList<LogEntry> Entries => _entries;

        /// <inheritdoc/>
        public ServiceStatus Status { get; } = ServiceStatus.Available(nameof(RecordingGameLog));

        /// <inheritdoc/>
        public void Info(string category, string message) => _entries.Add(new LogEntry(LogLevel.INFO, category, message));

        /// <inheritdoc/>
        public void Warn(string category, string message) => _entries.Add(new LogEntry(LogLevel.WARN, category, message));

        /// <inheritdoc/>
        public void Error(string category, string message) => _entries.Add(new LogEntry(LogLevel.ERROR, category, message));
    }
}
