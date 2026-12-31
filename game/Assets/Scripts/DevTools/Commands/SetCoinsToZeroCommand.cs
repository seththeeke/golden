using Golden.DevTools.Panel;

namespace Golden.DevTools.Commands
{
    /// <summary>Economy / Set coins to 0: <c>Economy.DevSetCoins(0)</c>.</summary>
    public sealed class SetCoinsToZeroCommand : IDevCommand
    {
        /// <inheritdoc/>
        public string Group => "Economy";

        /// <inheritdoc/>
        public string Name => "Set coins to 0";

        /// <inheritdoc/>
        public void Execute(DevContext context) => context.Session.Economy.DevSetCoins(0m);
    }
}
