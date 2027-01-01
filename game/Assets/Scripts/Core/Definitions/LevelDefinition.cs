using Golden.Core.Boss;
using Golden.Core.Doors;
using Golden.Core.Hair;
using Golden.Core.Ids;

namespace Golden.Core.Definitions
{
    /// <summary>A level: its id, its name for the player and the save slot it writes.</summary>
    /// <param name="Id">The level's id.</param>
    /// <param name="DisplayName">The level's name shown to the player.</param>
    /// <param name="SaveSlot">The save slot name, in the id format.</param>
    /// <param name="Rooms">The level's rooms.</param>
    /// <param name="Zones">The level's hair zones.</param>
    /// <param name="StartingEquipmentId">The tool a new game owns and equips.</param>
    /// <param name="StartingContainerId">The container a new game carries, empty.</param>
    /// <param name="Doors">The level's doors (docs/specs/13-doors.md).</param>
    /// <param name="Boss">The level's final battle, or null (docs/specs/27-final-boss.md).</param>
    public sealed record LevelDefinition(
        LevelId Id, string DisplayName, string SaveSlot,
        Catalog<RoomId, RoomDefinition> Rooms, Catalog<ZoneId, HairZoneDefinition> Zones,
        EquipmentId StartingEquipmentId, ContainerId StartingContainerId,
        Catalog<DoorId, DoorDefinition> Doors,
        BossDefinition? Boss = null);
}
