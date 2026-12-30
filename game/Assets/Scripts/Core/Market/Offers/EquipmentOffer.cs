using System.Collections.Generic;
using Golden.Core.Definitions;
using Golden.Core.Ids;

namespace Golden.Core.Market.Offers
{
    /// <summary>Grants one tool, once (docs/specs/08-pantry-and-upgrades.md rule 3.2.2).</summary>
    public sealed class EquipmentOffer : IMarketOffer
    {
        /// <summary>Creates the offer.</summary>
        public EquipmentOffer(OfferCommon common, EquipmentId equipment)
        {
            Common = common;
            Equipment = equipment;
        }

        /// <inheritdoc/>
        public OfferCommon Common { get; }

        /// <summary>The tool granted.</summary>
        public EquipmentId Equipment { get; }

        /// <inheritdoc/>
        public void Validate(GameDefinition definition, string path, List<ConfigProblem> problems)
        {
            if (Common.CostsCoins.Count != 1)
            {
                problems.Add(new ConfigProblem(path, "must have exactly one cost"));
            }

            if (!definition.Equipment.Contains(Equipment))
            {
                problems.Add(new ConfigProblem(path, $"unknown equipment {Equipment}"));
            }
        }

        /// <inheritdoc/>
        public void Attach(MarketContext context)
        {
        }

        /// <inheritdoc/>
        public OfferRefusal CanApply(MarketContext context) => context.Loadout.Owns(Equipment) ? OfferRefusal.ALREADY_OWNED : OfferRefusal.NONE;

        /// <inheritdoc/>
        public void Apply(MarketContext context, int newLevel) => context.Loadout.Grant(Equipment);

        /// <inheritdoc/>
        public OfferEffect Describe(MarketContext context) => OfferEffect.None;
    }
}
