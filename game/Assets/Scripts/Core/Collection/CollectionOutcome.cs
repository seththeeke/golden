namespace Golden.Core.Collection
{
    /// <summary>What a collection request did.</summary>
    public enum CollectionOutcome
    {
        /// <summary>Hair moved into the container.</summary>
        COLLECTED,

        /// <summary>No zone with hair was aimed at.</summary>
        NO_TARGET,

        /// <summary>The aimed zone is beyond the tool's range.</summary>
        OUT_OF_RANGE,

        /// <summary>The container has no space.</summary>
        CONTAINER_FULL,

        /// <summary>The click tool is cooling down.</summary>
        COOLING_DOWN,

        /// <summary>The session is paused.</summary>
        PAUSED,
    }
}
