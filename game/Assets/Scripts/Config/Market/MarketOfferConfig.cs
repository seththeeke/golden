using System;
using System.Collections.Generic;
using Golden.Core.Definitions;
using Golden.Core.Ids;
using Golden.Core.Market;
using UnityEngine;

namespace Golden.Config
{
    /// <summary>What every market offer asset shares (docs/specs/08-pantry-and-upgrades.md section 4.2). A subclass supplies the plug-in.</summary>
    public abstract class MarketOfferConfig : ScriptableObject
    {
        [SerializeField] private string offerId = "";
        [SerializeField] private string displayName = "";
        [SerializeField, TextArea] private string description = "";
        [SerializeField] private string category = "";
        [SerializeField] private int displayOrder;
        [SerializeField] private int[] costs = Array.Empty<int>();
        [SerializeField] private PrerequisiteEntry[] prerequisites = Array.Empty<PrerequisiteEntry>();
        [SerializeField] private bool devOnly;

        /// <summary>The offer's id string.</summary>
        public string OfferId => offerId;

        /// <summary>The cost of each level, in coins.</summary>
        public IReadOnlyList<int> Costs => costs;

        /// <summary>Offers that must reach a level first.</summary>
        public IReadOnlyList<PrerequisiteEntry> Prerequisites => prerequisites;

        /// <summary>True for an offer listed only while the development market is on (docs/specs/08-pantry-and-upgrades.md rule 3.4).</summary>
        public bool DevOnly => devOnly;

        /// <summary>Builds the shared values, then the plug-in; reports problems at <paramref name="path"/> and returns null when there is any.</summary>
        public IMarketOffer? ToOffer(string path, List<ConfigProblem> problems)
        {
            var before = problems.Count;
            if (!IdFormat.IsValid(offerId))
            {
                problems.Add(new ConfigProblem(path, $"invalid id {offerId}"));
            }

            var required = new List<Prerequisite>();
            for (var i = 0; i < prerequisites.Length; i++)
            {
                var entry = prerequisites[i];
                var other = entry?.Offer;
                if (entry == null || other == null)
                {
                    problems.Add(new ConfigProblem(path, $"prerequisites[{i}] is not set"));
                }
                else if (!IdFormat.IsValid(other.OfferId))
                {
                    problems.Add(new ConfigProblem(path, $"prerequisites[{i}] invalid id {other.OfferId}"));
                }
                else
                {
                    required.Add(new Prerequisite(new CatalogItemId(other.OfferId), entry.MinLevel));
                }
            }

            if (problems.Count > before)
            {
                return null;
            }

            var levels = new List<decimal>(costs.Length);
            foreach (var cost in costs)
            {
                levels.Add(cost);
            }

            var common = new OfferCommon(new CatalogItemId(offerId), displayName, description, category, displayOrder, levels, required, devOnly);
            return Create(common, path, problems);
        }

        /// <summary>The plug-in for <paramref name="common"/>; reports a missing or invalid referenced asset at <paramref name="path"/> and returns null.</summary>
        protected abstract IMarketOffer? Create(OfferCommon common, string path, List<ConfigProblem> problems);

        /// <summary>Sets the shared fields; for tests and asset builders.</summary>
        internal void ConfigureCommon(string id, string name, string text, string offerCategory, int order, int[] levelCosts, params PrerequisiteEntry[] required)
        {
            offerId = id;
            displayName = name;
            description = text;
            category = offerCategory;
            displayOrder = order;
            costs = levelCosts;
            prerequisites = required;
        }

        /// <summary>Marks the offer dev-only; for tests and asset builders.</summary>
        internal void ConfigureDevOnly(bool value)
        {
            devOnly = value;
        }
    }
}
