using System.Collections.Generic;
using Golden.Core.Containers;
using Golden.Core.Definitions;
using Golden.Core.Equipment;
using Golden.Core.Ids;
using Golden.Core.State;
using Golden.Core.Stats;

namespace Golden.Core.Market
{
    /// <summary>What an offer may read and change when it attaches, checks, applies or describes itself.</summary>
    public sealed class MarketContext
    {
        private readonly GameState _state;

        internal MarketContext(GameDefinition definition, GameState state, Loadout loadout, ContainerSystem container, StatSheet stats)
        {
            Definition = definition;
            _state = state;
            Loadout = loadout;
            Container = container;
            Stats = stats;
        }

        /// <summary>What the session was built from.</summary>
        public GameDefinition Definition { get; }

        /// <summary>Owned and equipped tools.</summary>
        public Loadout Loadout { get; }

        /// <summary>The carried container.</summary>
        public ContainerSystem Container { get; }

        /// <summary>Effective stats.</summary>
        public StatSheet Stats { get; }

        /// <summary>The level of offer <paramref name="id"/>; throws <see cref="KeyNotFoundException"/> for an unknown offer.</summary>
        public int LevelOf(CatalogItemId id) =>
            _state.OfferLevels.TryGetValue(id, out var level) ? level : throw new KeyNotFoundException($"No offer with id {id}.");
    }
}
