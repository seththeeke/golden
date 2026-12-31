namespace Golden.Editor
{
    /// <summary>One wall of a rectangular room (docs/specs/23-house-graybox.md rule 3.23.4): south at its least z, north at its greatest z, west at its least x, east at its greatest x.</summary>
    internal enum WallSide
    {
        SOUTH,
        NORTH,
        WEST,
        EAST,
    }
}
