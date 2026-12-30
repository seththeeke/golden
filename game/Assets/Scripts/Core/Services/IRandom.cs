using System;

namespace Golden.Core.Services
{
    /// <summary>The random source. Golden.Core never creates its own.</summary>
    public interface IRandom
    {
        /// <summary>An int in [minInclusive, maxExclusive).</summary>
        int Next(int minInclusive, int maxExclusive);

        /// <summary>A double in [0, 1).</summary>
        double NextDouble();

        /// <summary>A version 4 GUID.</summary>
        Guid NextGuid();

        /// <summary>The service's status.</summary>
        ServiceStatus Status { get; }
    }
}
