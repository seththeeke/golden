using Golden.Core.Ids;

namespace Golden.Core.Market
{
    /// <summary>Everything the pantry shows about one offer.</summary>
    /// <param name="Id">The offer's id.</param>
    /// <param name="DisplayName">The name shown to the player.</param>
    /// <param name="Description">One line shown to the player.</param>
    /// <param name="Category">The pantry tab the offer appears under.</param>
    /// <param name="Level">Purchases so far.</param>
    /// <param name="MaxLevel">The number of costs.</param>
    /// <param name="NextCostCoins">The next level's cost; null at the maximum level.</param>
    /// <param name="Status">Whether the offer can be bought now.</param>
    /// <param name="LockedBy">The first prerequisite below its minimum level; null when none is, or at the maximum level.</param>
    /// <param name="Refusal">The offer's refusal; <see cref="OfferRefusal.NONE"/> at the maximum level.</param>
    /// <param name="Effect">What the next purchase changes.</param>
    public sealed record OfferDescription(
        CatalogItemId Id, string DisplayName, string Description, string Category,
        int Level, int MaxLevel, decimal? NextCostCoins, OfferStatus Status,
        CatalogItemId? LockedBy, OfferRefusal Refusal, OfferEffect Effect);
}
