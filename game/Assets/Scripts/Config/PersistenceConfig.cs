using Golden.Core.Persistence;
using UnityEngine;

namespace Golden.Config
{
    /// <summary>Saving's values (docs/specs/09-persistence.md section 5).</summary>
    [CreateAssetMenu(menuName = "Golden/Persistence Config")]
    public sealed class PersistenceConfig : ScriptableObject
    {
        [SerializeField] private float autosaveIntervalSeconds;

        /// <summary>The values as a definition.</summary>
        public PersistenceDefinition ToDefinition() => new PersistenceDefinition(Exact.Of(autosaveIntervalSeconds));

        /// <summary>Sets every field; for tests and asset builders.</summary>
        internal void Configure(float autosaveInterval)
        {
            autosaveIntervalSeconds = autosaveInterval;
        }
    }
}
