using System.Numerics;
using Golden.Core.Ids;

namespace Golden.Core.Boss
{
    /// <summary>A boss pile appeared (rule 3.3.1).</summary>
    /// <param name="Pile">The pile's id.</param>
    /// <param name="Kind">What made it.</param>
    /// <param name="Center">Its center on the floor.</param>
    /// <param name="RadiusMeters">Its radius.</param>
    /// <param name="Hair">The hair it starts with.</param>
    public sealed record BossPileAdded(ZoneId Pile, BossPileKind Kind, Vector3 Center, double RadiusMeters, double Hair);
}
