namespace Golden.Core.Hair
{
    /// <summary>One pile a layout places: its zone id, center, radius and starting hair.</summary>
    /// <param name="Id">The zone id.</param>
    /// <param name="X">The center's x.</param>
    /// <param name="Z">The center's z.</param>
    /// <param name="Radius">The radius in meters.</param>
    /// <param name="Hair">The starting hair.</param>
    public sealed record HairLayoutPile(string Id, double X, double Z, double Radius, double Hair);
}
