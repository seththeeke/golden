using System.Collections.Generic;

namespace Golden.Core.Hair
{
    /// <summary>How a room's floor is filled with hair (docs/specs/23-house-graybox.md rule 3.21.2): a base fill raised to full by an ocean, thinned toward tapers, kept off lanes, and the named gate heaps.</summary>
    /// <param name="IdPrefix">The prefix of every generated heap's zone id; a two-digit number follows.</param>
    /// <param name="MinX">The room interior's west edge.</param>
    /// <param name="MaxX">The room interior's east edge.</param>
    /// <param name="MinZ">The room interior's south edge.</param>
    /// <param name="MaxZ">The room interior's north edge.</param>
    /// <param name="Spacing">The distance between heap sites, in meters.</param>
    /// <param name="Seed">The seed of the sites' jitter and choice.</param>
    /// <param name="HairPerSquareMeter">The density of a heap of depth 1.</param>
    /// <param name="BaseFill">The fill, 0 to 1, away from the ocean and tapers.</param>
    /// <param name="Shore">The ocean's edge, or null for none.</param>
    /// <param name="Deepening">The part whose generated heaps hold more hair, or null for none.</param>
    /// <param name="Tapers">The places the hair thins toward.</param>
    /// <param name="Lanes">The walkways the generated heaps keep clear.</param>
    /// <param name="Gates">The named heaps placed as given.</param>
    public sealed record HairLayoutPlan(
        string IdPrefix,
        double MinX,
        double MaxX,
        double MinZ,
        double MaxZ,
        double Spacing,
        long Seed,
        double HairPerSquareMeter,
        double BaseFill,
        HairShore? Shore,
        HairDeepening? Deepening,
        IReadOnlyList<HairTaper> Tapers,
        IReadOnlyList<HairLane> Lanes,
        IReadOnlyList<HairGate> Gates);
}
