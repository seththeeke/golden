using System;
using Golden.Core.Services;

namespace Golden.Runtime.Services
{
    /// <summary><see cref="IClock"/> on the system clock.</summary>
    public sealed class SystemClock : IClock
    {
        /// <inheritdoc/>
        public DateTimeOffset UtcNow => DateTimeOffset.UtcNow;

        /// <inheritdoc/>
        public ServiceStatus Status { get; } = ServiceStatus.Available(nameof(SystemClock));
    }
}
