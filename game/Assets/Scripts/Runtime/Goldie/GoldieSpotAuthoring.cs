using Golden.Core.Goldie;
using Golden.Core.Ids;
using UnityEngine;

namespace Golden.Runtime.Goldie
{
    /// <summary>One of Goldie's spots in the scene (docs/specs/20-goldie-story.md section 2): its transform is where she stands and faces; a blocker, if any, stops the player only while she is here.</summary>
    public sealed class GoldieSpotAuthoring : MonoBehaviour
    {
        [SerializeField] private string spotId = "";
        [SerializeField] private string roomId = "";
        [SerializeField] private GoldieSpotPose pose;
        [SerializeField] private bool start;
        [SerializeField] private Collider? blocker;

        /// <summary>The spot's id.</summary>
        public string SpotId => spotId;

        /// <summary>The collider that stands for her body here, or null.</summary>
        public Collider? Blocker => blocker;

        /// <summary>The spot as the simulation reads it.</summary>
        public GoldieSpotDefinition ToDefinition()
        {
            var p = transform.position;
            return new GoldieSpotDefinition(spotId, new RoomId(roomId), new System.Numerics.Vector3(p.x, p.y, p.z), transform.eulerAngles.y, pose, start);
        }

        /// <summary>Sets every field; for tests and the builders.</summary>
        internal void Configure(string spot, string room, GoldieSpotPose spotPose, bool isStart, Collider? body = null)
        {
            spotId = spot;
            roomId = room;
            pose = spotPose;
            start = isStart;
            blocker = body;
        }
    }
}
