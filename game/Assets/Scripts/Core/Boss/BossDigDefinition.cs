namespace Golden.Core.Boss
{
    /// <summary>Phase 2: the dig (docs/specs/27-final-boss.md rule 3.6).</summary>
    /// <param name="TimeLimitSeconds">The phase timer.</param>
    /// <param name="Scale">Goldie's size in the phase.</param>
    /// <param name="IntervalSeconds">Seconds between holes.</param>
    /// <param name="MaxActiveHoles">The most holes open at once.</param>
    /// <param name="HoleCount">The number of holes in all.</param>
    /// <param name="HoleRadiusMeters">Each hole's radius.</param>
    /// <param name="DigRadiusMeters">Holes open within this distance of the arena's center.</param>
    /// <param name="StartHair">A hole's hair when it opens.</param>
    /// <param name="GrowthHairPerSecond">The hair an open hole gains each second.</param>
    /// <param name="OverflowHair">A hole at this much hair overflows into a mound.</param>
    /// <param name="MoundHair">The hair of an overflow mound.</param>
    /// <param name="MoundRadiusMeters">The radius of an overflow mound.</param>
    public sealed record BossDigDefinition(
        double TimeLimitSeconds, double Scale, double IntervalSeconds, int MaxActiveHoles, int HoleCount, double HoleRadiusMeters,
        double DigRadiusMeters, double StartHair, double GrowthHairPerSecond, double OverflowHair, double MoundHair, double MoundRadiusMeters);
}
