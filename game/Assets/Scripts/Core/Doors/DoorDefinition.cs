using Golden.Core.Ids;

namespace Golden.Core.Doors
{
    /// <summary>A door joining two rooms, optionally held shut by a hair zone (docs/specs/13-doors.md rule 3.1).</summary>
    /// <param name="Id">The door's id.</param>
    /// <param name="DisplayName">The door's name.</param>
    /// <param name="FromRoom">The room the door is opened from.</param>
    /// <param name="ToRoom">The room the door leads to.</param>
    /// <param name="BlockedBy">A zone in <paramref name="FromRoom"/> that holds the door shut while it blocks, or null.</param>
    /// <param name="RequiredCleanliness">The overall cleanliness the door waits for; above 0 makes the door gated (docs/specs/27-final-boss.md rule 3.1.1).</param>
    public sealed record DoorDefinition(DoorId Id, string DisplayName, RoomId FromRoom, RoomId ToRoom, ZoneId? BlockedBy, double RequiredCleanliness = 0);
}
