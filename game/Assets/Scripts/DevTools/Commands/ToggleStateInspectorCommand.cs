using Golden.DevTools.Panel;

namespace Golden.DevTools.Commands
{
    /// <summary>View / Toggle state inspector (docs/specs/10-hud-and-devtools.md rule 3.4.2).</summary>
    public sealed class ToggleStateInspectorCommand : IDevCommand
    {
        /// <inheritdoc/>
        public string Group => "View";

        /// <inheritdoc/>
        public string Name => "Toggle state inspector";

        /// <inheritdoc/>
        public void Execute(DevContext context) => context.Panel.StateInspector.Toggle();
    }
}
