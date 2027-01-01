using Golden.Core.Doors;
using Golden.Core.Ids;
using Golden.Runtime.Hair;
using UnityEngine;

namespace Golden.Runtime.Doors
{
    /// <summary>A door in a scene: its id, its name, the rooms it joins and the zone that holds it shut (docs/specs/13-doors.md section 6).</summary>
    public sealed class DoorAuthoring : MonoBehaviour
    {
        [SerializeField] private string doorId = "";
        [SerializeField] private string displayName = "";
        [SerializeField] private string fromRoom = "";
        [SerializeField] private string toRoom = "";
        [SerializeField] private HairZoneAuthoring? blockedBy;
        [SerializeField] private float requiredCleanliness;

        /// <summary>The door's id.</summary>
        public DoorId DoorId => new DoorId(doorId);

        /// <summary>The zone that holds the door shut, or null.</summary>
        public HairZoneAuthoring? BlockedBy => blockedBy;

        /// <summary>The overall cleanliness the door waits for; 0 for an ungated door (docs/specs/27-final-boss.md rule 3.1.1).</summary>
        public float RequiredCleanliness => requiredCleanliness;

        /// <summary>The door as a definition; <c>BlockedBy</c> is the zone id of <see cref="BlockedBy"/>, or null, and <c>RequiredCleanliness</c> the authored fraction.</summary>
        public DoorDefinition ToDefinition()
        {
            ZoneId? blocking = null;
            if (blockedBy != null)
            {
                blocking = blockedBy.ZoneId;
            }

            return new DoorDefinition(new DoorId(doorId), displayName, new RoomId(fromRoom), new RoomId(toRoom), blocking, (double)(decimal)requiredCleanliness);
        }

        /// <summary>Sets every field but the required cleanliness, which it clears; for tests and the playground builder.</summary>
        internal void Configure(string door, string name, string from, string to, HairZoneAuthoring? blocking) =>
            Configure(door, name, from, to, blocking, 0f);

        /// <summary>Sets every field; for tests and the builders.</summary>
        internal void Configure(string door, string name, string from, string to, HairZoneAuthoring? blocking, float required)
        {
            doorId = door;
            displayName = name;
            fromRoom = from;
            toRoom = to;
            blockedBy = blocking;
            requiredCleanliness = required;
        }
    }
}
