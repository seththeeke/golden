using System;
using System.Collections.Generic;
using System.Globalization;
using Golden.Core.Services;

namespace Golden.Core.Hair
{
    /// <summary>
    /// Fills a room's floor with overlapping heaps from a <see cref="HairLayoutPlan"/> (docs/specs/23-house-graybox.md rule 3.21.2): the same plan always gives the same piles.
    /// Sites stand on a staggered grid, jittered; a site holds a heap with a chance that grows with the fill there, its radius and depth growing with the fill,
    /// so full fill reads as one sea of hair and low fill as scattered heaps.
    /// </summary>
    public static class HairLayout
    {
        /// <summary>How far a site moves from its grid point, as a fraction of the spacing, in all.</summary>
        public const double Jitter = 0.6;

        /// <summary>Below this fill a site holds no heap.</summary>
        public const double MinFill = 0.12;

        /// <summary>A site holds a heap with chance fill times this, at most 1.</summary>
        public const double PresenceGain = 1.5;

        /// <summary>A heap's radius at no fill, as a fraction of the spacing.</summary>
        public const double RadiusAtEmpty = 0.3;

        /// <summary>What full fill adds to a heap's radius, as a fraction of the spacing: at full fill neighbors overlap into one sea.</summary>
        public const double RadiusPerFill = 0.75;

        /// <summary>A heap's depth at no fill: a heap's height follows its hair, so the wide heaps of full fill are shallower and stand no taller than their neighbors.</summary>
        public const double DepthAtEmpty = 0.9;

        /// <summary>What full fill takes from a heap's depth.</summary>
        public const double DepthPerFill = 0.35;

        /// <summary>How far past the nearest wall a heap may reach, in meters; its body sinks there.</summary>
        public const double WallReach = 0.2;

        /// <summary>A heap smaller than this after lanes and walls is dropped, in meters.</summary>
        public const double MinRadius = 0.6;

        /// <summary>A generated heap's center stays out of this fraction of each gate's radius.</summary>
        public const double GateKeepOut = 0.7;

        /// <summary>The fill at (<paramref name="x"/>, <paramref name="z"/>), 0 to 1: the base raised by the shore, then scaled by every taper.</summary>
        public static double Fill(HairLayoutPlan plan, double x, double z)
        {
            var fill = plan.BaseFill;
            if (plan.Shore is { } shore)
            {
                var along = (x * shore.DirX) + (z * shore.DirZ);
                var across = (z * shore.DirX) - (x * shore.DirZ);
                var waved = along + (shore.Wave * Math.Sin(across * 2.0 * Math.PI / shore.WaveLength));
                fill += (1.0 - fill) * SmoothStep(shore.From, shore.To, waved);
            }

            foreach (var taper in plan.Tapers)
            {
                var distance = Distance(x, z, taper.X, taper.Z);
                fill *= taper.Scale + ((1.0 - taper.Scale) * SmoothStep(taper.Inner, taper.Outer, distance));
            }

            return fill;
        }

        /// <summary>The multiple of a generated heap's depth at (<paramref name="x"/>, <paramref name="z"/>): 1 where the plan has no deepening.</summary>
        public static double DepthScale(HairLayoutPlan plan, double x, double z)
        {
            if (plan.Deepening is not { } deepening)
            {
                return 1.0;
            }

            var along = (x * deepening.DirX) + (z * deepening.DirZ);
            return 1.0 + ((deepening.Scale - 1.0) * SmoothStep(deepening.From, deepening.To, along));
        }

        /// <summary>The distance from (<paramref name="x"/>, <paramref name="z"/>) to <paramref name="lane"/>'s edge: negative inside it.</summary>
        public static double LaneDistance(HairLane lane, double x, double z)
        {
            var dx = lane.BX - lane.AX;
            var dz = lane.BZ - lane.AZ;
            var lengthSquared = (dx * dx) + (dz * dz);
            var t = lengthSquared == 0 ? 0 : Math.Clamp((((x - lane.AX) * dx) + ((z - lane.AZ) * dz)) / lengthSquared, 0, 1);
            return Distance(x, z, lane.AX + (t * dx), lane.AZ + (t * dz)) - lane.HalfWidth;
        }

