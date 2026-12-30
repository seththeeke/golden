using Golden.Core.Stats;

namespace Golden.Core.Market.Offers
{
    /// <summary>One stat change of a stat upgrade, per level bought.</summary>
    /// <param name="Stat">The stat changed.</param>
    /// <param name="Kind">Whether the value is a percent fraction or a flat amount.</param>
    /// <param name="ValuePerLevel">The amount added per level.</param>
    public sealed record StatModifier(StatId Stat, ModifierKind Kind, double ValuePerLevel);
}
