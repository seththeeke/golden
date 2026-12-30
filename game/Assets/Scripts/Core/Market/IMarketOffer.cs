using System.Collections.Generic;
using Golden.Core.Definitions;

namespace Golden.Core.Market
{
    /// <summary>A plug-in the market sells: it supplies its own outcome, refusal and effect (docs/specs/08-pantry-and-upgrades.md rule 3.1).</summary>
    public interface IMarketOffer
    {
        /// <summary>What every offer shares; the maximum level is <c>Common.CostsCoins.Count</c>.</summary>
        OfferCommon Common { get; }

        /// <summary>Adds this offer's own problems with <paramref name="definition"/> at <paramref name="path"/>.</summary>
        void Validate(GameDefinition definition, string path, List<ConfigProblem> problems);

        /// <summary>Called once per session after the market is built; registers stat sources.</summary>
        void Attach(MarketContext context);

        /// <summary>Why the outcome cannot apply now, or <see cref="OfferRefusal.NONE"/>.</summary>
        OfferRefusal CanApply(MarketContext context);

        /// <summary>Applies the outcome of reaching <paramref name="newLevel"/>.</summary>
        void Apply(MarketContext context, int newLevel);

        /// <summary>What the next purchase changes.</summary>
        OfferEffect Describe(MarketContext context);
    }
}