        /// <summary>The plan's gates, then its generated heaps, south row first and west first within a row.</summary>
        public static IReadOnlyList<HairLayoutPile> Piles(HairLayoutPlan plan)
        {
            var piles = new List<HairLayoutPile>();
            foreach (var gate in plan.Gates)
            {
                piles.Add(new HairLayoutPile(gate.Id, gate.X, gate.Z, gate.Radius, Hair(plan, gate.Radius, gate.Depth)));
            }

            var random = new SeededRandom(plan.Seed);
            var spacing = plan.Spacing;
            var rows = (int)Math.Floor((plan.MaxZ - plan.MinZ) / spacing) + 1;
            var columns = (int)Math.Floor((plan.MaxX - plan.MinX) / spacing) + 1;
            var number = 0;
            for (var row = 0; row < rows; row++)
            {
                var stagger = row % 2 == 1 ? 0.5 : 0.0;
                for (var column = 0; column < columns; column++)
                {
                    // Every site draws the same four numbers, kept or not, so one site's change never moves another.
                    var x = plan.MinX + (spacing * (column + 0.5 + stagger)) + ((random.NextDouble() - 0.5) * spacing * Jitter);
                    var z = plan.MinZ + (spacing * (row + 0.5)) + ((random.NextDouble() - 0.5) * spacing * Jitter);
                    var chance = random.NextDouble();
                    var scale = 0.85 + (0.3 * random.NextDouble());
                    if (Site(plan, x, z, chance, scale) is { } site)
                    {
                        number++;
                        var id = plan.IdPrefix + number.ToString("00", CultureInfo.InvariantCulture);
                        piles.Add(new HairLayoutPile(id, x, z, site.Radius, Hair(plan, site.Radius, site.Depth)));
                    }
                }
            }

            return piles;
        }

        private static (double Radius, double Depth)? Site(HairLayoutPlan plan, double x, double z, double chance, double scale)
        {
            if (x <= plan.MinX || x >= plan.MaxX || z <= plan.MinZ || z >= plan.MaxZ)
            {
                return null;
            }

            var fill = Fill(plan, x, z);
            if (fill < MinFill || chance > Math.Min(1.0, fill * PresenceGain))
            {
                return null;
            }

            foreach (var gate in plan.Gates)
            {
                if (Distance(x, z, gate.X, gate.Z) < gate.Radius * GateKeepOut)
                {
                    return null;
                }
            }

            var radius = plan.Spacing * (RadiusAtEmpty + (RadiusPerFill * fill)) * scale;
            var wall = Math.Min(Math.Min(x - plan.MinX, plan.MaxX - x), Math.Min(z - plan.MinZ, plan.MaxZ - z));
            radius = Math.Min(radius, wall + WallReach);
            foreach (var lane in plan.Lanes)
            {
                radius = Math.Min(radius, LaneDistance(lane, x, z));
            }

            return radius < MinRadius ? null : (radius, (DepthAtEmpty - (DepthPerFill * fill)) * DepthScale(plan, x, z));
        }

        private static double Hair(HairLayoutPlan plan, double radius, double depth) =>
            Math.Round(plan.HairPerSquareMeter * Math.PI * radius * radius * depth, MidpointRounding.AwayFromZero);

        private static double SmoothStep(double from, double to, double value)
        {
            var t = Math.Clamp((value - from) / (to - from), 0, 1);
            return t * t * (3 - (2 * t));
        }

        private static double Distance(double ax, double az, double bx, double bz)
        {
            var dx = ax - bx;
            var dz = az - bz;
            return Math.Sqrt((dx * dx) + (dz * dz));
        }
    }
}
