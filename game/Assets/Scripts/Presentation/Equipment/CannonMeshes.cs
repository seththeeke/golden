using System.Collections.Generic;
using UnityEngine;

namespace Golden.Presentation.Equipment
{
    /// <summary>The procedural meshes the suction cannons build (docs/specs/16-equipment-tiers.md rule 3.5.7): rings for coils and glowing bands, and the vortex funnel. The caller destroys each mesh.</summary>
    internal static class CannonMeshes
    {
        /// <summary>A ring around the local z axis with a major radius of 1 and a tube radius of <paramref name="tubeRatio"/>; scale it by the ring's radius.</summary>
        internal static Mesh Torus(float tubeRatio, int segments, int sides)
        {
            var vertices = new List<Vector3>((segments + 1) * (sides + 1));
            var triangles = new List<int>(segments * sides * 6);
            for (var i = 0; i <= segments; i++)
            {
                var around = 2f * Mathf.PI * i / segments;
                var center = new Vector3(Mathf.Cos(around), Mathf.Sin(around), 0f);
                for (var j = 0; j <= sides; j++)
                {
                    var tube = 2f * Mathf.PI * j / sides;
                    var radial = center * Mathf.Cos(tube) * tubeRatio;
                    vertices.Add(center + radial + new Vector3(0f, 0f, Mathf.Sin(tube) * tubeRatio));
                }
            }

            for (var i = 0; i < segments; i++)
            {
                for (var j = 0; j < sides; j++)
                {
                    var a = (i * (sides + 1)) + j;
                    var b = a + sides + 1;
                    triangles.Add(a);
                    triangles.Add(b);
                    triangles.Add(a + 1);
                    triangles.Add(a + 1);
                    triangles.Add(b);
                    triangles.Add(b + 1);
                }
            }

            return Finish("CannonRing", vertices, triangles);
        }

        /// <summary>A two-sided funnel of <paramref name="blades"/> twisted strips opening along local +z from <paramref name="nearRadius"/> at the origin to <paramref name="farRadius"/> at <paramref name="length"/>; each strip covers half its share of the turn, so the funnel's spin shows.</summary>
        internal static Mesh Funnel(float nearRadius, float farRadius, float length, int blades, float twistRadians)
        {
            const int Rings = 12;
            const int Columns = 4;
            var vertices = new List<Vector3>();
            var triangles = new List<int>();
            var share = 2f * Mathf.PI / blades;
            for (var blade = 0; blade < blades; blade++)
            {
                var first = vertices.Count;
                for (var ring = 0; ring <= Rings; ring++)
                {
                    var t = (float)ring / Rings;
                    var radius = Mathf.Lerp(nearRadius, farRadius, Mathf.Pow(t, 0.7f));
                    var start = (blade * share) + (twistRadians * t);
                    for (var column = 0; column <= Columns; column++)
                    {
                        var angle = start + (share * 0.5f * column / Columns);
                        vertices.Add(new Vector3(Mathf.Cos(angle) * radius, Mathf.Sin(angle) * radius, length * t));
                    }
                }

                for (var ring = 0; ring < Rings; ring++)
                {
                    for (var column = 0; column < Columns; column++)
                    {
                        var a = first + (ring * (Columns + 1)) + column;
                        var b = a + Columns + 1;
                        triangles.Add(a);
                        triangles.Add(b);
                        triangles.Add(a + 1);
                        triangles.Add(a + 1);
                        triangles.Add(b);
                        triangles.Add(b + 1);
                    }
                }
            }

            // The back faces: a second copy of every vertex with the winding reversed, so both sides light.
            var count = vertices.Count;
            var front = triangles.Count;
            for (var i = 0; i < count; i++)
            {
                vertices.Add(vertices[i]);
            }

            for (var i = 0; i < front; i += 3)
            {
                triangles.Add(triangles[i] + count);
                triangles.Add(triangles[i + 2] + count);
                triangles.Add(triangles[i + 1] + count);
            }

            return Finish("CannonFunnel", vertices, triangles);
        }

        private static Mesh Finish(string meshName, List<Vector3> vertices, List<int> triangles)
        {
            var mesh = new Mesh { name = meshName };
            mesh.SetVertices(vertices);
            mesh.SetTriangles(triangles, 0);
            mesh.RecalculateNormals();
            mesh.RecalculateBounds();
            return mesh;
        }
    }
}
