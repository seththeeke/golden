using System;
using System.Collections.Generic;
using Golden.Core.Stats;
using UnityEngine;

namespace Golden.Editor
{
    /// <summary>The gold icons of the level upgrades (docs/specs/28-pantry-menu.md rule 3.3.2), drawn from signed distance shapes in a unit square, y down.</summary>
    internal static class PantryIcons
    {
        /// <summary>Draws the icon for <paramref name="stat"/>, <paramref name="size"/> pixels square, averaging <paramref name="supersample"/> squared samples per pixel.</summary>
        public static Texture2D Draw(StatId stat, int size, int supersample, Color color)
        {
            var shape = ShapeOf(stat);
            var pixels = new Color[size * size];
            var samples = supersample * supersample;
            for (var py = 0; py < size; py++)
            {
                for (var px = 0; px < size; px++)
                {
                    var alpha = 0f;
                    for (var sy = 0; sy < supersample; sy++)
                    {
                        for (var sx = 0; sx < supersample; sx++)
                        {
                            var u = (px + ((sx + 0.5f) / supersample)) / size;
                            var v = 1f - ((py + ((sy + 0.5f) / supersample)) / size);
                            alpha += shape(new Vector2(u, v));
                        }
                    }

                    pixels[(py * size) + px] = new Color(color.r, color.g, color.b, alpha / samples);
                }
            }

            var image = new Texture2D(size, size, TextureFormat.RGBA32, false, false);
            image.SetPixels(pixels);
            image.Apply();
            return image;
        }

        /// <summary>Coverage, 0 to 1, of the icon at a point.</summary>
        private static Func<Vector2, float> ShapeOf(StatId stat) => stat switch
        {
            StatId.MOVE_SPEED => Foot,
            StatId.COLLECTION_RATE => Funnel,
            StatId.COLLECTION_RANGE => Reach,
            _ => Rings,
        };

        private static float Foot(Vector2 p)
        {
            var sole = SmoothMin(
                Ellipse(p, new Vector2(0.52f, 0.5f), new Vector2(0.155f, 0.2f)),
                Ellipse(p, new Vector2(0.49f, 0.78f), new Vector2(0.11f, 0.12f)),
                0.09f);
            var toes = Min(
                Ellipse(p, new Vector2(0.41f, 0.215f), new Vector2(0.062f, 0.075f)),
                Circle(p, new Vector2(0.52f, 0.2f), 0.045f),
                Circle(p, new Vector2(0.605f, 0.225f), 0.04f),
                Circle(p, new Vector2(0.67f, 0.27f), 0.035f),
                Circle(p, new Vector2(0.71f, 0.33f), 0.03f));
            return Fill(Mathf.Min(sole, toes));
        }

        private static float Funnel(Vector2 p)
        {
            var cone = Polygon(p, new[] { new Vector2(0.2f, 0.14f), new Vector2(0.8f, 0.14f), new Vector2(0.56f, 0.46f), new Vector2(0.44f, 0.46f) });
            var spout = Polygon(p, new[] { new Vector2(0.44f, 0.45f), new Vector2(0.56f, 0.45f), new Vector2(0.55f, 0.58f), new Vector2(0.45f, 0.58f) });
            var rim = Capsule(p, new Vector2(0.18f, 0.135f), new Vector2(0.82f, 0.135f), 0.028f);
            var pile = Mathf.Max(Ellipse(p, new Vector2(0.5f, 0.9f), new Vector2(0.3f, 0.2f)), p.y - 0.9f);
            var strands = Min(Circle(p, new Vector2(0.5f, 0.64f), 0.022f), Circle(p, new Vector2(0.47f, 0.7f), 0.018f));
            return Fill(Min(cone, spout, rim, pile, strands));
        }

        private static float Reach(Vector2 p)
        {
            var center = new Vector2(0.7f, 0.5f);
            var ring = Mathf.Abs(Circle(p, center, 0.16f)) - 0.028f;
            var dot = Circle(p, center, 0.035f);
            var ticks = Min(
                Capsule(p, new Vector2(0.7f, 0.27f), new Vector2(0.7f, 0.33f), 0.02f),
                Capsule(p, new Vector2(0.7f, 0.67f), new Vector2(0.7f, 0.73f), 0.02f),
                Capsule(p, new Vector2(0.87f, 0.5f), new Vector2(0.93f, 0.5f), 0.02f));
            var shaft = Capsule(p, new Vector2(0.1f, 0.5f), new Vector2(0.44f, 0.5f), 0.032f);
            var head = Polygon(p, new[] { new Vector2(0.42f, 0.4f), new Vector2(0.55f, 0.5f), new Vector2(0.42f, 0.6f) });
            return Fill(Min(ring, dot, ticks, shaft, head));
        }

        private static float Rings(Vector2 p)
        {
            var center = new Vector2(0.5f, 0.5f);
            var inner = Circle(p, center, 0.07f);
            var middle = Mathf.Abs(Circle(p, center, 0.22f)) - 0.03f;
            var outer = Mathf.Abs(Circle(p, center, 0.38f)) - 0.026f;
            return Mathf.Max(Fill(Mathf.Min(inner, middle)), 0.55f * Fill(outer));
        }

        /// <summary>Coverage from a signed distance, with an edge about a thousandth of the image wide.</summary>
        private static float Fill(float distance) => Mathf.Clamp01(0.5f - (distance * 700f));

        private static float Min(params float[] values)
        {
            var result = float.MaxValue;
            foreach (var value in values)
            {
                result = Mathf.Min(result, value);
            }

            return result;
        }

        /// <summary>A union that blends two shapes over <paramref name="k"/>, so a join reads as one outline.</summary>
        private static float SmoothMin(float a, float b, float k)
        {
            var h = Mathf.Clamp01(0.5f + (0.5f * (b - a) / k));
            return Mathf.Lerp(b, a, h) - (k * h * (1f - h));
        }

        private static float Circle(Vector2 p, Vector2 center, float radius) => Vector2.Distance(p, center) - radius;

        /// <summary>An approximate distance to an ellipse: good near its edge, which is all coverage needs.</summary>
        private static float Ellipse(Vector2 p, Vector2 center, Vector2 radii)
        {
            var q = new Vector2((p.x - center.x) / radii.x, (p.y - center.y) / radii.y);
            return (q.magnitude - 1f) * Mathf.Min(radii.x, radii.y);
        }

        private static float Capsule(Vector2 p, Vector2 a, Vector2 b, float radius)
        {
            var ab = b - a;
            var t = Mathf.Clamp01(Vector2.Dot(p - a, ab) / Vector2.Dot(ab, ab));
            return Vector2.Distance(p, a + (ab * t)) - radius;
        }

        private static float Polygon(Vector2 p, IReadOnlyList<Vector2> points)
        {
            var distance = Vector2.Dot(p - points[0], p - points[0]);
            var sign = 1f;
            for (int i = 0, j = points.Count - 1; i < points.Count; j = i, i++)
            {
                var e = points[j] - points[i];
                var w = p - points[i];
                var b = w - (e * Mathf.Clamp01(Vector2.Dot(w, e) / Vector2.Dot(e, e)));
                distance = Mathf.Min(distance, Vector2.Dot(b, b));
                var c0 = p.y >= points[i].y;
                var c1 = p.y < points[j].y;
                var c2 = (e.x * w.y) > (e.y * w.x);
                if ((c0 && c1 && c2) || (!c0 && !c1 && !c2))
                {
                    sign = -sign;
                }
            }

            return sign * Mathf.Sqrt(distance);
        }
    }
}
