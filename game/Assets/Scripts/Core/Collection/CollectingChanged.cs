using Golden.Core.Ids;

namespace Golden.Core.Collection
{
    /// <summary>A hold tool started or stopped collecting.</summary>
    public sealed record CollectingChanged(EquipmentId EquipmentId, bool IsCollecting);
}
