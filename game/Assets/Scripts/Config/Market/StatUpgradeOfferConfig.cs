using System;
using System.Collections.Generic;
using Golden.Core.Definitions;
using Golden.Core.Ids;
using Golden.Core.Market;
using Golden.Core.Market.Offers;
using UnityEngine;

namespace Golden.Config
{
    /// <summary>A stat upgrade offer (docs/specs/08-pantry-and-upgrades.md section 4.4).</summary>
    [CreateAssetMenu(menuName = "Golden/Market/Stat Upgrade")]
    public sealed class StatUpgradeOfferConfig : MarketOfferConfig
    {
        [SerializeField] private string effectLabel = "";
        [SerializeField] private StatModifierEntry[] modifiers = Array.Empty<StatModifierEntry>();
        [SerializeField] private EquipmentConfig? scope;

        /// <inheritdoc/>
        protected override IMarketOffer? Create(OfferCommon common, string path, List<ConfigProblem> problems)
        {
            var before = problems.Count;
            var converted = new List<StatModifier>(modifiers.Length);
            for (var i = 0; i < modifiers.Length; i++)
            {
                var entry = modifiers[i];
                if (entry == null)
                {
                    problems.Add(new ConfigProblem(path, $"modifiers[{i}] is not set"));
                }
                else
                {
                    converted.Add(new StatModifier(entry.Stat, entry.Kind, Exact.Of(entry.ValuePerLevel)));
                }
            }

            EquipmentId? tool = null;
            if (scope != null)
            {
                if (IdFormat.IsValid(scope.EquipmentId))
                {
                    tool = new EquipmentId(scope.EquipmentId);
                }
                else
                {
                    problems.Add(new ConfigProblem(path, $"scope invalid id {scope.EquipmentId}"));
                }
            }

            return problems.Count > before ? null : new StatUpgradeOffer(common, effectLabel, converted, tool);
        }

        /// <summary>Sets the plug-in fields; for tests and asset builders.</summary>
        internal void Configure(string label, EquipmentConfig? scopeTool, params StatModifierEntry[] entries)
        {
            effectLabel = label;
            scope = scopeTool;
            modifiers = entries;
        }
    }
}
