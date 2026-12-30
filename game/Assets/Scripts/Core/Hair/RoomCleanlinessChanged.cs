using Golden.Core.Ids;

namespace Golden.Core.Hair
{
    /// <summary>A room's whole-percent cleanliness changed.</summary>
    public sealed record RoomCleanlinessChanged(RoomId RoomId, double Cleanliness);
}
