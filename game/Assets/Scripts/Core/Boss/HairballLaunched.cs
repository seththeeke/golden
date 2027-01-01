using System.Numerics;

namespace Golden.Core.Boss
{
    /// <summary>Goldie hurled a hairball (rule 3.7.2).</summary>
    /// <param name="Id">The hairball's id, unique in its session.</param>
    /// <param name="From">Where it leaves Goldie.</param>
    /// <param name="To">Where it lands, on the floor.</param>
    /// <param name="FlightSeconds">Seconds until it lands.</param>
    public sealed record HairballLaunched(int Id, Vector3 From, Vector3 To, double FlightSeconds);
}
