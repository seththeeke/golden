using Golden.Core.Ids;

namespace Golden.Core.Market
{
    /// <summary>The result of a purchase.</summary>
    public readonly struct PurchaseResult
    {
        /// <summary>Creates a result.</summary>
        public PurchaseResult(PurchaseOutcome outcome, decimal costCoins, OfferRefusal refusal, CatalogItemId? missingPrerequisite, decimal shortfallCoins)
        {
            Outcome = outcome;
            CostCoins = costCoins;
            Refusal = refusal;
            MissingPrerequisite = missingPrerequisite;
            ShortfallCoins = shortfallCoins;
        }

        /// <summary>What the purchase did.</summary>
        public PurchaseOutcome Outcome { get; }

        /// <summary>The cost spent on success; otherwise the next cost, or 0 at the maximum level.</summary>
        public decimal CostCoins { get; }

        /// <summary>The offer's refusal for <see cref="PurchaseOutcome.NOT_APPLICABLE"/>; otherwise <see cref="OfferRefusal.NONE"/>.</summary>
        public OfferRefusal Refusal { get; }

        /// <summary>The first missing prerequisite for <see cref="PurchaseOutcome.PREREQUISITE_MISSING"/>; otherwise null.</summary>
        public CatalogItemId? MissingPrerequisite { get; }

        /// <summary>The next cost minus the balance for <see cref="PurchaseOutcome.INSUFFICIENT_FUNDS"/>; otherwise 0.</summary>
        public decimal ShortfallCoins { get; }
    }
}
