using System.Collections.Generic;
using Golden.Core.Ids;

namespace Golden.Core.Market
{
    /// <summary>What every offer shares; its maximum level is the number of costs.</summary>
    /// <param name="Id">The offer's id.</param>
    /// <param name="DisplayName">The name shown to the player.</param>
    /// <param name="Description">One line shown to the player.</param>
    /// <param name="Category">The pantry tab the offer appears under.</param>
    /// <param name="DisplayOrder">Ascending position in lists; ties break by id.</param>
    /// <param name="CostsCoins">The cost of each level, in order.</param>
    /// <param name="Prerequisites">Offers that must reach a level first.</param>
    public sealed record OfferCommon(
        CatalogItemId Id, string DisplayName, string Description, string Category,
        int DisplayOrder, IReadOnlyList<decimal> CostsCoins, IReadOnlyList<Prerequisite> Prerequisites);
}
