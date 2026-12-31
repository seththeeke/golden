using Golden.Core.Ids;

namespace Golden.Core.Doors
{
    /// <summary>A door opened; it stays open for the rest of the game.</summary>
    /// <param name="DoorId">The door.</param>
    public sealed record DoorOpened(DoorId DoorId);
}
