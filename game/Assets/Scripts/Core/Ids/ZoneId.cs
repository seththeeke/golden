using System;

namespace Golden.Core.Ids
{
    /// <summary>Identifies a zone, the area of a room that holds hair. Holds one string in the id format of <see cref="IdFormat"/>.</summary>
    public readonly struct ZoneId : IEquatable<ZoneId>, IComparable<ZoneId>
    {
        /// <summary>Creates the id; throws <see cref="ArgumentException"/> when <paramref name="value"/> is not a valid id.</summary>
        public ZoneId(string value)
        {
            Value = IdFormat.Require(value, nameof(ZoneId));
        }

        /// <summary>The id string.</summary>
        public string Value { get; }

        /// <summary>Equal ids compare equal by ordinal string comparison.</summary>
        public static bool operator ==(ZoneId left, ZoneId right) => left.Equals(right);

        /// <summary>The negation of <c>==</c>.</summary>
        public static bool operator !=(ZoneId left, ZoneId right) => !left.Equals(right);

        /// <inheritdoc/>
        public bool Equals(ZoneId other) => string.Equals(Value, other.Value, StringComparison.Ordinal);

        /// <inheritdoc/>
        public override bool Equals(object? obj) => obj is ZoneId other && Equals(other);

        /// <inheritdoc/>
        public override int GetHashCode() => Value == null ? 0 : StringComparer.Ordinal.GetHashCode(Value);

        /// <summary>Orders ids by ordinal string order.</summary>
        public int CompareTo(ZoneId other) => string.CompareOrdinal(Value, other.Value);

        /// <summary>The id string.</summary>
        public override string ToString() => Value ?? string.Empty;
    }
}
