using System;

namespace Golden.Core.Ids
{
    /// <summary>Identifies a door between two rooms. Holds one string in the id format of <see cref="IdFormat"/>.</summary>
    public readonly struct DoorId : IEquatable<DoorId>, IComparable<DoorId>
    {
        /// <summary>Creates the id; throws <see cref="ArgumentException"/> when <paramref name="value"/> is not a valid id.</summary>
        public DoorId(string value)
        {
            Value = IdFormat.Require(value, nameof(DoorId));
        }

        /// <summary>The id string.</summary>
        public string Value { get; }

        /// <summary>Equal ids compare equal by ordinal string comparison.</summary>
        public static bool operator ==(DoorId left, DoorId right) => left.Equals(right);

        /// <summary>The negation of <c>==</c>.</summary>
        public static bool operator !=(DoorId left, DoorId right) => !left.Equals(right);

        /// <inheritdoc/>
        public bool Equals(DoorId other) => string.Equals(Value, other.Value, StringComparison.Ordinal);

        /// <inheritdoc/>
        public override bool Equals(object? obj) => obj is DoorId other && Equals(other);

        /// <inheritdoc/>
        public override int GetHashCode() => Value == null ? 0 : StringComparer.Ordinal.GetHashCode(Value);

        /// <summary>Orders ids by ordinal string order.</summary>
        public int CompareTo(DoorId other) => string.CompareOrdinal(Value, other.Value);

        /// <summary>The id string.</summary>
        public override string ToString() => Value ?? string.Empty;
    }
}
