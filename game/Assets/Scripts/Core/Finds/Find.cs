using Golden.Core.Ids;

namespace Golden.Core.Finds
{
    /// <summary>A find waiting on the floor to be picked up (docs/specs/32-hair-finds.md rule 3.3).</summary>
    public sealed class Find
    {
        internal Find(int id, FindKind kind, decimal value, ZoneId zoneId, System.Numerics.Vector3 position)
        {
            Id = id;
            Kind = kind;
            Value = value;
            ZoneId = zoneId;
            Position = position;
        }

        /// <summary>The find's id, unique within a game.</summary>
        public int Id { get; }

        /// <summary>What it holds.</summary>
        public FindKind Kind { get; }

        /// <summary>The coins it adds when picked up.</summary>
        public decimal Value { get; }

        /// <summary>The zone it came out of.</summary>
        public ZoneId ZoneId { get; }

        /// <summary>Where it rests: the zone's center until it lands.</summary>
        public System.Numerics.Vector3 Position { get; internal set; }
    }
}
