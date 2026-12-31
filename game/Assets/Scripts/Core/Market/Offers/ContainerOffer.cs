using System.Collections.Generic;
using Golden.Core.Definitions;
using Golden.Core.Ids;

namespace Golden.Core.Market.Offers
{
    /// <summary>Replaces the carried container with a bigger one, once (docs/specs/08-pantry-and-upgrades.md rule 3.2.3).</summary>
    public sealed class ContainerOffer : IMarketOffer
    {
        private const string CapacityLabel = "Capacity";

        /// <summary>Creates the offer.</summary>
        public ContainerOffer(OfferCommon common, ContainerId container)
        {
            Common = common;
            Container = container;
        }

        /// <inheritdoc/>
        public OfferCommon Common { get; }

        /// <summary>The container granted.</summary>
        public ContainerId Container { get; }

        /// <inheritdoc/>
        public void Validate(GameDefinition definition, string path, List<ConfigProblem> problems)
        {
            if (Common.CostsCoins.Count != 1)
            {
                problems.Add(new ConfigProblem(path, "must have exactly one cost"));
            }

            if (!definition.Containers.Contains(Container))
            {
                problems.Add(new ConfigProblem(path, $"unknown container {Container}"));
            }
        }

        /// <inheritdoc/>
        public void Attach(MarketContext context)
        {
        }

        /// <inheritdoc/>
        public OfferRefusal CanApply(MarketContext context)
        {
            var carried = context.Container.Current;
            if (carried.Id == Container)
            {
                return OfferRefusal.ALREADY_OWNED;
            }

            return context.Definition.Containers[Container].CapacityHair > carried.CapacityHair ? OfferRefusal.NONE : OfferRefusal.NOT_AN_UPGRADE;
        }

        /// <inheritdoc/>
        public void Apply(MarketContext context, int newLevel) => context.Container.Replace(Container);

        /// <inheritdoc/>
        public OfferEffect Describe(MarketContext context) =>
            new OfferEffect(EffectUnit.COUNT, CapacityLabel, context.Container.CapacityHair, context.Definition.Containers[Container].CapacityHair);
    }
}
