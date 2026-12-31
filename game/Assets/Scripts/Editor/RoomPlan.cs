using System;
using System.Collections.Generic;

namespace Golden.Editor
{
    /// <summary>
    /// One rectangular room of docs/specs/23-house-graybox.md rule 3.23.4: its id, display name, shell root under <c>House</c>, interior
    /// bounds, ceiling, doors and open spans. <see cref="HouseTrim"/> builds the room's trim and <c>RoomAuthoring</c> from it, and
    /// <see cref="HouseRooms.LevelEntries"/> lists it in <c>HouseLevel.asset</c>.
    /// </summary>
    internal sealed class RoomPlan
    {
        public RoomPlan(string roomId, string displayName, string root, float minX, float maxX, float minZ, float maxZ,
            float ceiling = 3.6576f, bool outdoors = false, RoomDoorGap[]? doors = null, RoomOpenSpan[]? open = null)
        {
            if (minX >= maxX || minZ >= maxZ || ceiling <= 0f)
            {
                throw new ArgumentException($"{roomId}'s interior bounds are empty.");
            }

            RoomId = roomId;
            DisplayName = displayName;
            Root = root;
            MinX = minX;
            MaxX = maxX;
            MinZ = minZ;
            MaxZ = maxZ;
            Ceiling = ceiling;
            Outdoors = outdoors;
            Doors = doors ?? Array.Empty<RoomDoorGap>();
            Open = open ?? Array.Empty<RoomOpenSpan>();
        }

        /// <summary>The room's id in the level.</summary>
        public string RoomId { get; }

        /// <summary>The room's name shown to the player.</summary>
        public string DisplayName { get; }

        /// <summary>The shell's name under <c>House</c>, also the prefix of the room's trim runs' names.</summary>
        public string Root { get; }

        /// <summary>The interior's west face.</summary>
        public float MinX { get; }

        /// <summary>The interior's east face.</summary>
        public float MaxX { get; }

        /// <summary>The interior's south face.</summary>
        public float MinZ { get; }

        /// <summary>The interior's north face.</summary>
        public float MaxZ { get; }

        /// <summary>The ceiling's height above the floor, where the crown's top sits.</summary>
        public float Ceiling { get; }

        /// <summary>Whether the room lies outdoors, with no ceiling, trim or <c>RoomAuthoring</c>.</summary>
        public bool Outdoors { get; }

        /// <summary>Every door in the room's walls, a door between two rooms listed by both.</summary>
        public IReadOnlyList<RoomDoorGap> Doors { get; }

        /// <summary>Every stretch of the room's outline open to another room.</summary>
        public IReadOnlyList<RoomOpenSpan> Open { get; }
    }
}
