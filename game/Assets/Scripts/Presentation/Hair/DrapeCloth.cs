using System.Collections.Generic;
using UnityEngine;

namespace Golden.Presentation.Hair
{
    /// <summary>An obstacle the drape settles on: an oriented box in world space (docs/specs/14-furniture.md rule 3.3.1.2).</summary>
    public readonly struct DrapeBox
    {
        /// <summary>A box at <paramref name="center"/> with half extents <paramref name="halfSize"/>, turned by <paramref name="rotation"/>.</summary>
        public DrapeBox(Vector3 center, Vector3 halfSize, Quaternion rotation)
        {
            Center = center;
            HalfSize = halfSize;
            Rotation = rotation;
        }

        /// <summary>The box center in world space.</summary>
        public Vector3 Center { get; }

        /// <summary>The half extents along the box's own axes.</summary>
        public Vector3 HalfSize { get; }

        /// <summary>The box's rotation in world space.</summary>
        public Quaternion Rotation { get; }
    }

    /// <summary>Settles a cloth sheet over furniture once, for the baked drape (docs/specs/14-furniture.md rule 3.3.1).</summary>
    internal static class DrapeCloth
    {
        /// <summary>How far the sheet reaches past the top on every side, in meters.</summary>
        public const float Overhang = 0.25f;

        /// <summary>The largest particle spacing, in meters.</summary>
        public const float Spacing = 0.05f;

        /// <summary>How high above the top the sheet starts, in meters.</summary>
        public const float DropHeight = 0.15f;

        /// <summary>The most an obstacle may rise above the top and still carry the sheet, in meters; a taller one cuts a hole.</summary>
        public const float MaxRise = 0.48f;

        /// <summary>How far each obstacle is grown, in meters.</summary>
        public const float Inflate = 0.01f;

        /// <summary>The simulation steps.</summary>
        public const int Steps = 240;

        /// <summary>The constraint passes per step.</summary>
        public const int Passes = 6;

        private const float Gravity = 9.81f;
        private const float Damping = 0.02f;
        private const float StepSeconds = 1f / 60f;
        private const float BendStiffness = 0.3f;

        private readonly struct Link
        {
            public Link(int a, int b, float rest, float stiffness)
            {
                A = a;
                B = b;
                Rest = rest;
                Stiffness = stiffness;
            }

            public int A { get; }

            public int B { get; }

            public float Rest { get; }

            public float Stiffness { get; }
        }

        /// <summary>The settled sheet: <paramref name="columns"/> by <paramref name="rows"/> world positions, row-major, columns along the top's x; <paramref name="live"/> is false where a tall obstacle cut the sheet.</summary>
        public static Vector3[] Settle(Vector3 topCenter, Vector2 topSize, Quaternion topRotation, IReadOnlyList<DrapeBox> obstacles, out int columns, out int rows, out bool[] live)
        {
            var width = topSize.x + (2f * Overhang);
            var depth = topSize.y + (2f * Overhang);
            columns = Mathf.CeilToInt(width / Spacing) + 1;
            rows = Mathf.CeilToInt(depth / Spacing) + 1;
            var dx = width / (columns - 1);
            var dz = depth / (rows - 1);

            var count = columns * rows;
            var position = new Vector3[count];
            var previous = new Vector3[count];
            live = new bool[count];
            var origin = topCenter + (topRotation * new Vector3(-width / 2f, 0f, -depth / 2f));
            var startHeight = topCenter.y;
            for (var r = 0; r < rows; r++)
            {
                for (var c = 0; c < columns; c++)
                {
                    var i = (r * columns) + c;
                    var p = origin + (topRotation * new Vector3(c * dx, 0f, r * dz));
                    position[i] = p;
                    var under = HighestUnder(p, obstacles);
                    live[i] = under - topCenter.y <= MaxRise;
                    if (live[i])
                    {
                        startHeight = Mathf.Max(startHeight, under + Inflate);
                    }
                }
            }

            // The sheet starts flat above everything it can land on, so no particle starts inside an obstacle.
            for (var i = 0; i < count; i++)
            {
                position[i].y = startHeight + DropHeight;
                previous[i] = position[i];
            }

            var links = Links(columns, rows, dx, dz, live);
            var touched = new bool[count];
            var resting = new bool[count];
            var fall = new Vector3(0f, -Gravity * StepSeconds * StepSeconds, 0f);
            for (var step = 0; step < Steps; step++)
            {
                for (var i = 0; i < count; i++)
                {
                    if (!live[i])
                    {
                        continue;
                    }

                    var p = position[i];
                    var velocity = (p - previous[i]) * (1f - Damping);
                    previous[i] = p;
                    position[i] = p + velocity + fall;
                    touched[i] = false;
                }

                for (var pass = 0; pass < Passes; pass++)
                {
                    foreach (var link in links)
                    {
                        Relax(position, link);
                    }

                    // Static friction: a particle resting on an upward face keeps its place along it.
                    for (var i = 0; i < count; i++)
                    {
                        if (resting[i])
                        {
                            position[i].x = previous[i].x;
                            position[i].z = previous[i].z;
                        }
                    }

                    for (var i = 0; i < count; i++)
                    {
                        if (!live[i])
                        {
                            continue;
                        }

                        var contact = Collide(ref position[i], previous[i], obstacles);
                        if (contact != Contact.NONE)
                        {
                            touched[i] = true;
                        }

                        if (contact == Contact.RESTING && !resting[i])
                        {
                            resting[i] = true;
                            position[i].x = previous[i].x;
                            position[i].z = previous[i].z;
                        }
                    }
                }

                for (var i = 0; i < count; i++)
                {
                    if (touched[i])
                    {
                        previous[i] = position[i];
                    }
                    else
                    {
                        resting[i] = false;
                    }
                }
            }

            return position;
        }

