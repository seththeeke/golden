using System;

namespace Golden.Core.Services
{
    /// <summary>The wall clock. Golden.Core never reads system time directly.</summary>
    public interface IClock
    {
        /// <summary>The current time in UTC.</summary>
        DateTimeOffset UtcNow { get; }

        /// <summary>The service's status.</summary>
        ServiceStatus Status { get; }
    }
}
