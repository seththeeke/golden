using System;
using Golden.Core.Ids;
using UnityEngine;

namespace Golden.Presentation.Equipment
{
    /// <summary>Which placeholder model each piece of equipment shows (docs/specs/05-collection-and-equipment.md rule 3.6.1).</summary>
    [CreateAssetMenu(menuName = "Golden/Tool Visual Catalog")]
    public sealed class ToolVisualCatalog : ScriptableObject
    {
        [SerializeField] private ToolVisualEntry[] entries = Array.Empty<ToolVisualEntry>();

        /// <summary>Finds the model kind for <paramref name="id"/>; false when the catalog has no entry for it.</summary>
        public bool TryGetKind(EquipmentId id, out ToolModelKind kind)
        {
            for (var i = 0; i < entries.Length; i++)
            {
                var entry = entries[i];
                if (entry != null && string.Equals(entry.EquipmentId, id.Value, StringComparison.Ordinal))
                {
                    kind = entry.Kind;
                    return true;
                }
            }

            kind = default;
            return false;
        }

        /// <summary>Sets the entries; for tests and Editor tooling.</summary>
        internal void Configure(ToolVisualEntry[] entries)
        {
            this.entries = entries;
        }
    }
}
