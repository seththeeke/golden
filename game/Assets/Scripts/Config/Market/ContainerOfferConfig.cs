using System.Collections.Generic;
using Golden.Core.Definitions;
using Golden.Core.Ids;
using Golden.Core.Market;
using Golden.Core.Market.Offers;
using UnityEngine;

namespace Golden.Config
{
    /// <summary>A container offer (docs/specs/08-pantry-and-upgrades.md section 4.4).</summary>
    [CreateAssetMenu(menuName = "Golden/Market/Container")]
    public sealed class ContainerOfferConfig : MarketOfferConfig
    {
        [SerializeField] private ContainerConfig? container;

        /// <inheritdoc/>
        protected override IMarketOffer? Create(OfferCommon common, string path, List<ConfigProblem> problems)
        {
            if (container == null)
            {
                problems.Add(new ConfigProblem(path, "container is not set"));
                return null;
            }

            if (!IdFormat.IsValid(container.ContainerId))
            {
                problems.Add(new ConfigProblem(path, $"container invalid id {container.ContainerId}"));
                return null;
            }

            return new ContainerOffer(common, new ContainerId(container.ContainerId));
        }

        /// <summary>Sets the granted container; for tests and asset builders.</summary>
        internal void Configure(ContainerConfig? granted)
        {
            container = granted;
        }
    }
}
