namespace Golden.Core.Economy
{
    /// <summary>The economy's values.</summary>
    /// <param name="HairPerCoin">Hair deposited per coin earned.</param>
    /// <param name="StartingCoins">The balance of a new game, a multiple of 0.01.</param>
    /// <param name="CurrencyName">The currency's name shown after amounts.</param>
    public sealed record EconomyDefinition(double HairPerCoin, decimal StartingCoins, string CurrencyName);
}
