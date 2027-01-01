namespace Golden.Core.Hair
{
    /// <summary>A named heap a layout always places (docs/specs/23-house-graybox.md rule 3.21.2), such as the one that holds a door shut; generated heaps keep their centers out of its inner part.</summary>
    /// <param name="Id">The zone id.</param>
    /// <param name="X">The center's x.</param>
    /// <param name="Z">The center's z.</param>
    /// <param name="Radius">The radius in meters.</param>
    /// <param name="Depth">The hair per square meter as a multiple of the plan's density.</param>
    public sealed record HairGate(string Id, double X, double Z, double Radius, double Depth);
}
