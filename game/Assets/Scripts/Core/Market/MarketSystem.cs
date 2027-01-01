using System.Collections.Generic;
using Golden.Core.Containers;
using Golden.Core.Definitions;
using Golden.Core.Economy;
using Golden.Core.Equipment;
using Golden.Core.Events;
using Golden.Core.Ids;
using Golden.Core.State;
using Golden.Core.Stats;

namespace Golden.Core.Market
{
    /// <summary>Offer levels, prices, prerequisites and purchases (docs/specs/08-pantry-and-upgrades.md rule 3.1), and the development market (rule 3.4). Reads offers only through <see cref="IMarketOffer"/>.</summary>
    public sealed class MarketSystem
    {
        private readonly Catalog<CatalogItemId, IMarketOffer> _offers;
        private readonly GameState _state;
        private readonly EconomySystem _economy;
        private readonly IGameEvents _events;
        private readonly List<IMarketOffer> _ordered;
        private readonly decimal _devPriceCoins;

        /// <summary>Creates the market, then calls every offer's <see cref="IMarketOffer.Attach"/> once, in display order.</summary>
        public MarketSystem(
            GameDefinition definition, GameState state, EconomySystem economy,
            Loadout loadout, ContainerSystem container, StatSheet stats, IGameEvents events)
        {
            _offers = definition.Market;
            _state = state;
            _economy = economy;
            _events = events;
            _devPriceCoins = definition.DevMarketPriceCoins;
            Context = new MarketContext(definition, state, loadout, container, stats);
            _ordered = new List<IMarketOffer>(_offers.Items);
            _ordered.Sort(CompareDisplayOrder);
            foreach (var offer in _ordered)
            {
                offer.Attach(Context);
            }
        }

        /// <summary>What offers read and change.</summary>
        public MarketContext Context { get; }

        /// <summary>The development market (rule 3.4): when true, dev-only offers are listed at their own costs and every other level costs <see cref="GameDefinition.DevMarketPriceCoins"/>; when false, dev-only offers are absent. Off for a new market; the shell sets it before binding.</summary>
        public bool DevMarketEnabled { get; set; }

        /// <summary>The level of offer <paramref name="id"/>; throws <see cref="KeyNotFoundException"/> for an unknown or absent offer.</summary>
        public int Level(CatalogItemId id)
        {
            _ = Find(id);
            return Context.LevelOf(id);
        }

        /// <summary>Buys the next level of offer <paramref name="id"/> (rules 3.1.3 and 3.1.4); throws <see cref="KeyNotFoundException"/> for an unknown or absent offer.</summary>
        public PurchaseResult Purchase(CatalogItemId id)
        {
            var offer = Find(id);
            var level = Context.LevelOf(id);
            if (level >= offer.Common.CostsCoins.Count)
            {
                return Reject(id, new PurchaseResult(PurchaseOutcome.MAX_LEVEL, 0, OfferRefusal.NONE, null, 0));
            }

            var cost = CostAt(offer, level);
            var refusal = offer.CanApply(Context);
            if (refusal != OfferRefusal.NONE)
            {
                return Reject(id, new PurchaseResult(PurchaseOutcome.NOT_APPLICABLE, cost, refusal, null, 0));
            }

            var missing = MissingPrerequisite(offer);
            if (missing != null)
            {
                return Reject(id, new PurchaseResult(PurchaseOutcome.PREREQUISITE_MISSING, cost, OfferRefusal.NONE, missing, 0));
            }

            if (!_economy.TrySpend(cost))
            {
                return Reject(id, new PurchaseResult(PurchaseOutcome.INSUFFICIENT_FUNDS, cost, OfferRefusal.NONE, null, cost - _economy.BalanceCoins));
            }

            Raise(offer, level + 1, cost);
            return new PurchaseResult(PurchaseOutcome.PURCHASED, cost, OfferRefusal.NONE, null, 0);
        }

        /// <summary>Raises offer <paramref name="id"/> a level without spending, when it is below its maximum; publishes <see cref="ItemPurchased"/> with cost 0.</summary>
        public void DevGrantFree(CatalogItemId id)
        {
            var offer = Find(id);
            var level = Context.LevelOf(id);
            if (level < offer.Common.CostsCoins.Count)
            {
                Raise(offer, level + 1, 0);
            }
        }

        /// <summary>Everything the pantry shows about offer <paramref name="id"/> (rule 3.1.5); throws <see cref="KeyNotFoundException"/> for an unknown or absent offer.</summary>
        public OfferDescription Describe(CatalogItemId id) => Describe(Find(id));

        /// <summary>Every present offer, in ascending display order, then by id.</summary>
        public IReadOnlyList<OfferDescription> DescribeAll()
        {
            var result = new List<OfferDescription>(_ordered.Count);
            foreach (var offer in _ordered)
            {
                if (IsPresent(offer))
                {
                    result.Add(Describe(offer));
                }
            }

            return result;
        }

        /// <summary>Each distinct category once, in the order its first offer appears in <see cref="DescribeAll"/>.</summary>
        public IReadOnlyList<string> Categories()
        {
            var result = new List<string>();
            foreach (var offer in _ordered)
            {
                if (IsPresent(offer) && !result.Contains(offer.Common.Category))
                {
                    result.Add(offer.Common.Category);
                }
            }

            return result;
        }

        private static int CompareDisplayOrder(IMarketOffer a, IMarketOffer b)
        {
            var order = a.Common.DisplayOrder.CompareTo(b.Common.DisplayOrder);
            return order != 0 ? order : a.Common.Id.CompareTo(b.Common.Id);
        }

