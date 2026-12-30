using System;
using UnityEngine;

namespace Golden.Presentation.Equipment
{
    /// <summary>Maps one equipment id to the model it shows in the hand.</summary>
    [Serializable]
    public sealed class ToolVisualEntry
    {
        [SerializeField] private string equipmentId = "";
        [SerializeField] private ToolModelKind kind;

        /// <summary>An empty entry; for serialization.</summary>
        public ToolVisualEntry()
        {
        }

        /// <summary>An entry mapping <paramref name="equipmentId"/> to <paramref name="kind"/>.</summary>
        public ToolVisualEntry(string equipmentId, ToolModelKind kind)
        {
            this.equipmentId = equipmentId;
            this.kind = kind;
        }

        /// <summary>The equipment id string.</summary>
        public string EquipmentId => equipmentId;

        /// <summary>The model the equipment shows.</summary>
        public ToolModelKind Kind => kind;
    }
}
