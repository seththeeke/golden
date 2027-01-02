using System;
using System.Collections.Generic;
using Golden.Core.Definitions;
using Golden.Core.Economy;
using Golden.Core.Events;
using Golden.Core.Ids;
using Golden.Core.Services;
using Golden.Core.State;

namespace Golden.Core.Finds
{
    /// <summary>Rolls finds from the level hair tools collect, gives each new game its first coin, and pays out finds the player picks up (docs/specs/32-hair-finds.md rules 3.1 to 3.3).</summary>
    public sealed class FindSystem
    {
        private readonly FindsDefinition _finds;
        private readonly LevelDefinition _level;
        private readonly GameState _state;
        private readonly EconomySystem _economy;
        private readonly IRandom _random;
        private readonly IGameEvents _events;
        private readonly Func<bool> _isPaused;

        /// <summary>Creates the system over <paramref name="state"/>'s finds.</summary>
        public FindSystem(GameDefinition definition, GameState state, EconomySystem economy, IRandom random, IGameEvents events, Func<bool> isPaused)
        {
            _finds = definition.Finds;
            _level = definition.Level;
            _state = state;
            _economy = economy;
            _random = random;
            _events = events;
            _isPaused = isPaused;
        }

        /// <summary>The finds waiting to be picked up, oldest first.</summary>
        public IReadOnlyList<Find> Pending => _state.Finds.Pending;

        /// <summary>Counts <paramref name="hair"/> a tool took from level zone <paramref name="zone"/> toward the first coin and the rolls (rules 3.1.2 to 3.2.2); an amount that is not a positive finite number does nothing.</summary>
        public void Progress(ZoneId zone, double hair)
        {
            if (!(hair > 0) || double.IsInfinity(hair))
            {
                return;
            }

            var finds = _state.Finds;
            if (!finds.FirstCoinGiven)
            {
                finds.FirstCoinProgressHair += hair;
                if (finds.FirstCoinProgressHair >= _finds.FirstCoinHair)
                {
                    finds.FirstCoinGiven = true;
                    Spawn(FindKind.COIN, zone);
                }
            }

            finds.ProgressHair += hair;
            while (finds.ProgressHair >= _finds.HairPerRoll)
            {
                finds.ProgressHair -= _finds.HairPerRoll;
                var roll = _random.NextDouble();
                if (roll < _finds.BundleChance)
                {
                    Spawn(FindKind.BUNDLE, zone);
                }
                else if (roll < _finds.BundleChance + _finds.CoinChance)
                {
                    Spawn(FindKind.COIN, zone);
                }
            }
        }

        /// <summary>Sets where a pending find rests (rule 3.3.3); an id that is not pending does nothing.</summary>
        public void Land(int id, System.Numerics.Vector3 position)
        {
            var find = PendingFind(id);
            if (find != null)
            {
                find.Position = position;
            }
        }

        /// <summary>Picks up a pending find and adds its value to the balance (rule 3.3.4); false for an id that is not pending or while paused.</summary>
        public bool Collect(int id)
        {
            if (_isPaused())
            {
                return false;
            }

            var find = PendingFind(id);
            if (find == null)
            {
                return false;
            }

            _state.Finds.MutablePending.Remove(find);
            _economy.AddFound(find.Value);
            var lifetime = _state.Lifetime;
            lifetime.CoinsFound += find.Value;
            lifetime.FindsCollected++;
            var balance = _economy.BalanceCoins;
            _events.Publish(new FindCollected(find.Id, find.Kind, find.Value, balance));
            _events.Publish(new BalanceChanged(balance));
            return true;
        }

        /// <summary>Spawns a find of <paramref name="kind"/> at <paramref name="zone"/> for the developer panel; throws <see cref="KeyNotFoundException"/> for a zone not in the level.</summary>
        public Find DevSpawn(FindKind kind, ZoneId zone)
        {
            if (!_level.Zones.Contains(zone))
            {
                throw new KeyNotFoundException($"No zone with id {zone}.");
            }

            return Spawn(kind, zone);
        }

        private Find Spawn(FindKind kind, ZoneId zone)
        {
            var finds = _state.Finds;
            var center = _level.Zones.TryGet(zone, out var definition) ? definition.Center : System.Numerics.Vector3.Zero;
            var find = new Find(finds.NextId, kind, kind == FindKind.BUNDLE ? _finds.BundleValue : _finds.CoinValue, zone, center);
            finds.NextId++;
            finds.MutablePending.Add(find);
            _events.Publish(new FindSpawned(find));
            return find;
        }

        private Find? PendingFind(int id)
        {
            foreach (var find in _state.Finds.MutablePending)
            {
                if (find.Id == id)
                {
                    return find;
                }
            }

            return null;
        }
    }
}
