using Golden.Core.Ids;

namespace Golden.Core.Market
{
    /// <summary>A purchase changed nothing.</summary>
    /// <param name="OfferId">The offer asked for.</param>
    /// <param name="Outcome">The first rule that stopped it.</param>
    public sealed record PurchaseRejected(CatalogItemId OfferId, PurchaseOutcome Outcome);
}
