using System;
using System.Collections.Generic;
using System.Numerics;
using Golden.Core.Events;
using Golden.Core.Hair;
using Golden.Core.Ids;
using Golden.Core.State;

namespace Golden.Core.Boss
{
    /// <summary>The piles of boss hair, apart from the level's hair (docs/specs/27-final-boss.md rule 3.3). Boss hair never counts toward cleanliness.</summary>
    public sealed class BossHair
    {
        private readonly HairWorldDefinition _rules;
        private readonly GameState _state;
        private readonly IGameEvents _events;
        private readonly List<BossPile> _piles = new List<BossPile>();
        private int _nextNumber = 1;

        /// <summary>Creates an empty set of piles.</summary>
        public BossHair(HairWorldDefinition rules, GameState state, IGameEvents events)
        {
            _rules = rules;
            _state = state;
            _events = events;
        }

        /// <summary>Every pile, in the order they were added.</summary>
        public IReadOnlyList<BossPile> Piles => _piles;

        /// <summary>True when <paramref name="zone"/> is a boss pile that is still there.</summary>
        public bool Contains(ZoneId zone) => Find(zone) != null;

        /// <summary>The hair left in <paramref name="zone"/>; 0 for a pile that is gone.</summary>
        public double Remaining(ZoneId zone) => Find(zone)?.RemainingHair ?? 0;

        /// <summary>Removes <c>min(amount, remaining)</c> from the pile, adds it to <see cref="LifetimeStats.BossHairCollected"/> and returns it; a pile left below the clean epsilon is removed (rules 3.3.4 and 3.3.5). Returns 0 for a pile that is gone.</summary>
        public double Remove(ZoneId zone, double amount)
        {
            if (!(amount >= 0) || double.IsInfinity(amount))
            {
                throw new ArgumentOutOfRangeException(nameof(amount), amount, "must be finite and not negative");
            }

            var pile = Find(zone);
            if (pile == null)
            {
                return 0;
            }

            var removed = Math.Min(amount, pile.RemainingHair);
            if (!(removed > 0))
            {
                return 0;
            }

            pile.RemainingHair -= removed;
            var cleared = pile.RemainingHair < _rules.CleanEpsilonHair;
            if (cleared)
            {
                pile.RemainingHair = 0;
            }

            _state.Lifetime.BossHairCollected += removed;
            _events.Publish(new BossPileChanged(zone, pile.RemainingFraction));
            if (cleared)
            {
                RemovePile(pile);
            }

            return removed;
        }

        /// <summary>Clears <paramref name="results"/> and adds every pile with hair whose circle meets the query sphere, in ordinal id order.</summary>
        public void PilesIntersecting(Vector3 center, double radiusMeters, List<ZoneId> results)
        {
            results.Clear();
            foreach (var pile in _piles)
            {
                if (pile.RemainingHair > 0 && Vector3.Distance(center, pile.Center) <= radiusMeters + pile.RadiusMeters)
                {
                    results.Add(pile.Id);
                }
            }

            results.Sort((a, b) => a.CompareTo(b));
        }

        /// <summary>Adds a pile with the next id, <c>boss-&lt;n&gt;</c>, and publishes <see cref="BossPileAdded"/>.</summary>
        internal BossPile Add(BossPileKind kind, Vector3 center, double radiusMeters, double hair)
        {
            var pile = new BossPile(new ZoneId("boss-" + _nextNumber++), kind, center, radiusMeters, hair, _rules.BlockingThresholdFraction);
            _piles.Add(pile);
            _events.Publish(new BossPileAdded(pile.Id, kind, center, radiusMeters, hair));
            return pile;
        }

        /// <summary>Adds <paramref name="hair"/> to a pile that is still there and publishes <see cref="BossPileChanged"/>.</summary>
        internal void Grow(ZoneId zone, double hair)
        {
            var pile = Find(zone);
            if (pile != null && hair > 0)
            {
                pile.RemainingHair += hair;
                _events.Publish(new BossPileChanged(zone, pile.RemainingFraction));
            }
        }

        /// <summary>Removes a pile that is still there with <see cref="BossPileCleared"/>, whatever its hair.</summary>
        internal void Discard(ZoneId zone)
        {
            var pile = Find(zone);
            if (pile != null)
            {
                RemovePile(pile);
            }
        }

        /// <summary>Removes every pile and publishes <see cref="BossHairCleared"/> (rule 3.3.6).</summary>
        internal void ClearAll()
        {
            _piles.Clear();
            _events.Publish(new BossHairCleared());
        }

        private void RemovePile(BossPile pile)
        {
            _piles.Remove(pile);
            _events.Publish(new BossPileCleared(pile.Id));
        }

        private BossPile? Find(ZoneId zone)
        {
            foreach (var pile in _piles)
            {
                if (pile.Id == zone)
                {
                    return pile;
                }
            }

            return null;
        }
    }
}
