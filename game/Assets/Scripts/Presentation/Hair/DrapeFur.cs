using System.Collections.Generic;
using Golden.Core.Services;
using Golden.Core.Util;
using UnityEngine;
using UnityEngine.Rendering;

namespace Golden.Presentation.Hair
{
    /// <summary>Covers a settled drape sheet with crossed-strip tufts, as one mesh (docs/specs/14-furniture.md rule 3.3.2).</summary>
    internal static class DrapeFur
    {
        /// <summary>Tufts per square meter of sheet.</summary>
        public const float Density = 1100f;

        /// <summary>A tuft's length, in meters.</summary>
        public const float TuftLength = 0.10f;

        /// <summary>A tuft's root width, in meters.</summary>
        public const float TuftWidth = 0.07f;

        /// <summary>The vertices of one tuft: two strips of three rows of two.</summary>
        public const int VerticesPerTuft = 12;

        /// <summary>The indices of one tuft: two strips of two quads.</summary>
        public const int IndicesPerTuft = 24;

        private const float NormalLean = 0.35f;
        private const float SlopeLean = 0.65f;
        private const float LevelSlope = 0.2f;
        private const float TipWidth = 0.3f;
        private const float Droop = 0.03f;
        private const float RootOcclusion = 0.6f;
        private const float ThinRoot = 0.45f;
        private const float ThinRange = 0.55f;

        /// <summary>The tuft mesh over the live cells of <paramref name="sheet"/>, scattered by a seed of <paramref name="zoneId"/>; <paramref name="tuftCount"/> is the number of tufts.</summary>
        public static Mesh Build(Vector3[] sheet, bool[] live, int columns, int rows, string zoneId, out int tuftCount)
        {
            var triangles = Triangles(columns, rows, live);
            var cumulative = new float[triangles.Count];
            var total = 0f;
            for (var t = 0; t < triangles.Count; t++)
            {
                var (a, b, c) = triangles[t];
                total += Vector3.Cross(sheet[b] - sheet[a], sheet[c] - sheet[a]).magnitude / 2f;
                cumulative[t] = total;
            }

            tuftCount = Mathf.FloorToInt(Density * total);
            var random = new SeededRandom(StableHash.Fnv1a32(zoneId));
            var vertices = new List<Vector3>(tuftCount * VerticesPerTuft);
            var normals = new List<Vector3>(tuftCount * VerticesPerTuft);
            var colors = new List<Color>(tuftCount * VerticesPerTuft);
            var uvs = new List<Vector2>(tuftCount * VerticesPerTuft);
            var indices = new int[tuftCount * IndicesPerTuft];
            for (var n = 0; n < tuftCount; n++)
            {
                var t = Pick(cumulative, (float)random.NextDouble() * total);
                var (a, b, c) = triangles[t];
                var u = (float)random.NextDouble();
                var v = (float)random.NextDouble();
                if (u + v > 1f)
                {
                    u = 1f - u;
                    v = 1f - v;
                }

                var root = sheet[a] + (u * (sheet[b] - sheet[a])) + (v * (sheet[c] - sheet[a]));
                var normal = Vector3.Cross(sheet[c] - sheet[a], sheet[b] - sheet[a]).normalized;
                if (normal.y < 0f)
                {
                    normal = -normal;
                }

                var slope = Vector3.down - (Vector3.Dot(Vector3.down, normal) * normal);
                if (slope.magnitude < LevelSlope)
                {
                    var angle = (float)random.NextDouble() * Mathf.PI * 2f;
                    var any = Vector3.Cross(normal, Mathf.Abs(normal.x) < 0.9f ? Vector3.right : Vector3.forward).normalized;
                    var other = Vector3.Cross(normal, any);
                    slope = (Mathf.Cos(angle) * any) + (Mathf.Sin(angle) * other);
                }

                var direction = ((NormalLean * normal) + (SlopeLean * slope.normalized)).normalized;
                var side = Vector3.Cross(direction, normal).normalized;
                var spin = (float)random.NextDouble() * 90f;
                var first = Quaternion.AngleAxis(spin - 45f, direction) * side;
                var second = Quaternion.AngleAxis(spin + 45f, direction) * side;
                AddStrip(vertices, normals, colors, uvs, root, direction, first, normal);
                AddStrip(vertices, normals, colors, uvs, root, direction, second, normal);
                var baseVertex = n * VerticesPerTuft;
                var baseIndex = n * IndicesPerTuft;
                for (var s = 0; s < 2; s++)
                {
                    var v0 = baseVertex + (s * 6);
                    for (var q = 0; q < 2; q++)
                    {
                        var r0 = v0 + (q * 2);
                        var i = baseIndex + (s * 12) + (q * 6);
                        indices[i] = r0;
                        indices[i + 1] = r0 + 2;
                        indices[i + 2] = r0 + 1;
                        indices[i + 3] = r0 + 1;
                        indices[i + 4] = r0 + 2;
                        indices[i + 5] = r0 + 3;
                    }
                }
            }

            var mesh = new Mesh { name = $"Drape-{zoneId}", indexFormat = IndexFormat.UInt32 };
            mesh.SetVertices(vertices);
            mesh.SetNormals(normals);
            mesh.SetColors(colors);
            mesh.SetUVs(0, uvs);
            mesh.SetIndices(indices, MeshTopology.Triangles, 0);
            mesh.RecalculateBounds();
            return mesh;
        }

        /// <summary>Two triangles per grid cell whose four corners are live, as vertex index triples.</summary>
        private static List<(int, int, int)> Triangles(int columns, int rows, bool[] live)
        {
            var triangles = new List<(int, int, int)>((columns - 1) * (rows - 1) * 2);
            for (var r = 0; r + 1 < rows; r++)
            {
                for (var c = 0; c + 1 < columns; c++)
                {
                    var i = (r * columns) + c;
                    if (live[i] && live[i + 1] && live[i + columns] && live[i + columns + 1])
                    {
                        triangles.Add((i, i + 1, i + columns));
                        triangles.Add((i + 1, i + columns + 1, i + columns));
                    }
                }
            }

            return triangles;
        }

        /// <summary>The first triangle whose cumulative area reaches <paramref name="value"/>.</summary>
        private static int Pick(float[] cumulative, float value)
        {
            var low = 0;
            var high = cumulative.Length - 1;
            while (low < high)
            {
                var mid = (low + high) / 2;
                if (cumulative[mid] < value)
                {
                    low = mid + 1;
                }
                else
                {
                    high = mid;
                }
            }

            return low;
        }

        /// <summary>One strip of three rows, root to tip, drooping toward gravity.</summary>
        private static void AddStrip(List<Vector3> vertices, List<Vector3> normals, List<Color> colors, List<Vector2> uvs, Vector3 root, Vector3 direction, Vector3 across, Vector3 normal)
        {
            for (var row = 0; row < 3; row++)
            {
                var v = row / 2f;
                var center = root + (direction * (TuftLength * v)) + (Vector3.down * (Droop * v * v));
                var half = TuftWidth * Mathf.Lerp(1f, TipWidth, v) / 2f;
                var color = new Color(Mathf.Lerp(RootOcclusion, 1f, v), ThinRoot + (ThinRange * v), 0f, 1f);
                vertices.Add(center - (across * half));
                vertices.Add(center + (across * half));
                normals.Add(normal);
                normals.Add(normal);
                colors.Add(color);
                colors.Add(color);
                uvs.Add(new Vector2(0f, v));
                uvs.Add(new Vector2(1f, v));
            }
        }
    }
}
