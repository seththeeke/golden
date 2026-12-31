using UnityEngine;

namespace Golden.Runtime.Architecture
{
    /// <summary>One piece of house dressing: its kind and the room it belongs to (docs/specs/23-house-graybox.md rule 3.14).</summary>
    /// <remarks>Floor-standing pieces hold one collider; wall-mounted, hanging and floor-covering pieces hold none.</remarks>
    public sealed class DecorAuthoring : MonoBehaviour
    {
        [SerializeField] private DecorKind kind;
        [SerializeField] private string roomId = "";

        /// <summary>The piece's kind.</summary>
        public DecorKind Kind => kind;

        /// <summary>The id of the room the piece stands in.</summary>
        public string RoomId => roomId;

        /// <summary>Sets every field; for tests and the builders.</summary>
        internal void Configure(DecorKind decorKind, string decorRoomId)
        {
            kind = decorKind;
            roomId = decorRoomId;
        }
    }
}
