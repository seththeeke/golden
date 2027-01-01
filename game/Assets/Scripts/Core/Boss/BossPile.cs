using System.Numerics;
using Golden.Core.Ids;

namespace Golden.Core.Boss
{
    /// <summary>One pile of boss hair (docs/specs/27-final-boss.md rule 3.3.1).</summary>
    public sealed class BossPile
    {
        private readonly double _blockingThresholdFraction;

        internal BossPile(ZoneId id, BossPileKind kind, Vector3 center, double radiusMeters, double hair, double blockingThresholdFraction)
        {
            Id = id;
            Kind = kind;
            Center = center;
            RadiusMeters = radiusMeters;
            InitialHair = hair;
            RemainingHair = hair;
            _blockingThresholdFraction = blockingThresholdFraction;
        }

        /// <summary>The pile's id, <c>boss-&lt;n&gt;</c>.</summary>
        public ZoneId Id { get; }

        /// <summary>What made the pile.</summary>
        public BossPileKind Kind { get; }

        /// <summary>Its center on the floor.</summary>
        public Vector3 Center { get; }

        /// <summary>Its radius.</summary>
        public double RadiusMeters { get; }

        /// <summary>The hair it started with.</summary>
        public double InitialHair { get; }

        /// <summary>The hair left; a hole's grows above <see cref="InitialHair"/>.</summary>
        public double RemainingHair { get; internal set; }

        /// <summary>Remaining over initial hair.</summary>
        public double RemainingFraction => RemainingHair / InitialHair;

        /// <summary>True for a mound whose remaining fraction is at or above the blocking threshold (rule 3.3.2).</summary>
        public bool IsBlocking => Kind == BossPileKind.MOUND && RemainingFraction >= _blockingThresholdFraction;
    }
}
