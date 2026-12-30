using System;

namespace Golden.Core.Services
{
    /// <summary>A SplitMix64 generator: the same seed gives the same sequence on every platform.</summary>
    public sealed class SeededRandom : IRandom
    {
        private const double DoubleUnit = 1.0 / (1UL << 53);
        private ulong _state;

        /// <summary>Creates a generator from <paramref name="seed"/>.</summary>
        public SeededRandom(long seed)
        {
            _state = unchecked((ulong)seed);
        }

        /// <inheritdoc/>
        public ServiceStatus Status { get; } = ServiceStatus.Available(nameof(SeededRandom));

        /// <inheritdoc/>
        public int Next(int minInclusive, int maxExclusive)
        {
            if (maxExclusive <= minInclusive)
            {
                throw new ArgumentOutOfRangeException(nameof(maxExclusive), maxExclusive, $"must be above {minInclusive}");
            }

            var range = (ulong)((long)maxExclusive - minInclusive);
            return (int)((long)minInclusive + (long)(NextUInt64() % range));
        }

        /// <inheritdoc/>
        public double NextDouble() => (NextUInt64() >> 11) * DoubleUnit;

        /// <inheritdoc/>
        public Guid NextGuid()
        {
            var bytes = new byte[16];
            var high = NextUInt64();
            var low = NextUInt64();
            for (var i = 0; i < 8; i++)
            {
                bytes[i] = (byte)(high >> (8 * i));
                bytes[i + 8] = (byte)(low >> (8 * i));
            }

            bytes[7] = (byte)((bytes[7] & 0x0F) | 0x40);
            bytes[8] = (byte)((bytes[8] & 0x3F) | 0x80);
            return new Guid(bytes);
        }

        private ulong NextUInt64()
        {
            unchecked
            {
                _state += 0x9E3779B97F4A7C15UL;
                var z = _state;
                z = (z ^ (z >> 30)) * 0xBF58476D1CE4E5B9UL;
                z = (z ^ (z >> 27)) * 0x94D049BB133111EBUL;
                return z ^ (z >> 31);
            }
        }
    }
}
