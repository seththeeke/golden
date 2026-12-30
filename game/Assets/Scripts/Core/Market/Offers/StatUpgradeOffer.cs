using System.Collections.Generic;
using Golden.Core.Definitions;
using Golden.Core.Ids;
using Golden.Core.Stats;

namespace Golden.Core.Market.Offers
{
    /// <summary>Raises stats by a value per level, optionally only while one tool is equipped (docs/specs/08-pantry-and-upgrades.md rule 3.2.1).</summary>
    public sealed class StatUpgradeOffer : IMarketOffer
    {
        private const double PercentScale = 100;

        private readonly string _effectLabel;
        private readonly IReadOnlyList<StatModifier> _modifiers;

        /// <summary>Creates the offer.</summary>
        public StatUpgradeOffer(OfferCommon common, string effectLabel, IReadOnlyList<StatModifier> modifiers, EquipmentId? scope)
        {
            Common = common;
            _effectLabel = effectLabel;
            _modifiers = modifiers;
            Scope = scope;
        }

        /// <inheritdoc/>
        public OfferCommon Common { get; }

        /// <summary>The tool that must be equipped for the modifiers to count; null for every tool.</summary>
        public EquipmentId? Scope { get; }

        /// <summary>The label of the effect line.</summary>
        public string EffectLabel => _effectLabel;

        /// <summary>The stat changes per level.</summary>
        public IReadOnlyList<StatModifier> Modifiers => _modifiers;

        /// <inheritdoc/>
        public void Validate(GameDefinition definition, string path, List<ConfigProblem> problems)
        {
            if (_modifiers.Count == 0)
            {
                problems.Add(new ConfigProblem(path, "has no modifier"));
            }

            for (var i = 0; i < _modifiers.Count; i++)
            {
                var value = _modifiers[i].ValuePerLevel;
                if (double.IsNaN(value) || double.IsInfinity(value))
                {
                    problems.Add(new ConfigProblem(path, $"modifier {i} value must be finite"));
                }
            }

            if (string.IsNullOrWhiteSpace(_effectLabel))
            {
                problems.Add(new ConfigProblem(path, "effect label is empty"));
            }

            if (Scope != null && !definition.Equipment.Contains(Scope.Value))
            {
                problems.Add(new ConfigProblem(path, $"unknown scope {Scope.Value}"));
            }
        }

        /// <inheritdoc/>
        public void Attach(MarketContext context) => context.Stats.AddSource(new Source(this, context));

        /// <inheritdoc/>
        public OfferRefusal CanApply(MarketContext context) => OfferRefusal.NONE;

        /// <inheritdoc/>
        public void Apply(MarketContext context, int newLevel)
        {
        }

        /// <inheritdoc/>
        public OfferEffect Describe(MarketContext context)
        {
            var first = _modifiers[0];
            var level = context.LevelOf(Common.Id);
            var scale = first.Kind == ModifierKind.PERCENT ? first.ValuePerLevel * PercentScale : first.ValuePerLevel;
            var unit = first.Kind == ModifierKind.PERCENT ? EffectUnit.PERCENT : EffectUnit.FLAT;
            return new OfferEffect(unit, _effectLabel, level * scale, (level + 1) * scale);
        }

        private void Accumulate(MarketContext context, StatId stat, ref double percentSum, ref double flatSum)
        {
            if (Scope != null && context.Loadout.Equipped.Id != Scope.Value)
            {
                return;
            }

            var level = context.LevelOf(Common.Id);
            foreach (var modifier in _modifiers)
            {
                if (modifier.Stat != stat)
                {
                    continue;
                }

                if (modifier.Kind == ModifierKind.PERCENT)
                {
                    percentSum += modifier.ValuePerLevel * level;
                }
                else
                {
                    flatSum += modifier.ValuePerLevel * level;
                }
            }
        }

        private sealed class Source : IStatModifierSource
        {
            private readonly StatUpgradeOffer _offer;
            private readonly MarketContext _context;

            public Source(StatUpgradeOffer offer, MarketContext context)
            {
                _offer = offer;
                _context = context;
            }

            public void Accumulate(StatId stat, ref double percentSum, ref double flatSum) =>
                _offer.Accumulate(_context, stat, ref percentSum, ref flatSum);
        }
    }
}