        private OfferDescription Describe(IMarketOffer offer)
        {
            var common = offer.Common;
            var level = Context.LevelOf(common.Id);
            var max = common.CostsCoins.Count;
            decimal? next = null;
            CatalogItemId? lockedBy = null;
            var refusal = OfferRefusal.NONE;
            OfferStatus status;
            if (level >= max)
            {
                status = OfferStatus.MAXED;
            }
            else
            {
                next = CostAt(offer, level);
                refusal = offer.CanApply(Context);
                lockedBy = MissingPrerequisite(offer);
                if (refusal != OfferRefusal.NONE)
                {
                    status = OfferStatus.UNAVAILABLE;
                }
                else if (lockedBy != null)
                {
                    status = OfferStatus.LOCKED;
                }
                else if (_economy.BalanceCoins < next.Value)
                {
                    status = OfferStatus.TOO_EXPENSIVE;
                }
                else
                {
                    status = OfferStatus.AVAILABLE;
                }
            }

            return new OfferDescription(
                common.Id, common.DisplayName, common.Description, common.Category,
                level, max, next, status, lockedBy, refusal, offer.Describe(Context));
        }

        /// <summary>Every present offer laid out in columns (docs/specs/29-pantry-menu.md section 3.1).</summary>
        public IReadOnlyList<MarketColumn> Columns()
        {
            var columns = new List<MarketColumn>();
            var descriptions = DescribeAll();
            foreach (var category in Categories())
            {
                var groups = new List<List<IMarketOffer>>();
                var columnOf = new Dictionary<CatalogItemId, List<IMarketOffer>>();
                var devOnly = new List<IMarketOffer>();
                foreach (var offer in _ordered)
                {
                    if (!IsPresent(offer) || offer.Common.Category != category)
                    {
                        continue;
                    }

                    if (offer.Common.DevOnly)
                    {
                        devOnly.Add(offer);
                        continue;
                    }

                    List<IMarketOffer>? group = null;
                    foreach (var prerequisite in offer.Common.Prerequisites)
                    {
                        if (columnOf.TryGetValue(prerequisite.OfferId, out group))
                        {
                            break;
                        }
                    }

                    if (group == null)
                    {
                        group = new List<IMarketOffer>();
                        groups.Add(group);
                    }

                    group.Add(offer);
                    columnOf[offer.Common.Id] = group;
                }

                if (groups.Count == 0)
                {
                    groups.Add(new List<IMarketOffer>());
                }

                groups[0].InsertRange(0, devOnly);
                foreach (var group in groups)
                {
                    columns.Add(new MarketColumn(category, ColumnTitle(category, groups.Count, group), CellsOf(group, descriptions)));
                }
            }

            return columns;
        }

        private static string ColumnTitle(string category, int columnCount, List<IMarketOffer> group)
        {
            if (columnCount > 1)
            {
                foreach (var offer in group)
                {
                    if (!offer.Common.DevOnly)
                    {
                        return offer.Common.DisplayName;
                    }
                }
            }

            return category;
        }

        private static IReadOnlyList<MarketCell> CellsOf(List<IMarketOffer> group, IReadOnlyList<OfferDescription> descriptions)
        {
            var cells = new List<MarketCell>();
            foreach (var offer in group)
            {
                OfferDescription? description = null;
                foreach (var candidate in descriptions)
                {
                    if (candidate.Id == offer.Common.Id)
                    {
                        description = candidate;
                        break;
                    }
                }

                for (var level = 1; level <= offer.Common.CostsCoins.Count; level++)
                {
                    cells.Add(new MarketCell(offer.Common.Id, level, StateOf(description!, level)));
                }
            }

            return cells;
        }

        private static MarketCellState StateOf(OfferDescription description, int level)
        {
            if (level <= description.Level)
            {
                return MarketCellState.OWNED;
            }

            var buyable = description.Status == OfferStatus.AVAILABLE || description.Status == OfferStatus.TOO_EXPENSIVE;
            return level == description.Level + 1 && buyable ? MarketCellState.NEXT : MarketCellState.LOCKED;
        }

        /// <summary>A dev-only offer is present only while the development market is on (rule 3.4.2).</summary>
        private bool IsPresent(IMarketOffer offer) => DevMarketEnabled || !offer.Common.DevOnly;

        private IMarketOffer Find(CatalogItemId id)
        {
            var offer = _offers[id];
            return IsPresent(offer) ? offer : throw new KeyNotFoundException($"No offer with id {id}.");
        }

        /// <summary>The cost of the level after <paramref name="level"/>: the development price for an offer that is not dev-only while the development market is on (rule 3.4.3), the offer's own cost otherwise.</summary>
        private decimal CostAt(IMarketOffer offer, int level) =>
            DevMarketEnabled && !offer.Common.DevOnly ? _devPriceCoins : offer.Common.CostsCoins[level];

        private CatalogItemId? MissingPrerequisite(IMarketOffer offer)
        {
            foreach (var prerequisite in offer.Common.Prerequisites)
            {
                if (Context.LevelOf(prerequisite.OfferId) < prerequisite.MinLevel)
                {
                    return prerequisite.OfferId;
                }
            }

            return null;
        }

        private void Raise(IMarketOffer offer, int newLevel, decimal cost)
        {
            var id = offer.Common.Id;
            _state.MutableOfferLevels[id] = newLevel;
            offer.Apply(Context, newLevel);
            _events.Publish(new ItemPurchased(id, newLevel, cost, _economy.BalanceCoins));
        }

        private PurchaseResult Reject(CatalogItemId id, PurchaseResult result)
        {
            _events.Publish(new PurchaseRejected(id, result.Outcome));
            return result;
        }
    }
}
