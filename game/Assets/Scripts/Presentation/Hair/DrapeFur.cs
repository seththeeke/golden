using System.Collections.Generic;
using Golden.Core.Services;
using Golden.Core.Util;
using UnityEngine;
using UnityEngine.Rendering;

namespace Golden.Presentation.Hair
{
    /// <summary>Covers a settled drape sheet with clumps of hair, each four crossed wisp cards, as one mesh (docs/specs/14-furniture.md rule 3.3.2).</summary>
    internal static class DrapeFur
    {
        /// <summary>Clumps per square meter of sheet.</summary>
        public const float Density = 60f;

        /// <summary>A clump's card size, in meters, before its seeded spread.</summary>
        public const float ClumpSize = 0.13f;

        /// <summary>The wisp cards of one clump, each facing a seeded direction.</summary>
        public const int CardsPerClump = 4;

        /// <summary>The vertices of one clump: its cards of three rows of two.</summary>
        public const int VerticesPerTuft = CardsPerClump * 6;

        /// <summary>The indices of one clump: its cards of two quads.</summary>
        public const int IndicesPerTuft = CardsPerClump * 12;

        private const float SizeSpread = 0.3f;
        private const float Sit = 0.38f;
        private const float Spread = 0.18f;
        private const float LooseShare = 0.16f;
        private const float LooseSize = 1.35f;
        private const float LooseLift = 0.75f;
        private const float LooseSway = 0.85f;
        private const float HeldSway = 0.12f;
        private const float LowOcclusion = 0.68f;
        private const float ThinLow = 0.45f;
        private const float ThinRange = 0.5f;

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

                // Most clumps sit packed on the sheet; a few larger, looser ones ride on top, free in the wind.
                var loose = random.NextDouble() < LooseShare;
                var size = ClumpSize * (1f + (SizeSpread * (((float)random.NextDouble() * 2f) - 1f))) * (loose ? LooseSize : 1f);
                var center = root + (normal * (size * (loose ? LooseLift : Sit)));
                var sway = loose ? LooseSway : HeldSway;
                for (var k = 0; k < CardsPerClump; k++)
                {
                    var offset = RandomUnit(random) * (size * Spread);
                    AddCard(vertices, normals, colors, uvs, root, center + offset, RandomUnit(random), size * (0.85f + (0.3f * (float)random.NextDouble())), normal, sway);
                }
                var baseVertex = n * VerticesPerTuft;
                var baseIndex = n * IndicesPerTuft;
                for (var s = 0; s < CardsPerClump; s++)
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

        /// <summary>A seeded direction on the unit sphere.</summary>
        private static Vector3 RandomUnit(SeededRandom random)
        {
            var z = ((float)random.NextDouble() * 2f) - 1f;
            var angle = (float)random.NextDouble() * Mathf.PI * 2f;
            var ring = Mathf.Sqrt(1f - (z * z));
            return new Vector3(ring * Mathf.Cos(angle), z, ring * Mathf.Sin(angle));
        }

        /// <summary>One square wisp card of three rows through <paramref name="center"/>, facing <paramref name="facing"/>, shaded by its height above the sheet at <paramref name="root"/>.</summary>
        private static void AddCard(List<Vector3> vertices, List<Vector3> normals, List<Color> colors, List<Vector2> uvs, Vector3 root, Vector3 center, Vector3 facing, float size, Vector3 sheetNormal, float sway)
        {
            var helper = Mathf.Abs(facing.y) < 0.9f ? Vector3.up : Vector3.right;
            var across = Vector3.Cross(facing, helper).normalized;
            var up = Vector3.Cross(facing, across).normalized;
            for (var row = 0; row < 3; row++)
            {
                var v = row / 2f;
                for (var side = 0; side < 2; side++)
                {
                    var p = center + (across * ((side - 0.5f) * size)) + (up * ((v - 0.5f) * size));
                    var height = Mathf.Clamp01((Vector3.Dot(p - root, sheetNormal) / size) + 0.25f);
                    var outward = p - center;
                    var normal = outward.sqrMagnitude > 1e-8f ? ((sheetNormal * 0.6f) + (outward.normalized * 0.4f)).normalized : sheetNormal;
                    vertices.Add(p);
                    normals.Add(normal);
                    colors.Add(new Color(Mathf.Lerp(LowOcclusion, 1f, height), ThinLow + (ThinRange * height), sway * height, 1f));
                    uvs.Add(new Vector2(side, v));
                }
            }
        }

        /// <summary>The settled cloth as a mesh for shell fur (docs/specs/28-hair-at-scale.md rule 3.5): a triangle pair for every grid cell whose four corners live, normals facing up and out, vertex color R open on top and shaded where the cloth hangs.</summary>
        public static Mesh BuildSheet(Vector3[] sheet, bool[] live, int columns, int rows, string name)
        {
            var triangles = new System.Collections.Generic.List<int>();
            for (var r = 0; r + 1 < rows; r++)
            {
                for (var c = 0; c + 1 < columns; c++)
                {
                    var a = (r * columns) + c;
                    var b = a + 1;
                    var d = a + columns;
                    var e = d + 1;
                    if (!live[a] || !live[b] || !live[d] || !live[e])
                    {
                        continue;
                    }

                    var up = Vector3.Dot(Vector3.Cross(sheet[d] - sheet[a], sheet[b] - sheet[a]), Vector3.up) >= 0f;
                    triangles.AddRange(up ? new[] { a, d, b, b, d, e } : new[] { a, b, d, b, e, d });
                }
            }

            var mesh = new Mesh { name = "Sheet-" + name };
            mesh.indexFormat = sheet.Length > 65000 ? UnityEngine.Rendering.IndexFormat.UInt32 : UnityEngine.Rendering.IndexFormat.UInt16;
            mesh.SetVertices(sheet);
            mesh.SetTriangles(triangles, 0);
            mesh.RecalculateNormals();
            var normals = mesh.normals;
            var colors = new Color[sheet.Length];
            for (var i = 0; i < sheet.Length; i++)
            {
                var open = Mathf.Clamp01(0.55f + (0.45f * normals[i].y));
                colors[i] = new Color(open, 0.5f, 0.3f, 1f);
            }

            mesh.colors = colors;
            mesh.RecalculateBounds();
            return mesh;
        }
    }
}