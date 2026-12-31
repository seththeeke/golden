using Newtonsoft.Json;

namespace Golden.Core.Persistence
{
    /// <summary>The saved container.</summary>
    public sealed class ContainerSave
    {
        /// <summary>The carried container's id.</summary>
        [JsonProperty("containerId")] public string ContainerId { get; set; } = "";

        /// <summary>Hair in the container.</summary>
        [JsonProperty("contentsHair")] public double ContentsHair { get; set; }
    }
}
