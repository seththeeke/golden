using Golden.Core.Ids;

namespace Golden.Core.Containers
{
    /// <summary>A container the player carries.</summary>
    /// <param name="Id">The container's id.</param>
    /// <param name="DisplayName">The container's name shown to the player.</param>
    /// <param name="Tier">The container's tier, 1 or more.</param>
    /// <param name="CapacityHair">The most hair it holds.</param>
    public sealed record ContainerDefinition(ContainerId Id, string DisplayName, int Tier, double CapacityHair);
}
