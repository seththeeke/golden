namespace Golden.Core.Goldie
{
    /// <summary>Goldie took a new spot, or left the house for her barn (<paramref name="Spot"/> empty).</summary>
    /// <param name="Spot">The spot's id, or empty.</param>
    public sealed record GoldieSpotChanged(string Spot);
}
