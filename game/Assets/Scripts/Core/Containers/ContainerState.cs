using Golden.Core.Ids;

namespace Golden.Core.Containers
{
    /// <summary>The carried container and its contents.</summary>
    public sealed class ContainerState
    {
        internal ContainerState(ContainerId containerId, double contentsHair)
        {
            ContainerId = containerId;
            ContentsHair = contentsHair;
        }

        /// <summary>The carried container.</summary>
        public ContainerId ContainerId { get; internal set; }

        /// <summary>Hair in the container.</summary>
        public double ContentsHair { get; internal set; }
    }
}
