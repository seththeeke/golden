namespace Golden.Core.Hair
{
    /// <summary>How a zone's hair is laid out.</summary>
    public enum HairZoneShape
    {
        /// <summary>A mound.</summary>
        PILE,

        /// <summary>A flat layer.</summary>
        CARPET,

        /// <summary>A fur layer lying on furniture; never blocks movement (docs/specs/14-furniture.md rule 3.2).</summary>
        DRAPE,
    }
}
