using Golden.DevTools.Panel;

namespace Golden.DevTools.Commands
{
    /// <summary>Hair / Refill all zones: <c>Hair.DevRefillAll()</c>.</summary>
    public sealed class RefillAllZonesCommand : IDevCommand
    {
        /// <inheritdoc/>
        public string Group => "Hair";

        /// <inheritdoc/>
        public string Name => "Refill all zones";

        /// <inheritdoc/>
        public void Execute(DevContext context) => context.Session.Hair.DevRefillAll();
    }
}
