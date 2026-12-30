using UnityEngine;

namespace Golden.Runtime.Hair
{
    /// <summary>Builds the convex prism meshes of zone colliders (docs/specs/04-hair-world.md rule 3.6.2).</summary>
    public static class PrismMeshFactory
    {
        /// <summary>A prism with <paramref name="sides"/> sides of circumradius <paramref name="radius"/>, from y 0 to <paramref name="height"/>.</summary>
        public static Mesh Create(float radius, float height, int sides)
        {
            var vertices = new Vector3[(sides * 2) + 2];
            for (var i = 0; i < sides; i++)
            {
                var angle = 2f * Mathf.PI * i / sides;
                var x = radius * Mathf.Cos(angle);
                var z = radius * Mathf.Sin(angle);
                vertices[i] = new Vector3(x, 0f, z);
                vertices[i + sides] = new Vector3(x, height, z);
            }

            var bottom = sides * 2;
            var top = bottom + 1;
            vertices[bottom] = Vector3.zero;
            vertices[top] = new Vector3(0f, height, 0f);
            var triangles = new int[sides * 12];
            var t = 0;
            for (var i = 0; i < sides; i++)
            {
                var next = (i + 1) % sides;
                triangles[t++] = i;
                triangles[t++] = i + sides;
                triangles[t++] = next;
                triangles[t++] = next;
                triangles[t++] = i + sides;
                triangles[t++] = next + sides;
                triangles[t++] = bottom;
                triangles[t++] = i;
                triangles[t++] = next;
                triangles[t++] = top;
                triangles[t++] = next + sides;
                triangles[t++] = i + sides;
            }

            var mesh = new Mesh { name = $"Prism r{radius} h{height}", vertices = vertices, triangles = triangles };
            mesh.RecalculateNormals();
            mesh.RecalculateBounds();
            return mesh;
        }
    }
}
