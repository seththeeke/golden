using Golden.Core.Equipment;
using Golden.Core.Hair;
using Golden.Core.Ids;

namespace Golden.Core.Definitions
{
    /// <summary>Everything a session is built from. Built once per session and never changed.</summary>
    /// <param name="Level">The level being played.</param>
    /// <param name="Player">The player's values.</param>
    /// <param name="HairWorld">The hair world's rules.</param>
    /// <param name="Equipment">Every tool.</param>
    public sealed record GameDefinition(
        LevelDefinition Level, PlayerDefinition Player, HairWorldDefinition HairWorld,
        Catalog<EquipmentId, EquipmentDefinition> Equipment);
}
