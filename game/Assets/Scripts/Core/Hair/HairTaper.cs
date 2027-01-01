namespace Golden.Core.Hair
{
    /// <summary>A place the hair thins toward (docs/specs/23-house-graybox.md rule 3.21.2): the fill is scaled by <paramref name="Scale"/> within <paramref name="Inner"/> meters of (<paramref name="X"/>, <paramref name="Z"/>), easing back to full scale at <paramref name="Outer"/> meters.</summary>
    /// <param name="X">The point's x.</param>
    /// <param name="Z">The point's z.</param>
    /// <param name="Inner">The distance within which the full thinning holds.</param>
    /// <param name="Outer">The distance from which the fill is unscaled.</param>
    /// <param name="Scale">The fill's scale at the point.</param>
    public sealed record HairTaper(double X, double Z, double Inner, double Outer, double Scale);
}
