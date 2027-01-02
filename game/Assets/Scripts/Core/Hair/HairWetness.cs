using System;

namespace Golden.Core.Hair
{
    /// <summary>How wet a heap beside water is (docs/specs/30-room-hair.md rule 3.12.1): 1 where its edge meets the water, falling to 0 at a reach from it.</summary>
    public static class HairWetness
    {
        /// <summary>
        /// The wetness, 0 to 1, of a heap at (<paramref name="x"/>, <paramref name="z"/>) of <paramref name="radius"/> beside the water
        /// rectangle from (<paramref name="minX"/>, <paramref name="minZ"/>) to (<paramref name="maxX"/>, <paramref name="maxZ"/>):
        /// 1 less the distance from the heap's edge to the water over <paramref name="reach"/>, and 1 where the heap reaches the water.
        /// </summary>
        public static double Of(double x, double z, double radius, double minX, double maxX, double minZ, double maxZ, double reach)
        {
            if (reach <= 0)
            {
                throw new ArgumentOutOfRangeException(nameof(reach), reach, "the reach must be positive");
            }

            var dx = Math.Max(Math.Max(minX - x, 0), x - maxX);
            var dz = Math.Max(Math.Max(minZ - z, 0), z - maxZ);
            var edge = Math.Sqrt((dx * dx) + (dz * dz)) - radius;
            return Math.Clamp(1.0 - (edge / reach), 0.0, 1.0);
        }
    }
}
