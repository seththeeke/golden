using System.Collections.Generic;
using System.Numerics;
using Golden.Core.Ids;

namespace Golden.Core.Collection
{
    /// <summary>One thrown black hole (docs/specs/16-equipment-tiers.md rule 3.3.7).</summary>
    public sealed class BlackHole
    {
        private readonly List<ZoneId> _touched = new List<ZoneId>();

        internal BlackHole(int id, Vector3 position)
        {
            Id = id;
            Position = position;
        }

        /// <summary>The body's id, unique in its session.</summary>
        public int Id { get; }

        /// <summary>Flying or active.</summary>
        public BlackHoleState State { get; internal set; }

        /// <summary>Where it is, in meters.</summary>
        public Vector3 Position { get; internal set; }

        /// <summary>Seconds since the throw.</summary>
        public double AgeSeconds { get; internal set; }

        /// <summary>Seconds of pulling left; 0 while flying.</summary>
        public double LifeRemainingSeconds { get; internal set; }

        /// <summary>The zones it pulled from on the last tick.</summary>
        public IReadOnlyList<ZoneId> TouchedZones => _touched;

        internal List<ZoneId> Touched => _touched;
    }
}
