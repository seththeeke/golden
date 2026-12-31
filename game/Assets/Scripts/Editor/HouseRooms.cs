using System.Collections.Generic;
using System.Linq;

namespace Golden.Editor
{
    /// <summary>
    /// Every <see cref="RoomPlan"/> of docs/specs/23-house-graybox.md rule 3.23.2, in the level's order after the first six rooms.
    /// <see cref="HouseTrim"/> trims each indoor plan, <see cref="HouseTrimCheck"/> skips the outdoor ones, and
    /// <see cref="LevelEntries"/> adds every plan to <c>HouseLevel.asset</c> (rule 3.23.4).
    /// </summary>
    internal static class HouseRooms
    {
        /// <summary>The plans, west and pool halls first, the kids' rooms last.</summary>
        [Unity.Scripting.LifecycleManagement.NoAutoStaticsCleanup]
        internal static readonly RoomPlan[] All =
        {
            HouseHalls.West,
            HouseHalls.PoolHall,
            HouseGarage.Plan,
            HouseGarden.Plan,
            HousePool.Plan,
            HouseGameRoom.Plan,
            HouseGym.Plan,
            HouseHalls.East,
            HouseHalls.Kids,
            HouseHalls.North,
            HouseKids.Boy,
            HouseKids.Girl,
            HouseKids.Bath,
        };

        /// <summary>Each plan's room id and display name, in <see cref="All"/>'s order, for <c>HouseLevel.asset</c>'s rooms.</summary>
        internal static IEnumerable<(string Id, string Name)> LevelEntries() => All.Select(plan => (Id: plan.RoomId, Name: plan.DisplayName));

        /// <summary>Whether a plan with <paramref name="roomId"/> lies outdoors, so its room needs no trim and no <c>RoomAuthoring</c>.</summary>
        internal static bool IsOutdoors(string roomId) => All.Any(plan => plan.RoomId == roomId && plan.Outdoors);

        /// <summary>Whether a point on the ground lies inside an indoor room of rule 3.23.2, with <paramref name="margin"/> metres to spare.</summary>
        internal static bool Indoors(float x, float z, float margin) =>
            All.Any(plan => !plan.Outdoors && x > plan.MinX - margin && x < plan.MaxX + margin && z > plan.MinZ - margin && z < plan.MaxZ + margin);
    }
}
