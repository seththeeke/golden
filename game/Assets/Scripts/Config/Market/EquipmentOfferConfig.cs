using System.Collections.Generic;
using Golden.Core.Definitions;
using Golden.Core.Ids;
using Golden.Core.Market;
using Golden.Core.Market.Offers;
using UnityEngine;

namespace Golden.Config
{
    /// <summary>A tool offer (docs/specs/08-pantry-and-upgrades.md section 4.4).</summary>
    [CreateAssetMenu(menuName = "Golden/Market/Equipment")]
    public sealed class EquipmentOfferConfig : MarketOfferConfig
    {
        [SerializeField] private EquipmentConfig? equipment;

        /// <inheritdoc/>
        protected override IMarketOffer? Create(OfferCommon common, string path, List<ConfigProblem> problems)
        {
            if (equipment == null)
            {
                problems.Add(new ConfigProblem(path, "equipment is not set"));
                return null;
            }

            if (!IdFormat.IsValid(equipment.EquipmentId))
            {
                problems.Add(new ConfigProblem(path, $"equipment invalid id {equipment.EquipmentId}"));
                return null;
            }

            return new EquipmentOffer(common, new EquipmentId(equipment.EquipmentId));
        }

        /// <summary>Sets the granted tool; for tests and asset builders.</summary>
        internal void Configure(EquipmentConfig? tool)
        {
            equipment = tool;
        }
    }
}
