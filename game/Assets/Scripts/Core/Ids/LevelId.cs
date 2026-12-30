using System;

namespace Golden.Core.Ids
{
    /// <summary>Identifies a level. Holds one string in the id format of <see cref="IdFormat"/>.</summary>
    public readonly struct LevelId : IEquatable<LevelId>, IComparable<LevelId>
    {
        /// <summary>Creates the id; throws <see cref="ArgumentException"/> when <paramref name="value"/> is not a valid id.</summary>
        public LevelId(string value)
        {
            Value = IdFormat.Require(value, nameof(LevelId));
        }

        /// <summary>The id string.</summary>
        public string Value { get; }

        /// <summary>Equal ids compare equal by ordinal string comparison.</summary>
        public static bool operator ==(LevelId left, LevelId right) => left.Equals(right);

        /// <summary>The negation of <c>==</c>.</summary>
        public static bool operator !=(LevelId left, LevelId right) => !left.Equals(right);

        /// <inheritdoc/>
        public bool Equals(LevelId other) => string.Equals(Value, other.Value, StringComparison.Ordinal);

        /// <inheritdoc/>
        public override bool Equals(object? obj) => obj is LevelId other && Equals(other);

        /// <inheritdoc/>
        public override int GetHashCode() => Value == null ? 0 : StringComparer.Ordinal.GetHashCode(Value);

        /// <summary>Orders ids by ordinal string order.</summary>
        public int CompareTo(LevelId other) => string.CompareOrdinal(Value, other.Value);

        /// <summary>The id string.</summary>
        public override string ToString() => Value ?? string.Empty;
    }
}
