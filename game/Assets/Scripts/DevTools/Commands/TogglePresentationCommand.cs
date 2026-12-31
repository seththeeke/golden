using Golden.DevTools.Panel;

namespace Golden.DevTools.Commands
{
    /// <summary>View / Toggle presentation (docs/specs/10-hud-and-devtools.md rule 3.4.5).</summary>
    public sealed class TogglePresentationCommand : IDevCommand
    {
        /// <inheritdoc/>
        public string Group => "View";

        /// <inheritdoc/>
        public string Name => "Toggle presentation";

        /// <inheritdoc/>
        public void Execute(DevContext context) => context.Panel.PresentationToggle.Toggle();
    }
}
