using Golden.Core.Finds;
using Golden.Core.Hair;
using Golden.Core.Ids;
using Golden.DevTools.Panel;
using UnityEngine;

namespace Golden.DevTools.Commands
{
    /// <summary>Pops a find out of the level zone nearest the player that still holds hair (docs/specs/31-hair-finds.md section 7).</summary>
    public sealed class PopFindCommand : IDevCommand
    {
        /// <summary>The group of every find command.</summary>
        public const string FindsGroup = "Finds";

        private readonly FindKind _kind;

        public PopFindCommand(FindKind kind, string name)
        {
            _kind = kind;
            Name = name;
        }

        public string Group => FindsGroup;

        public string Name { get; }

        public void Execute(DevContext context)
        {
            var at = context.ViewCamera.transform.position;
            var session = context.Session;
            ZoneId? nearest = null;
            var best = double.MaxValue;
            foreach (var zone in session.Definition.Level.Zones.Items)
            {
                if (!(session.Hair.Remaining(zone.Id) > 0))
                {
                    continue;
                }

                var dx = zone.Center.X - at.x;
                var dz = zone.Center.Z - at.z;
                var distance = (dx * dx) + (dz * dz);
                if (distance < best)
                {
                    best = distance;
                    nearest = zone.Id;
                }
            }

            if (nearest is { } id)
            {
                session.Finds.DevSpawn(_kind, id);
            }
        }
    }
}
