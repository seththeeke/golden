namespace Golden.Core.Market
{
    /// <summary>What buying the next level of an offer changes, from before to after.</summary>
    /// <param name="Unit">How the numbers read.</param>
    /// <param name="Label">What the numbers measure.</param>
    /// <param name="Before">The value now.</param>
    /// <param name="After">The value after the next purchase.</param>
    public sealed record OfferEffect(EffectUnit Unit, string Label, double Before, double After)
    {
        /// <summary>No effect line: (NONE, "", 0, 0).</summary>
        public static OfferEffect None => new OfferEffect(EffectUnit.NONE, "", 0, 0);
    }
}
