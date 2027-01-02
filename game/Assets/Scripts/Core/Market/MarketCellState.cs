namespace Golden.Core.Market
{
    /// <summary>What a pantry cell shows (docs/specs/29-pantry-menu.md rule 3.1.5).</summary>
    public enum MarketCellState
    {
        /// <summary>The offer has reached the cell's level.</summary>
        OWNED,

        /// <summary>The cell is the offer's next level, and it can be bought now or once the balance covers it.</summary>
        NEXT,

        /// <summary>The cell cannot be bought yet.</summary>
        LOCKED,
    }
}
