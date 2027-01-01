using System.Collections.Generic;
using UnityEngine;

namespace Golden.Presentation.Equipment
{
    /// <summary>A corrugated tube mesh drawn along a chain of points (docs/specs/27-tool-art.md section 4): the chain is smoothed with Catmull-Rom curves and ringed by alternating wide and narrow ribs.</summary>
    internal sealed class HoseTube
    {
        private const int Sides = 12;
        private const int SamplesPerSegment = 6;
        private const float WideRadius = 0.019f;
        private const float NarrowRadius = 0.0162f;

        private readonly Mesh _mesh;
        private readonly Transform _space;
        private readonly List<Vector3> _vertices = new List<Vector3>();
        private readonly List<Vector3> _normals = new List<Vector3>();
        private readonly List<Vector2> _uvs = new List<Vector2>();
        private readonly List<int> _triangles = new List<int>();
        private readonly List<Vector3> _curve = new List<Vector3>();

        public HoseTube(Transform space, MeshFilter filter)
        {
            _space = space;
            _mesh = new Mesh { name = "HoseTube" };
            _mesh.MarkDynamic();
            filter.sharedMesh = _mesh;
        }

        public Mesh Mesh => _mesh;

        /// <summary>Rebuilds the tube along <paramref name="points"/>, given in world space.</summary>
        public void Draw(IReadOnlyList<Vector3> points)
        {
            _curve.Clear();
            for (var i = 0; i < points.Count - 1; i++)
            {
                var p0 = points[Mathf.Max(i - 1, 0)];
                var p1 = points[i];
                var p2 = points[i + 1];
                var p3 = points[Mathf.Min(i + 2, points.Count - 1)];
                for (var k = 0; k < SamplesPerSegment; k++)
                {
                    var t = k / (float)SamplesPerSegment;
                    var t2 = t * t;
                    var t3 = t2 * t;
                    _curve.Add(_space.InverseTransformPoint(0.5f * ((2f * p1) + ((-p0 + p2) * t) + (((2f * p0) - (5f * p1) + (4f * p2) - p3) * t2) + ((-p0 + (3f * p1) - (3f * p2) + p3) * t3))));
                }
            }

            _curve.Add(_space.InverseTransformPoint(points[points.Count - 1]));
            _vertices.Clear();
            _normals.Clear();
            _uvs.Clear();
            _triangles.Clear();
            var tangent = (_curve[1] - _curve[0]).normalized;
            var normal = Vector3.Cross(tangent, Mathf.Abs(tangent.y) < 0.9f ? Vector3.up : Vector3.right).normalized;
            var along = 0f;
            for (var r = 0; r < _curve.Count; r++)
            {
                var next = _curve[Mathf.Min(r + 1, _curve.Count - 1)];
                var previous = _curve[Mathf.Max(r - 1, 0)];
                var newTangent = (next - previous).sqrMagnitude > 1e-10f ? (next - previous).normalized : tangent;
                // Parallel transport keeps the ribs from twisting as the hose swings.
                normal = Vector3.ProjectOnPlane(normal, newTangent).normalized;
                if (normal.sqrMagnitude < 1e-6f)
                {
                    normal = Vector3.Cross(newTangent, Vector3.up).normalized;
                }

                tangent = newTangent;
                var binormal = Vector3.Cross(tangent, normal);
                if (r > 0)
                {
                    along += (_curve[r] - _curve[r - 1]).magnitude;
                }

                var radius = (r % 2 == 0) ? WideRadius : NarrowRadius;
                for (var k = 0; k <= Sides; k++)
                {
                    var a = 2f * Mathf.PI * k / Sides;
                    var direction = (normal * Mathf.Cos(a)) + (binormal * Mathf.Sin(a));
                    _vertices.Add(_curve[r] + (direction * radius));
                    _normals.Add(direction);
                    _uvs.Add(new Vector2(k / (float)Sides, along / 0.05f));
                }
            }

            var stride = Sides + 1;
            for (var r = 0; r < _curve.Count - 1; r++)
            {
                for (var k = 0; k < Sides; k++)
                {
                    var a = (r * stride) + k;
                    var b = a + stride;
                    _triangles.Add(a);
                    _triangles.Add(b);
                    _triangles.Add(a + 1);
                    _triangles.Add(a + 1);
                    _triangles.Add(b);
                    _triangles.Add(b + 1);
                }
            }

            _mesh.Clear();
            _mesh.SetVertices(_vertices);
            _mesh.SetNormals(_normals);
            _mesh.SetUVs(0, _uvs);
            _mesh.SetTriangles(_triangles, 0);
            _mesh.RecalculateBounds();
        }

        public void Dispose()
        {
            Object.Destroy(_mesh);
        }
    }
}
