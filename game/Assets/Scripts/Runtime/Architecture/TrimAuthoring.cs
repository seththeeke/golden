using UnityEngine;

namespace Golden.Runtime.Architecture
{
    /// <summary>One straight run of baseboard or crown molding: its kind and the room it belongs to (docs/specs/23-house-graybox.md rule 3.9.5).</summary>
    /// <remarks>The run has no collider; the builder places it on the room side of its wall.</remarks>
    public sealed class TrimAuthoring : MonoBehaviour
    {
        [SerializeField] private TrimKind kind;
        [SerializeField] private string roomId = "";

        /// <summary>The run's kind.</summary>
        public TrimKind Kind => kind;

        /// <summary>The id of the room whose wall the run lines.</summary>
        public string RoomId => roomId;

        /// <summary>Sets every field; for tests and the builders.</summary>
        internal void Configure(TrimKind trimKind, string trimRoomId)
        {
            kind = trimKind;
            roomId = trimRoomId;
        }
    }
}
