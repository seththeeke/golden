using Golden.Core.Ids;

namespace Golden.Core.Collection
{
    /// <summary>A use was refused because the container is full or the tool is cooling down.</summary>
    public sealed record CollectionDenied(EquipmentId EquipmentId, CollectionOutcome Outcome);
}
