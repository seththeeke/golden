using Golden.Core.Ids;

namespace Golden.Core.Boss
{
    /// <summary>A boss pile's hair changed.</summary>
    /// <param name="Pile">The pile's id.</param>
    /// <param name="RemainingFraction">Remaining over initial hair; above 1 for a hole that grew.</param>
    public sealed record BossPileChanged(ZoneId Pile, double RemainingFraction);
}
