using System.Collections.Generic;
using Golden.Core.Definitions;
using Golden.Core.Ids;

namespace Golden.Core.Market.Offers
{
    /// <summary>Grants one tool, once (docs/specs/08-pantry-and-upgrades.md rule 3.2.2); a retiring offer upgrades the utensil line instead (docs/specs/16-equipment-tiers.md rules 3.1.4 to 3.1.6).</summary>
    public sealed class EquipmentOffer : IMarketOffer
    {
        /// <summary>Creates the offer.</summary>
        public EquipmentOffer(OfferCommon common, EquipmentId equipment, bool retires = false)
        {
            Common = common;
            Equipment = equipment;
            Retires = retires;
        }

        /// <summary>True when buying retires every lower utensil.</summary>
        public bool Retires { get; }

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
            else if (Retires && definition.Equipment[Equipment].ClearsZone)
            {
                problems.Add(new ConfigProblem(path, $"a retiring offer may not grant zone-clearing {Equipment}"));
            }
        }

        /// <inheritdoc/>
        public void Attach(MarketContext context)
        {
        }

        /// <inheritdoc/>
        public OfferRefusal CanApply(MarketContext context)
        {
            var loadout = context.Loadout;
            if (loadout.Owns(Equipment))
            {
                return OfferRefusal.ALREADY_OWNED;
            }

            if (Retires)
            {
                var tier = context.Definition.Equipment[Equipment].Tier;
                foreach (var owned in loadout.OwnedInTierOrder)
                {
                    if (!owned.ClearsZone && owned.Tier > tier)
                    {
                        return OfferRefusal.HAS_BETTER_TOOL;
                    }
                }
            }

            return OfferRefusal.NONE;
        }

        /// <inheritdoc/>
        public void Apply(MarketContext context, int newLevel)
        {
            if (Retires)
            {
                context.Loadout.Upgrade(Equipment);
            }
            else
            {
                context.Loadout.Grant(Equipment);
            }
        }

        /// <inheritdoc/>
        public OfferEffect Describe(MarketContext context) => OfferEffect.None;
    }
}
