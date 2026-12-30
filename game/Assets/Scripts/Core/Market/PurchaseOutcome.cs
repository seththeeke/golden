namespace Golden.Core.Market
{
    /// <summary>What a purchase did, or the first rule that stopped it.</summary>
    public enum PurchaseOutcome
    {
        /// <summary>The cost was spent and the level rose by 1.</summary>
        PURCHASED,

        /// <summary>The offer is at its maximum level.</summary>
        MAX_LEVEL,

        /// <summary>The offer refused to apply.</summary>
        NOT_APPLICABLE,

        /// <summary>A prerequisite is below its minimum level.</summary>
        PREREQUISITE_MISSING,

        /// <summary>The balance is below the next cost.</summary>
        INSUFFICIENT_FUNDS,
    }
}
