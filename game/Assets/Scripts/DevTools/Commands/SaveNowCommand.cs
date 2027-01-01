using Golden.Core.Persistence;
using Golden.DevTools.Panel;

namespace Golden.DevTools.Commands
{
    /// <summary>Save / Save now: <c>Saves.SaveNow(MANUAL)</c> (docs/specs/09-persistence.md section 4.4).</summary>
    public sealed class SaveNowCommand : IDevCommand
    {
        /// <inheritdoc/>
        public string Group => "Save";

        /// <inheritdoc/>
        public string Name => "Save now";

        /// <inheritdoc/>
        public void Execute(DevContext context) => context.Session.Saves.SaveNow(SaveTrigger.MANUAL);
    }
}
