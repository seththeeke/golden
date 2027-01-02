namespace Golden.Core.Finds
{
    /// <summary>The balance values of finds (docs/specs/31-hair-finds.md section 5).</summary>
    /// <param name="HairPerRoll">Level hair collected per roll.</param>
    /// <param name="CoinChance">The chance a roll gives a coin.</param>
    /// <param name="BundleChance">The chance a roll gives a bundle.</param>
    /// <param name="CoinValue">The coins a coin adds.</param>
    /// <param name="BundleValue">The coins a bundle adds.</param>
    /// <param name="FirstCoinHair">The hair a new game collects before its first coin.</param>
    /// <param name="PopSeconds">How long a find pops before it can be picked up.</param>
    /// <param name="MagnetMeters">How near the player a find starts flying to them.</param>
    public sealed record FindsDefinition(
        double HairPerRoll, double CoinChance, double BundleChance,
        decimal CoinValue, decimal BundleValue, double FirstCoinHair,
        double PopSeconds, double MagnetMeters);
}
