using Golden.Core.Containers;
using Golden.Core.Ids;
using UnityEngine;

namespace Golden.Config
{
    /// <summary>One container (docs/specs/06-container.md section 5).</summary>
    [CreateAssetMenu(menuName = "Golden/Container Config")]
    public sealed class ContainerConfig : ScriptableObject
    {
        [SerializeField] private string containerId = "";
        [SerializeField] private string displayName = "";
        [SerializeField] private int tier;
        [SerializeField] private float capacity;

        /// <summary>The container's id string.</summary>
        public string ContainerId => containerId;

        /// <summary>The values as a definition; the id must be valid.</summary>
        public ContainerDefinition ToDefinition() => new ContainerDefinition(new ContainerId(containerId), displayName, tier, Exact.Of(capacity));

        /// <summary>Sets every field; for tests and asset builders.</summary>
        internal void Configure(string id, string name, int containerTier, float capacityHair)
        {
            containerId = id;
            displayName = name;
            tier = containerTier;
            capacity = capacityHair;
        }
    }
}
