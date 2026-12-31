namespace Golden.Core.Market.Offers
{
    /// <summary>How a stat modifier adds to a stat.</summary>
    public enum ModifierKind
    {
        /// <summary>Adds to the percent sum, as a fraction: 0.25 is 25%.</summary>
        PERCENT,

        /// <summary>Adds to the flat sum.</summary>
        FLAT,
    }
}
