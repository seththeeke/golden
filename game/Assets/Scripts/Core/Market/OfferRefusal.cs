namespace Golden.Core.Market
{
    /// <summary>Why an offer's outcome cannot apply right now.</summary>
    public enum OfferRefusal
    {
        /// <summary>The outcome can apply.</summary>
        NONE,

        /// <summary>The player already has what the offer grants.</summary>
        ALREADY_OWNED,

        /// <summary>What the offer grants is not better than what the player has.</summary>
        NOT_AN_UPGRADE,
    }
}
