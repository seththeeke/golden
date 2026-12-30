using Golden.Core.Ids;

namespace Golden.Core.Hair
{
    /// <summary>A zone's last hair was removed.</summary>
    public sealed record ZoneCleaned(ZoneId ZoneId, RoomId RoomId);
}
