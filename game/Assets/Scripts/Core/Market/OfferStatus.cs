namespace Golden.Core.Market
{
    /// <summary>Whether an offer can be bought now, and if not, the first reason.</summary>
    public enum OfferStatus
    {
        /// <summary>The offer can be bought.</summary>
        AVAILABLE,

        /// <summary>The balance is below the next cost.</summary>
        TOO_EXPENSIVE,

        /// <summary>A prerequisite is below its minimum level.</summary>
        LOCKED,

        /// <summary>The offer refuses to apply.</summary>
        UNAVAILABLE,

        /// <summary>The offer is at its maximum level.</summary>
        MAXED,
    }
}
