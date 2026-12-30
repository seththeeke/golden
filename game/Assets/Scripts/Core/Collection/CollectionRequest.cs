using System.Numerics;
using Golden.Core.Ids;

namespace Golden.Core.Collection
{
    /// <summary>One collection request from the shell.</summary>
    public readonly struct CollectionRequest
    {
        /// <summary>Creates a request.</summary>
        public CollectionRequest(RequestKind kind, double deltaSeconds, ZoneId? targetZone, double hitDistanceMeters, Vector3 areaCenter)
        {
            Kind = kind;
            DeltaSeconds = deltaSeconds;
            TargetZone = targetZone;
            HitDistanceMeters = hitDistanceMeters;
            AreaCenter = areaCenter;
        }

        /// <summary><see cref="RequestKind.USE"/> for click tools, <see cref="RequestKind.HOLD_FRAME"/> for hold tools.</summary>
        public RequestKind Kind { get; }

        /// <summary>The frame's seconds for a hold frame.</summary>
        public double DeltaSeconds { get; }

        /// <summary>The zone under the crosshair, or null.</summary>
        public ZoneId? TargetZone { get; }

        /// <summary>The distance to the aimed point.</summary>
        public double HitDistanceMeters { get; }

        /// <summary>The center of an area tool's sphere.</summary>
        public Vector3 AreaCenter { get; }
    }
}
