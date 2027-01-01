using System.Collections.Generic;
using System.Numerics;

namespace Golden.Core.Boss
{
    /// <summary>Phase 1: the run (docs/specs/27-final-boss.md rule 3.5).</summary>
    /// <param name="TimeLimitSeconds">The phase timer.</param>
    /// <param name="SpeedMetersPerSecond">Goldie's running speed.</param>
    /// <param name="RouteChangeSeconds">Seconds between route changes.</param>
    /// <param name="DropSeconds">The clumps fall over this many seconds from the phase's start.</param>
    /// <param name="ClumpCount">The number of clumps.</param>
    /// <param name="ClumpHair">Each clump's hair.</param>
    /// <param name="ClumpRadiusMeters">Each clump's radius.</param>
    /// <param name="Routes">Closed loops of floor points.</param>
    public sealed record BossRunDefinition(
        double TimeLimitSeconds, double SpeedMetersPerSecond, double RouteChangeSeconds, double DropSeconds,
        int ClumpCount, double ClumpHair, double ClumpRadiusMeters, IReadOnlyList<IReadOnlyList<Vector3>> Routes);
}
