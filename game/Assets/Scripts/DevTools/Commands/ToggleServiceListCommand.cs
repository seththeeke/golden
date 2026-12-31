using Golden.DevTools.Panel;

namespace Golden.DevTools.Commands
{
    /// <summary>View / Toggle service list (docs/specs/10-hud-and-devtools.md rule 3.4.3).</summary>
    public sealed class ToggleServiceListCommand : IDevCommand
    {
        /// <inheritdoc/>
        public string Group => "View";

        /// <inheritdoc/>
        public string Name => "Toggle service list";

        /// <inheritdoc/>
        public void Execute(DevContext context) => context.Panel.ServiceList.Toggle();
    }
}
