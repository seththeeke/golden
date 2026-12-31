using System;
using Golden.Core.Market.Offers;
using Golden.Core.Stats;
using UnityEngine;

namespace Golden.Config
{
    /// <summary>One stat change of a stat upgrade asset, per level.</summary>
    [Serializable]
    public sealed class StatModifierEntry
    {
        [SerializeField] private StatId stat;
        [SerializeField] private ModifierKind kind;
        [SerializeField] private float valuePerLevel;

        /// <summary>An empty entry, for serialization.</summary>
        public StatModifierEntry()
        {
        }

        /// <summary>An entry with every field.</summary>
        public StatModifierEntry(StatId statId, ModifierKind modifierKind, float value)
        {
            stat = statId;
            kind = modifierKind;
            valuePerLevel = value;
        }

        /// <summary>The stat changed.</summary>
        public StatId Stat => stat;

        /// <summary>Whether the value is a percent fraction or a flat amount.</summary>
        public ModifierKind Kind => kind;

        /// <summary>The amount added per level.</summary>
        public float ValuePerLevel => valuePerLevel;
    }
}
