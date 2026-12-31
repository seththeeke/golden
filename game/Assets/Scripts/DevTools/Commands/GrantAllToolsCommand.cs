using System.Linq;
using Golden.DevTools.Panel;

namespace Golden.DevTools.Commands
{
    /// <summary>Equipment / Grant all tools: <c>Loadout.Grant</c> for every catalog tool in tier order, then equips the starting tool.</summary>
    public sealed class GrantAllToolsCommand : IDevCommand
    {
        /// <inheritdoc/>
        public string Group => "Equipment";

        /// <inheritdoc/>
        public string Name => "Grant all tools";

        /// <inheritdoc/>
        public void Execute(DevContext context)
        {
            var session = context.Session;
            foreach (var tool in session.Definition.Equipment.Items.OrderBy(t => t.Tier))
            {
                session.Loadout.Grant(tool.Id);
            }

            session.Loadout.Equip(session.Definition.Level.StartingEquipmentId);
        }
    }
}
