using Golden.Core.Ids;

namespace Golden.Core.Market
{
    /// <summary>Another offer that must reach a minimum level before an offer can be bought.</summary>
    /// <param name="OfferId">The offer that must be bought first.</param>
    /// <param name="MinLevel">The level that offer must have reached.</param>
    public sealed record Prerequisite(CatalogItemId OfferId, int MinLevel);
}
