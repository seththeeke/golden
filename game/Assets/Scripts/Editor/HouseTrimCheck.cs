using System.Collections.Generic;
using System.Linq;
using Golden.Config;
using Golden.Runtime.Architecture;
using UnityEngine.SceneManagement;

namespace Golden.Editor
{
    /// <summary>
    /// The build gate of docs/specs/23-house-graybox.md rule 3.22.3: every indoor room of the level has one <see cref="RoomAuthoring"/>,
    /// crown molding along 90 % or more of its perimeter and baseboards along 60 % or more, so a room added without trim fails the
    /// rebuild. A room whose plan in <see cref="HouseRooms.All"/> lies outdoors (rule 3.23.2) has no trim and needs no
    /// <see cref="RoomAuthoring"/>.
    /// </summary>
    internal static class HouseTrimCheck
    {
        /// <summary>Rule 3.22.3: the least share of a room's perimeter its crown runs cover.</summary>
        internal const float CrownMinimum = 0.9f;

        /// <summary>Rule 3.22.3: the least share of a room's perimeter its baseboards cover.</summary>
        internal const float BaseboardMinimum = 0.6f;

        /// <summary>Throws <see cref="System.InvalidOperationException"/> listing every indoor room of <paramref name="level"/> that fails the gate in <paramref name="scene"/>.</summary>
        internal static void Validate(Scene scene, LevelConfig level)
        {
            var roots = scene.GetRootGameObjects();
            var rooms = roots.SelectMany(go => go.GetComponentsInChildren<RoomAuthoring>(true)).ToArray();
            var runs = roots.SelectMany(go => go.GetComponentsInChildren<TrimAuthoring>(true)).ToArray();
            var failures = new List<string>();
            // Goldie's barn is no house room: it has plank walls and no trim (docs/specs/27-final-boss.md rule 3.2.2).
            foreach (var entry in level.Rooms.Where(candidate => !HouseRooms.IsOutdoors(candidate.RoomId) && candidate.RoomId != BossArenaBuilder.ArenaRoom))
            {
                var matches = rooms.Where(room => room.RoomId == entry.RoomId).ToArray();
                if (matches.Length != 1)
                {
                    failures.Add($"{entry.RoomId} has {matches.Length} RoomAuthoring components, not one");
                    continue;
                }

                var crown = matches[0].Coverage(runs, TrimKind.CROWN);
                if (crown < CrownMinimum)
                {
                    failures.Add($"{entry.RoomId}: crown molding covers {crown * 100f:F0} % of its perimeter, under {CrownMinimum * 100f:F0} %");
                }

                var baseboard = matches[0].Coverage(runs, TrimKind.BASEBOARD);
                if (baseboard < BaseboardMinimum)
                {
                    failures.Add($"{entry.RoomId}: baseboards cover {baseboard * 100f:F0} % of its perimeter, under {BaseboardMinimum * 100f:F0} %");
                }
            }

            if (failures.Count > 0)
            {
                throw new System.InvalidOperationException(
                    "Rule 3.22.3: every room needs trim; build its runs in HouseTrim.\n" + string.Join("\n", failures));
            }
        }
    }
}
