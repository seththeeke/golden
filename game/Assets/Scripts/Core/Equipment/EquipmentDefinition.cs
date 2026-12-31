using Golden.Core.Ids;

namespace Golden.Core.Equipment
{
    /// <summary>A tool: its targeting and activation modes and base values.</summary>
    /// <param name="Id">The tool's id.</param>
    /// <param name="DisplayName">The tool's name shown to the player.</param>
    /// <param name="Description">One line shown to the player.</param>
    /// <param name="Tier">The tool's tier, 1 to 8, and its slot key.</param>
    /// <param name="Targeting">What the tool collects from.</param>
    /// <param name="Activation">How the tool is used.</param>
    /// <param name="BaseAmountPerUse">Hair per use of a click tool.</param>
    /// <param name="BaseRatePerSecond">Hair per second of a hold tool.</param>
    /// <param name="BaseRangeMeters">How far the tool reaches.</param>
    /// <param name="BaseRadiusMeters">The radius of an area tool.</param>
    /// <param name="CooldownSeconds">Seconds between uses of a click tool.</param>
    /// <param name="ClearsZone">True for a tool whose use removes all remaining hair of its candidate zones and discards it, ignoring the container and starting no cooldown (docs/specs/05-collection-and-equipment.md rule 3.7).</param>
    public sealed record EquipmentDefinition(
        EquipmentId Id, string DisplayName, string Description, int Tier,
        Targeting Targeting, Activation Activation,
        double BaseAmountPerUse, double BaseRatePerSecond,
        double BaseRangeMeters, double BaseRadiusMeters, double CooldownSeconds,
        bool ClearsZone = false);
}
