using Golden.DevTools.Panel;

namespace Golden.DevTools.Commands
{
    /// <summary>View / Toggle FPS (docs/specs/10-hud-and-devtools.md rule 3.4.4).</summary>
    public sealed class ToggleFpsCommand : IDevCommand
    {
        /// <inheritdoc/>
        public string Group => "View";

        /// <inheritdoc/>
        public string Name => "Toggle FPS";

        /// <inheritdoc/>
        public void Execute(DevContext context) => context.Panel.FpsOverlay.Toggle();
    }
}
