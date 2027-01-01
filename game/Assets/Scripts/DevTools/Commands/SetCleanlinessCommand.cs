using System;
using System.Linq;
using Golden.DevTools.Panel;

namespace Golden.DevTools.Commands
{
    /// <summary>
    /// Boss / Set cleanliness to 80%: removes level hair in zone id order, each zone only as far as needed, until overall cleanliness
    /// is at least the boss's required cleanliness (docs/specs/27-final-boss.md rule 7.6.4). Boss hair is never touched.
    /// </summary>
    public sealed class SetCleanlinessCommand : IDevCommand
    {
        /// <summary>A removal this much past the exact amount, so rounding never leaves the level a hair short.</summary>
        private const double OvershootHair = 1e-6;

        /// <inheritdoc/>
        public string Group => BossCommands.Group;

        /// <inheritdoc/>
        public string Name => "Set cleanliness to 80%";

        /// <inheritdoc/>
        public void Execute(DevContext context)
        {
            var session = context.Session;
            var boss = session.Definition.Level.Boss ?? throw new InvalidOperationException("the level has no boss");
            var hair = session.Hair;
            var zones = session.Definition.Level.Zones.Items.OrderBy(zone => zone.Id).ToList();
            var initial = zones.Sum(zone => zone.InitialHair);
            foreach (var zone in zones)
            {
                if (hair.OverallCleanliness >= boss.RequiredCleanliness)
                {
                    return;
                }

                var excess = (boss.RequiredCleanliness - hair.OverallCleanliness) * initial;
                hair.Remove(zone.Id, Math.Min(hair.Remaining(zone.Id), excess + OvershootHair));
            }
        }
    }
}
