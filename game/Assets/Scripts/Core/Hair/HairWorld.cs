using System;
using System.Collections.Generic;
using System.Numerics;
using Golden.Core.Definitions;
using Golden.Core.Events;
using Golden.Core.Ids;
using Golden.Core.State;

namespace Golden.Core.Hair
{
    /// <summary>Hair as quantities in zones: removal, spatial queries, blocking and cleanliness (docs/specs/04-hair-world.md section 3).</summary>
    public sealed class HairWorld
    {
        private readonly GameDefinition _definition;
        private readonly GameState _state;
        private readonly IGameEvents _events;
        private readonly List<HairZoneDefinition> _ordered;
        private readonly Dictionary<RoomId, int> _roomPercent = new Dictionary<RoomId, int>();
        private readonly List<bool> _blockingBefore = new List<bool>();
        private int _overallPercent;

        /// <summary>Creates the world over the state's zones.</summary>
        public HairWorld(GameDefinition definition, GameState state, IGameEvents events)
        {
            _definition = definition;
            _state = state;
            _events = events;
            _ordered = new List<HairZoneDefinition>(definition.Level.Zones.Items);
            _ordered.Sort((a, b) => a.Id.CompareTo(b.Id));
            foreach (var room in definition.Level.Rooms.Items)
            {
                _roomPercent[room.Id] = Percent(RoomCleanliness(room.Id));
            }

            _overallPercent = Percent(OverallCleanliness);
        }

        /// <summary>The level's cleanliness: 1 minus remaining over initial across every zone; 1 with no zones.</summary>
        public double OverallCleanliness
        {
            get
            {
                var remaining = 0.0;
                var initial = 0.0;
                foreach (var zone in _ordered)
                {
                    remaining += _state.Zones[zone.Id].RemainingHair;
                    initial += zone.InitialHair;
                }

                return initial > 0 ? 1 - (remaining / initial) : 1;
            }
        }

        /// <summary>Hair left in <paramref name="zone"/>; throws <see cref="KeyNotFoundException"/> for an unknown zone.</summary>
        public double Remaining(ZoneId zone) => StateOf(zone).RemainingHair;

        /// <summary>Remaining over initial hair.</summary>
        public double RemainingFraction(ZoneId zone) => Remaining(zone) / _definition.Level.Zones[zone].InitialHair;

        /// <summary>Removes <c>min(amount, remaining)</c> and returns it (rule 3.2.1).</summary>
        public double Remove(ZoneId zone, double amount)
        {
            if (!(amount >= 0) || double.IsInfinity(amount))
            {
                throw new ArgumentOutOfRangeException(nameof(amount), amount, "must be finite and not negative");
            }

            var definition = _definition.Level.Zones[zone];
            var state = StateOf(zone);
            var removed = Math.Min(amount, state.RemainingHair);
            if (!(removed > 0))
            {
                return 0;
            }

            var wasBlocking = IsBlocking(zone);
            state.RemainingHair -= removed;
            var cleaned = state.RemainingHair < _definition.HairWorld.CleanEpsilonHair;
            if (cleaned)
            {
                state.RemainingHair = 0;
            }

            _events.Publish(new HairCollected(zone, removed, state.RemainingHair / definition.InitialHair));
            if (cleaned)
            {
                _events.Publish(new ZoneCleaned(zone, definition.RoomId));
            }

            if (wasBlocking && !IsBlocking(zone))
            {
                _events.Publish(new ZoneUnblocked(zone));
            }

            PublishCleanliness();
            return removed;
        }

        /// <summary>Clears <paramref name="results"/> and adds every zone with hair whose sphere meets the query sphere, in id order.</summary>
        public void ZonesIntersecting(Vector3 center, double radiusMeters, List<ZoneId> results)
        {
            results.Clear();
            for (var i = 0; i < _ordered.Count; i++)
            {
                var zone = _ordered[i];
                if (_state.Zones[zone.Id].RemainingHair > 0 && Vector3.Distance(center, zone.Center) <= radiusMeters + zone.RadiusMeters)
                {
                    results.Add(zone.Id);
                }
            }
        }

        /// <summary>True while the zone's remaining fraction is at or above the blocking threshold; always false for a <c>DRAPE</c> zone (docs/specs/14-furniture.md rule 3.2.1).</summary>
        public bool IsBlocking(ZoneId zone)
        {
            var fraction = RemainingFraction(zone);
            return _definition.Level.Zones[zone].Shape != HairZoneShape.DRAPE && fraction >= _definition.HairWorld.BlockingThresholdFraction;
        }

        /// <summary>1 minus the remaining fraction.</summary>
        public double ZoneCleanliness(ZoneId zone) => 1 - RemainingFraction(zone);

        /// <summary>1 minus remaining over initial across the room's zones; 1 for a room with no zones.</summary>
        public double RoomCleanliness(RoomId room)
        {
            var remaining = 0.0;
            var initial = 0.0;
            foreach (var zone in _ordered)
            {
                if (zone.RoomId == room)
                {
                    remaining += _state.Zones[zone.Id].RemainingHair;
                    initial += zone.InitialHair;
                }
            }

            return initial > 0 ? 1 - (remaining / initial) : 1;
        }

        /// <summary>Refills every zone and publishes the refill, blocking and cleanliness events (rule 3.5.1).</summary>
        public void DevRefillAll()
        {
            _blockingBefore.Clear();
            foreach (var zone in _ordered)
            {
                _blockingBefore.Add(IsBlocking(zone.Id));
                _state.Zones[zone.Id].RemainingHair = zone.InitialHair;
            }

            _events.Publish(new ZonesRefilled());
            for (var i = 0; i < _ordered.Count; i++)
            {
                if (!_blockingBefore[i] && IsBlocking(_ordered[i].Id))
                {
                    _events.Publish(new ZoneBlocked(_ordered[i].Id));
                }
            }

            PublishCleanliness();
        }

        /// <summary>Removes all of the zone's remaining hair.</summary>
        public void DevClear(ZoneId zone) => Remove(zone, Remaining(zone));

        private static int Percent(double cleanliness) => (int)Math.Floor(cleanliness * 100);

        private ZoneState StateOf(ZoneId zone) =>
            _state.Zones.TryGetValue(zone, out var state) ? state : throw new KeyNotFoundException($"No zone with id {zone}.");

        private void PublishCleanliness()
        {
            foreach (var room in _definition.Level.Rooms.Items)
            {
                var cleanliness = RoomCleanliness(room.Id);
                var percent = Percent(cleanliness);
                if (_roomPercent[room.Id] != percent)
                {
                    _roomPercent[room.Id] = percent;
                    _events.Publish(new RoomCleanlinessChanged(room.Id, cleanliness));
                }
            }

            var overall = OverallCleanliness;
            var overallPercent = Percent(overall);
            if (overallPercent != _overallPercent)
            {
                _overallPercent = overallPercent;
                _events.Publish(new OverallCleanlinessChanged(overall));
            }
        }
    }
}
