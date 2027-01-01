using Golden.Core.Ids;

namespace Golden.Core.Market
{
    /// <summary>One purchase in the pantry grid (docs/specs/28-pantry-menu.md rule 3.1.4).</summary>
    /// <param name="OfferId">The offer the cell buys a level of.</param>
    /// <param name="Level">The level the cell stands for, 1 to the offer's maximum.</param>
    /// <param name="State">Whether the level is owned, next or locked.</param>
    public sealed record MarketCell(CatalogItemId OfferId, int Level, MarketCellState State);
}
