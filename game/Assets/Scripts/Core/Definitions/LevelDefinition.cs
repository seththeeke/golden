using Golden.Core.Ids;

namespace Golden.Core.Definitions
{
    /// <summary>A level: its id, its name for the player and the save slot it writes.</summary>
    /// <param name="Id">The level's id.</param>
    /// <param name="DisplayName">The level's name shown to the player.</param>
    /// <param name="SaveSlot">The save slot name, in the id format.</param>
    public sealed record LevelDefinition(LevelId Id, string DisplayName, string SaveSlot);
}
