using System.Collections.Generic;

namespace Golden.Core.Market
{
    /// <summary>One upgrade path in the pantry grid, with better upgrades further down (docs/specs/29-pantry-menu.md rule 3.1).</summary>
    /// <param name="Category">The category of the column's offers.</param>
    /// <param name="Title">The column's heading (rule 3.1.3).</param>
    /// <param name="Cells">The column's cells, top to bottom.</param>
    public sealed record MarketColumn(string Category, string Title, IReadOnlyList<MarketCell> Cells);
}
