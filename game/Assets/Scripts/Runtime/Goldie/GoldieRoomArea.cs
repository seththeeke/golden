using UnityEngine;

namespace Golden.Runtime.Goldie
{
    /// <summary>A room with no <c>RoomAuthoring</c>, such as the outdoor garden, as a box for Goldie's story (docs/specs/20-goldie-story.md rule 5.1.2), in world coordinates.</summary>
    public sealed class GoldieRoomArea : MonoBehaviour
    {
        [SerializeField] private string roomId = "";
        [SerializeField] private Vector3 min;
        [SerializeField] private Vector3 max;

        /// <summary>The room's id.</summary>
        public string RoomId => roomId;

        /// <summary>True when <paramref name="point"/> lies in the box, 0.2 m of margin past its sides.</summary>
        public bool Holds(Vector3 point) =>
            point.x >= min.x - GoldieStoryDriver.WallMarginMeters && point.x <= max.x + GoldieStoryDriver.WallMarginMeters
            && point.z >= min.z - GoldieStoryDriver.WallMarginMeters && point.z <= max.z + GoldieStoryDriver.WallMarginMeters
            && point.y >= min.y - 1f && point.y <= max.y + 1f;

        /// <summary>Sets every field; for tests and the builders.</summary>
        internal void Configure(string room, Vector3 low, Vector3 high)
        {
            roomId = room;
            min = Vector3.Min(low, high);
            max = Vector3.Max(low, high);
        }
    }
}
