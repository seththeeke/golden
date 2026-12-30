using Golden.Core.Ids;

namespace Golden.Core.Containers
{
    /// <summary>The container's contents or the carried container changed.</summary>
    public sealed record ContainerChanged(ContainerId ContainerId, double ContentsHair, double CapacityHair, double FillFraction);
}
