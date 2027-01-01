using UnityEngine;

namespace Golden.Presentation.Hair
{
    /// <summary>A room's interior for the hair's room reveal (docs/specs/28-hair-at-scale.md rule 3.1.4): its id and its floor-to-ceiling box in world coordinates, written by the builders beside the room's <c>RoomAuthoring</c>.</summary>
    public sealed class HairRoomVolume : MonoBehaviour
    {
        [SerializeField] private string roomId = "";
        [SerializeField] private Vector3 interiorMin;
        [SerializeField] private Vector3 interiorMax;

        /// <summary>The id of the room.</summary>
        public string RoomId => roomId;

        /// <summary>The interior's lowest corner, on the floor, in world coordinates.</summary>
        public Vector3 InteriorMin => interiorMin;

        /// <summary>The interior's highest corner, at the ceiling, in world coordinates.</summary>
        public Vector3 InteriorMax => interiorMax;

        /// <summary>Sets every field; for tests and the builders.</summary>
        internal void Configure(string room, Vector3 min, Vector3 max)
        {
            roomId = room;
            interiorMin = min;
            interiorMax = max;
        }
    }
}
