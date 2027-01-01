using Golden.Core.Ids;

namespace Golden.Core.Boss
{
    /// <summary>A boss pile was removed: cleaned, or a hole that overflowed (rules 3.3.5 and 3.6.4).</summary>
    /// <param name="Pile">The pile's id.</param>
    public sealed record BossPileCleared(ZoneId Pile);
}
