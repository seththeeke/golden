using Golden.DevTools.Panel;

namespace Golden.DevTools.Commands
{
    /// <summary>Hair / Toggle zone labels (docs/specs/10-hud-and-devtools.md rule 3.4.1).</summary>
    public sealed class ToggleZoneLabelsCommand : IDevCommand
    {
        /// <inheritdoc/>
        public string Group => "Hair";

        /// <inheritdoc/>
        public string Name => "Toggle zone labels";

        /// <inheritdoc/>
        public void Execute(DevContext context) => context.Panel.ZoneLabels.Toggle();
    }
}
