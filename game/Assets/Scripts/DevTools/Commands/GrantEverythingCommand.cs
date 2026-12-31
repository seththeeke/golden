using Golden.DevTools.Panel;

namespace Golden.DevTools.Commands
{
    /// <summary>Pantry / Grant everything: <c>DevGrantFree</c> on each offer the pantry lists until it is at its maximum; development-only offers count only with the development market on (docs/specs/10-hud-and-devtools.md rule 3.4.6).</summary>
    public sealed class GrantEverythingCommand : IDevCommand
    {
        /// <inheritdoc/>
        public string Group => "Pantry";

        /// <inheritdoc/>
        public string Name => "Grant everything";

        /// <inheritdoc/>
        public void Execute(DevContext context)
        {
            var market = context.Session.Market;
            foreach (var offer in context.Session.Definition.Market.Items)
            {
                if (offer.Common.DevOnly && !market.DevMarketEnabled)
                {
                    continue;
                }

                var id = offer.Common.Id;
                for (var level = market.Level(id); level < offer.Common.CostsCoins.Count; level++)
                {
                    market.DevGrantFree(id);
                }
            }
        }
    }
}
