using Golden.Core.Ids;

namespace Golden.Core.Hair
{
    /// <summary>A room: a group of zones.</summary>
    /// <param name="Id">The room's id.</param>
    /// <param name="DisplayName">The room's name shown to the player.</param>
    public sealed record RoomDefinition(RoomId Id, string DisplayName);
}
