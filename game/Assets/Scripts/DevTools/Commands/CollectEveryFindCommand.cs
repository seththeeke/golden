using System.Linq;
using Golden.DevTools.Panel;

namespace Golden.DevTools.Commands
{
    /// <summary>Picks up every find waiting on the floor (docs/specs/32-hair-finds.md section 7).</summary>
    public sealed class CollectEveryFindCommand : IDevCommand
    {
        public string Group => PopFindCommand.FindsGroup;

        public string Name => "Collect every find";

        public void Execute(DevContext context)
        {
            foreach (var id in context.Session.Finds.Pending.Select(find => find.Id).ToList())
            {
                context.Session.Finds.Collect(id);
            }
        }
    }
}
