using System.Numerics;
using Golden.Core.Ids;

namespace Golden.Core.Goldie
{
    /// <summary>One place Goldie is seen (docs/specs/20-goldie-story.md section 2): its id, its room, where she stands and faces, and her pose there.</summary>
    /// <param name="Id">The spot's id.</param>
    /// <param name="Room">The room whose entering shows her here.</param>
    /// <param name="Position">Her origin, on the floor under her body, in meters.</param>
    /// <param name="YawDegrees">The way she faces, clockwise from +z.</param>
    /// <param name="Pose">How she holds herself there.</param>
    /// <param name="Start">True for the spot she is at when a session begins.</param>
    /// <param name="AlsoIn">Other rooms whose entering shows her here, such as the entry for the Great Room's spot; none when null.</param>
    public sealed record GoldieSpotDefinition(string Id, RoomId Room, Vector3 Position, double YawDegrees, GoldieSpotPose Pose, bool Start, System.Collections.Generic.IReadOnlyList<RoomId>? AlsoIn = null)
    {
        /// <summary>True when entering <paramref name="room"/> shows her here.</summary>
        public bool Covers(RoomId room)
        {
            if (Room == room)
            {
                return true;
            }

            if (AlsoIn != null)
            {
                foreach (var other in AlsoIn)
                {
                    if (other == room)
                    {
                        return true;
                    }
                }
            }

            return false;
        }
    }
}
