using Golden.Core.Ids;

namespace Golden.Core.Market
{
    /// <summary>An offer rose a level.</summary>
    /// <param name="OfferId">The offer bought.</param>
    /// <param name="NewLevel">Its level after the purchase.</param>
    /// <param name="CostCoins">The coins spent; 0 for a dev grant.</param>
    /// <param name="BalanceCoins">The balance after the purchase.</param>
    public sealed record ItemPurchased(CatalogItemId OfferId, int NewLevel, decimal CostCoins, decimal BalanceCoins);
}
