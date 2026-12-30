using Golden.Core.Ids;

namespace Golden.Core.Collection
{
    /// <summary>The player used a tool, whether or not it collected: each <c>USE</c>, and the first <c>HOLD_FRAME</c> of a press, unless paused.</summary>
    public sealed record ToolActivated(EquipmentId EquipmentId);
}
