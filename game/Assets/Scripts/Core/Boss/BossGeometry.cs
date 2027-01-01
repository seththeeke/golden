using System;
using System.Numerics;

namespace Golden.Core.Boss
{
    /// <summary>Floor geometry of the arena in x and z: the bed as a box aligned with the axes, circles around a center.</summary>
    internal static class BossGeometry
    {
        /// <summary>Lengths below this count as 0.</summary>
        private const double Tiny = 1e-9;

        /// <summary><paramref name="point"/> moved to height <paramref name="y"/>.</summary>
        public static Vector3 Floor(Vector3 point, float y) => new Vector3(point.X, y, point.Z);

        /// <summary>The distance between two points in x and z.</summary>
        public static double Flat(Vector3 a, Vector3 b)
        {
            double dx = a.X - b.X;
            double dz = a.Z - b.Z;
            return Math.Sqrt((dx * dx) + (dz * dz));
        }

        /// <summary>The distance in x and z from <paramref name="point"/> to the box; 0 inside it.</summary>
        public static double BoxDistance(Vector3 point, Vector3 center, Vector3 halfExtents)
        {
            var dx = Math.Max(Math.Abs(point.X - center.X) - halfExtents.X, 0);
            var dz = Math.Max(Math.Abs(point.Z - center.Z) - halfExtents.Z, 0);
            return Math.Sqrt((dx * dx) + (dz * dz));
        }

        /// <summary>The point of the box's edge nearest to <paramref name="point"/>, at height <paramref name="y"/>.</summary>
        public static Vector3 NearestBoxEdge(Vector3 point, Vector3 center, Vector3 halfExtents, float y)
        {
            var x = Math.Clamp(point.X, center.X - halfExtents.X, center.X + halfExtents.X);
            var z = Math.Clamp(point.Z, center.Z - halfExtents.Z, center.Z + halfExtents.Z);
            if (BoxDistance(point, center, halfExtents) <= 0)
            {
                var toEast = center.X + halfExtents.X - point.X;
                var toWest = point.X - (center.X - halfExtents.X);
                var toNorth = center.Z + halfExtents.Z - point.Z;
                var toSouth = point.Z - (center.Z - halfExtents.Z);
                var nearest = Math.Min(Math.Min(toEast, toWest), Math.Min(toNorth, toSouth));
                if (nearest == toEast)
                {
                    x = center.X + halfExtents.X;
                }
                else if (nearest == toWest)
                {
                    x = center.X - halfExtents.X;
                }
                else if (nearest == toNorth)
                {
                    z = center.Z + halfExtents.Z;
                }
                else
                {
                    z = center.Z - halfExtents.Z;
                }
            }

            return new Vector3(x, y, z);
        }

        /// <summary>A point inside the circle moved radially outward onto it; a point at the center moves toward +z. Points outside stay.</summary>
        public static Vector3 OutOfCircle(Vector3 point, Vector3 center, double radius)
        {
            var distance = Flat(point, center);
            if (distance >= radius)
            {
                return point;
            }

            var (dx, dz) = Direction(point, center, distance);
            return new Vector3((float)(center.X + (dx * radius)), point.Y, (float)(center.Z + (dz * radius)));
        }

        /// <summary>A point inside the box moved radially outward from its center onto its edge; a point at the center moves toward +z. Points outside stay.</summary>
        public static Vector3 OutOfBox(Vector3 point, Vector3 center, Vector3 halfExtents)
        {
            if (Math.Abs(point.X - center.X) >= halfExtents.X || Math.Abs(point.Z - center.Z) >= halfExtents.Z)
            {
                return point;
            }

            var (dx, dz) = Direction(point, center, Flat(point, center));
            var toX = Math.Abs(dx) > Tiny ? halfExtents.X / Math.Abs(dx) : double.PositiveInfinity;
            var toZ = Math.Abs(dz) > Tiny ? halfExtents.Z / Math.Abs(dz) : double.PositiveInfinity;
            var reach = Math.Min(toX, toZ);
            return new Vector3((float)(center.X + (dx * reach)), point.Y, (float)(center.Z + (dz * reach)));
        }

        /// <summary>A point beyond the circle moved radially inward onto it. Points within stay.</summary>
        public static Vector3 IntoCircle(Vector3 point, Vector3 center, double radius)
        {
            var distance = Flat(point, center);
            if (distance <= radius)
            {
                return point;
            }

            var (dx, dz) = Direction(point, center, distance);
            return new Vector3((float)(center.X + (dx * radius)), point.Y, (float)(center.Z + (dz * radius)));
        }

        /// <summary>A uniform random point within <paramref name="radius"/> of <paramref name="center"/> in x and z, at height <paramref name="y"/>, from two draws.</summary>
        public static Vector3 InDisk(Vector3 center, double radius, double u, double v, float y)
        {
            var r = radius * Math.Sqrt(u);
            var angle = 2 * Math.PI * v;
            return new Vector3((float)(center.X + (r * Math.Sin(angle))), y, (float)(center.Z + (r * Math.Cos(angle))));
        }

        /// <summary>The heading from <paramref name="from"/> toward <paramref name="to"/>: 0 faces +z, positive turns toward +x; <paramref name="fallback"/> when they meet.</summary>
        public static double Facing(Vector3 from, Vector3 to, double fallback)
        {
            double dx = to.X - from.X;
            double dz = to.Z - from.Z;
            return (dx * dx) + (dz * dz) > Tiny * Tiny ? Math.Atan2(dx, dz) : fallback;
        }

        /// <summary>The point <paramref name="t"/> of the way from <paramref name="a"/> to <paramref name="b"/>, with <paramref name="t"/> clamped to 0 and 1.</summary>
        public static Vector3 Lerp(Vector3 a, Vector3 b, double t) => Vector3.Lerp(a, b, (float)Math.Clamp(t, 0, 1));

        /// <summary>The value <paramref name="t"/> of the way from <paramref name="a"/> to <paramref name="b"/>, with <paramref name="t"/> clamped to 0 and 1.</summary>
        public static double Lerp(double a, double b, double t) => a + ((b - a) * Math.Clamp(t, 0, 1));

        /// <summary>Moves <paramref name="position"/> toward <paramref name="target"/> by up to <paramref name="meters"/>; true when it arrives.</summary>
        public static bool MoveToward(ref Vector3 position, Vector3 target, double meters)
        {
            var distance = Flat(position, target);
            if (distance <= meters || distance <= Tiny)
            {
                position = new Vector3(target.X, position.Y, target.Z);
                return true;
            }

            var f = (float)(meters / distance);
            position = new Vector3(position.X + ((target.X - position.X) * f), position.Y, position.Z + ((target.Z - position.Z) * f));
            return false;
        }

        private static (double X, double Z) Direction(Vector3 point, Vector3 center, double distance) =>
            distance > Tiny ? ((point.X - center.X) / distance, (point.Z - center.Z) / distance) : (0, 1);
    }
}
