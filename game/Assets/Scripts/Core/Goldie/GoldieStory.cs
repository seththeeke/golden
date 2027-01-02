using System;
using System.Collections.Generic;
using Golden.Core.Definitions;
using Golden.Core.Events;
using Golden.Core.Hair;
using Golden.Core.Ids;

namespace Golden.Core.Goldie
{
    /// <summary>
    /// Where Goldie is seen around the house before her boss fight, and her mood (docs/specs/20-goldie-store.md). Deterministic: the room
    /// the player stands in picks her spot, and the house's cleanliness picks her mood. She takes a room's spot the moment the player
    /// enters it and stays at her last spot in a room without one; a session begins at the start spot and her spot is never saved. Once
    /// the house reaches the boss gate's cleanliness she leaves for her barn and is seen nowhere in the house.
    /// </summary>
    public sealed class GoldieStory
    {
        /// <summary>Below this cleanliness she is <see cref="GoldieMood.PLAYFUL"/>.</summary>
        public const double CuriousAt = 0.3;

        /// <summary>At and above this cleanliness she is <see cref="GoldieMood.IMPATIENT"/>.</summary>
        public const double ImpatientAt = 0.6;

        private readonly GameDefinition _definition;
        private readonly HairWorld _hair;
        private readonly IGameEvents _events;
        private readonly List<GoldieSpotDefinition> _spots = new List<GoldieSpotDefinition>();
        private GoldieSpotDefinition? _current;
        private bool _gone;

        public GoldieStory(GameDefinition definition, HairWorld hair, IGameEvents events)
        {
            _definition = definition;
            _hair = hair;
            _events = events;
        }

        /// <summary>Every spot of the level, in the order given.</summary>
        public IReadOnlyList<GoldieSpotDefinition> Spots => _spots;

        /// <summary>The spot she is at, or null while she is seen nowhere.</summary>
        public GoldieSpotDefinition? Current => _gone ? null : _current;

        /// <summary>Her mood at the house's cleanliness now.</summary>
        public GoldieMood Mood => MoodAt(_hair.OverallCleanliness);

        /// <summary>The mood at <paramref name="cleanliness"/>, 0 to 1.</summary>
        public static GoldieMood MoodAt(double cleanliness) =>
            cleanliness < CuriousAt ? GoldieMood.PLAYFUL : cleanliness < ImpatientAt ? GoldieMood.CURIOUS : GoldieMood.IMPATIENT;

        /// <summary>Sets the level's spots, authored in its scene, and puts her at the start spot (or the first).</summary>
        public void SetSpots(IEnumerable<GoldieSpotDefinition> spots)
        {
            if (spots == null)
            {
                throw new ArgumentNullException(nameof(spots));
            }

            _spots.Clear();
            var ids = new HashSet<string>();
            foreach (var spot in spots)
            {
                if (!ids.Add(spot.Id))
                {
                    throw new ArgumentException($"Goldie has two spots {spot.Id}", nameof(spots));
                }

                _spots.Add(spot);
            }

            _current = _spots.Find(s => s.Start) ?? (_spots.Count > 0 ? _spots[0] : null);
            _gone = false;
            Refresh();
            _events.Publish(new GoldieSpotChanged(Current?.Id ?? string.Empty));
        }

        /// <summary>The player stands in <paramref name="room"/>, or in no room (null): she takes that room's spot if it has one.</summary>
        public void EnterRoom(RoomId? room)
        {
            var was = Current;
            if (room != null)
            {
                var spot = _spots.Find(s => s.Room == room.Value);
                if (spot != null)
                {
                    _current = spot;
                }
            }

            Refresh();
            if (!ReferenceEquals(was, Current))
            {
                _events.Publish(new GoldieSpotChanged(Current?.Id ?? string.Empty));
            }
        }

        /// <summary>Once the house is clean enough to open her door, she waits in her barn (docs/specs/27-final-boss.md rule 3.1.4).</summary>
        private void Refresh()
        {
            // A level with no hair (the hair switch off) has nothing to clean, and she stays.
            var boss = _definition.Level.Boss;
            _gone = boss != null && _definition.Level.Zones.Count > 0 && _hair.OverallCleanliness >= boss.RequiredCleanliness;
        }
    }
}
