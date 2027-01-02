namespace Golden.Core.Finds
{
    /// <summary>What a find in the hair holds (docs/specs/31-hair-finds.md).</summary>
    public enum FindKind
    {
        /// <summary>One coin, worth <see cref="FindsDefinition.CoinValue"/>.</summary>
        COIN,

        /// <summary>A bag of coins, worth <see cref="FindsDefinition.BundleValue"/>.</summary>
        BUNDLE,
    }
}
