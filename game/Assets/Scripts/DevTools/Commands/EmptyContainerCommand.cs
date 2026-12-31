using Golden.DevTools.Panel;

namespace Golden.DevTools.Commands
{
    /// <summary>Container / Empty without payout: <c>Container.Empty()</c>.</summary>
    public sealed class EmptyContainerCommand : IDevCommand
    {
        /// <inheritdoc/>
        public string Group => "Container";

        /// <inheritdoc/>
        public string Name => "Empty without payout";

        /// <inheritdoc/>
        public void Execute(DevContext context) => context.Session.Container.Empty();
    }
}
