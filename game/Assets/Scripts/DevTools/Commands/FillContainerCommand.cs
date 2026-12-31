using Golden.DevTools.Panel;

namespace Golden.DevTools.Commands
{
    /// <summary>Container / Fill: <c>Container.DevFill()</c>.</summary>
    public sealed class FillContainerCommand : IDevCommand
    {
        /// <inheritdoc/>
        public string Group => "Container";

        /// <inheritdoc/>
        public string Name => "Fill";

        /// <inheritdoc/>
        public void Execute(DevContext context) => context.Session.Container.DevFill();
    }
}
