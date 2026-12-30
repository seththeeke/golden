using System;

namespace Golden.Core.Services.Fakes
{
    /// <summary>A clock for tests that changes only through <see cref="Set"/> and <see cref="Advance"/>.</summary>
    public sealed class FixedClock : IClock
    {
        /// <summary>Starts the clock at <paramref name="start"/>.</summary>
        public FixedClock(DateTimeOffset start)
        {
            UtcNow = start;
        }

        /// <inheritdoc/>
        public DateTimeOffset UtcNow { get; private set; }

        /// <inheritdoc/>
        public ServiceStatus Status { get; } = ServiceStatus.Available(nameof(FixedClock));

        /// <summary>Moves the clock to <paramref name="utcNow"/>.</summary>
        public void Set(DateTimeOffset utcNow) => UtcNow = utcNow;

        /// <summary>Moves the clock forward by <paramref name="by"/>.</summary>
        public void Advance(TimeSpan by) => UtcNow += by;
    }
}
