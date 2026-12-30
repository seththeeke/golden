using System;
using UnityEngine;

namespace Golden.Config
{
    /// <summary>One prerequisite of an offer: another offer at a minimum level.</summary>
    [Serializable]
    public sealed class PrerequisiteEntry
    {
        [SerializeField] private MarketOfferConfig? offer;
        [SerializeField] private int minLevel = 1;

        /// <summary>An empty entry, for serialization.</summary>
        public PrerequisiteEntry()
        {
        }

        /// <summary>An entry with both fields.</summary>
        public PrerequisiteEntry(MarketOfferConfig? requiredOffer, int level)
        {
            offer = requiredOffer;
            minLevel = level;
        }

        /// <summary>The offer that must be bought first.</summary>
        public MarketOfferConfig? Offer => offer;

        /// <summary>The level that offer must have reached.</summary>
        public int MinLevel => minLevel;
    }
}
