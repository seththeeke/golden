namespace Golden.Core.Economy
{
    /// <summary>Hair went straight from a banking tool to the wallet (docs/specs/16-equipment-tiers.md rule 3.2.3).</summary>
    public sealed record HairBanked(double Hair, decimal EarnedCoins, decimal BalanceCoins);
}