        /// <summary>The top, not grown, of the highest obstacle straight below or above <paramref name="p"/>, or minus infinity; obstacles are upright boxes.</summary>
        private static float HighestUnder(Vector3 p, IReadOnlyList<DrapeBox> obstacles)
        {
            var highest = float.NegativeInfinity;
            for (var o = 0; o < obstacles.Count; o++)
            {
                var box = obstacles[o];
                var local = Quaternion.Inverse(box.Rotation) * (p - box.Center);
                if (Mathf.Abs(local.x) <= box.HalfSize.x + Inflate && Mathf.Abs(local.z) <= box.HalfSize.z + Inflate)
                {
                    highest = Mathf.Max(highest, box.Center.y + box.HalfSize.y);
                }
            }

            return highest;
        }

        private static List<Link> Links(int columns, int rows, float dx, float dz, bool[] live)
        {
            var links = new List<Link>();
            var diagonal = Mathf.Sqrt((dx * dx) + (dz * dz));
            for (var r = 0; r < rows; r++)
            {
                for (var c = 0; c < columns; c++)
                {
                    var i = (r * columns) + c;
                    if (c + 1 < columns)
                    {
                        links.Add(new Link(i, i + 1, dx, 1f));
                    }

                    if (r + 1 < rows)
                    {
                        links.Add(new Link(i, i + columns, dz, 1f));
                    }

                    if (c + 1 < columns && r + 1 < rows)
                    {
                        links.Add(new Link(i, i + columns + 1, diagonal, 1f));
                        links.Add(new Link(i + 1, i + columns, diagonal, 1f));
                    }

                    if (c + 2 < columns)
                    {
                        links.Add(new Link(i, i + 2, 2f * dx, BendStiffness));
                    }

                    if (r + 2 < rows)
                    {
                        links.Add(new Link(i, i + (2 * columns), 2f * dz, BendStiffness));
                    }
                }
            }

            links.RemoveAll(link => !live[link.A] || !live[link.B]);
            return links;
        }

        private static void Relax(Vector3[] position, Link link)
        {
            var delta = position[link.B] - position[link.A];
            var length = delta.magnitude;
            if (length < 1e-6f)
            {
                return;
            }

            var correction = delta * ((length - link.Rest) / length * 0.5f * link.Stiffness);
            position[link.A] += correction;
            position[link.B] -= correction;
        }

        private enum Contact
        {
            NONE,
            SIDE,
            RESTING,
        }

        /// <summary>Pushes <paramref name="p"/> out of the floor and every obstacle: up through the top when <paramref name="start"/>, its place at the start of the step, was above the top, else through its nearest face; <see cref="Contact.RESTING"/> when it was pushed up out of a top.</summary>
        private static Contact Collide(ref Vector3 p, Vector3 start, IReadOnlyList<DrapeBox> obstacles)
        {
            var hit = Contact.NONE;
            if (p.y < Inflate)
            {
                p.y = Inflate;
                hit = Contact.RESTING;
            }

            for (var o = 0; o < obstacles.Count; o++)
            {
                var box = obstacles[o];
                var inverse = Quaternion.Inverse(box.Rotation);
                var local = inverse * (p - box.Center);
                var half = box.HalfSize + (Vector3.one * Inflate);
                var gapX = half.x - Mathf.Abs(local.x);
                var gapY = half.y - Mathf.Abs(local.y);
                var gapZ = half.z - Mathf.Abs(local.z);
                if (gapX <= 0f || gapY <= 0f || gapZ <= 0f)
                {
                    continue;
                }

                var up = false;
                var above = (inverse * (start - box.Center)).y >= half.y - 0.001f;
                if (above)
                {
                    local.y = half.y;
                    up = true;
                }
                else if (gapY <= gapX && gapY <= gapZ)
                {
                    local.y = Mathf.Sign(local.y) * half.y;
                    up = local.y > 0f;
                }
                else if (gapX <= gapZ)
                {
                    local.x = Mathf.Sign(local.x) * half.x;
                }
                else
                {
                    local.z = Mathf.Sign(local.z) * half.z;
                }

                p = box.Center + (box.Rotation * local);
                hit = up || hit == Contact.RESTING ? Contact.RESTING : Contact.SIDE;
            }

            return hit;
        }
    }
}
