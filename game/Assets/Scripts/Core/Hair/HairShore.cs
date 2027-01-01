namespace Golden.Core.Hair
{
    /// <summary>The edge of a room's ocean of hair (docs/specs/23-house-graybox.md rule 3.21.2): along <c>(DirX, DirZ)</c> the fill rises from the plan's base at <paramref name="From"/> to full at <paramref name="To"/>, the line waving by <paramref name="Wave"/> meters every <paramref name="WaveLength"/> meters across it.</summary>
    /// <param name="DirX">The x part of the unit direction the ocean lies in.</param>
    /// <param name="DirZ">The z part of the unit direction the ocean lies in.</param>
    /// <param name="From">Where the rise starts, in meters along the direction.</param>
    /// <param name="To">Where the fill is full, in meters along the direction.</param>
    /// <param name="Wave">How far the shore line swings either way, in meters.</param>
    /// <param name="WaveLength">The length of one swing, in meters across the direction.</param>
    public sealed record HairShore(double DirX, double DirZ, double From, double To, double Wave, double WaveLength);
}
