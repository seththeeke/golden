using Golden.DevTools.Panel;

namespace Golden.DevTools.Commands
{
    /// <summary>Doors / Open all doors: <c>Doors.DevOpenAll()</c> (docs/specs/13-doors.md).</summary>
    public sealed class OpenAllDoorsCommand : IDevCommand
    {
        /// <inheritdoc/>
        public string Group => "Doors";

        /// <inheritdoc/>
        public string Name => "Open all doors";

        /// <inheritdoc/>
        public void Execute(DevContext context) => context.Session.Doors.DevOpenAll();
    }
}
