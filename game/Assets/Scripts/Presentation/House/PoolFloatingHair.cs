using UnityEngine;

namespace Golden.Presentation.House
{
    /// <summary>
    /// Hair floating on the pool (docs/specs/30-room-hair.md rule 3.12.2): clumps of loose strands that ride the <see cref="PoolWater"/>
    /// surface, drifting slowly and turning, kept inside the water.
    /// </summary>
    /// <remarks>Visual only: the clumps are no hair zone and no tool collects them. Every clump is built once; a frame moves only their transforms.</remarks>
    [RequireComponent(typeof(PoolWater))]
    public sealed class PoolFloatingHair : MonoBehaviour
    {
        /// <summary>How far a clump's center keeps inside the water's edge, in meters.</summary>
        public const float EdgeMargin = 0.3f;

        /// <summary>How high a clump rides over the surface, in meters.</summary>
        public const float RideHeight = 0.004f;

        /// <summary>The fastest a clump drifts, in meters per second.</summary>
        public const float MaxDriftSpeed = 0.15f;

        private const string ClumpPrefix = "FloatingHair";
        private const float MinStrand = 0.08f;
        private const float MaxStrand = 0.22f;
        private const float StrandWidth = 0.012f;
        private const int Segments = 6;
        private const float ClumpRadius = 0.14f;
        private const float TurnDegreesPerSecond = 3f;

        [SerializeField] private int clumps = 14;
        [SerializeField] private int strandsPerClump = 40;
        [SerializeField] private int seed = 2030;
        [SerializeField] private Material? material;

        private PoolWater? _water;
        private Transform[] _clumps = System.Array.Empty<Transform>();
        private Vector2[] _homes = System.Array.Empty<Vector2>();
        private Vector4[] _drifts = System.Array.Empty<Vector4>();
        private float[] _phases = System.Array.Empty<float>();
        private float _seconds;

        /// <summary>The clumps floating on the water.</summary>
        internal Transform[] Clumps => _clumps;

        /// <summary>Sets the clump count, strands per clump, seed and material; for builders and tests.</summary>
        internal void Configure(int clumpCount, int strands, int randomSeed, Material? strandMaterial)
        {
            clumps = Mathf.Max(0, clumpCount);
            strandsPerClump = Mathf.Max(1, strands);
            seed = randomSeed;
            material = strandMaterial;
        }

        private void Awake() => Build();

        private void Update() => Float(Time.deltaTime);

        /// <summary>Hides the clumps while presentation is hidden (docs/specs/10-hud-and-devtools.md rule 3.4.5).</summary>
        private void OnDisable() => SetVisible(false);

        private void OnEnable() => SetVisible(true);

        /// <summary>Moves every clump along its drift by <paramref name="deltaTime"/> and sets it on the surface.</summary>
        internal void Float(float deltaTime)
        {
            if (_water == null)
            {
                return;
            }

            _seconds += deltaTime;
            var half = (_water.Size / 2f) - (Vector2.one * EdgeMargin);
            for (var i = 0; i < _clumps.Length; i++)
            {
                var drift = _drifts[i];
                var local = _homes[i] + new Vector2(drift.x * Mathf.Sin((_seconds * drift.z) + _phases[i]), drift.y * Mathf.Sin((_seconds * drift.w) + (_phases[i] * 1.7f)));
                local.x = Mathf.Clamp(local.x, -half.x, half.x);
                local.y = Mathf.Clamp(local.y, -half.y, half.y);
                var world = transform.TransformPoint(new Vector3(local.x, 0f, local.y));
                var clump = _clumps[i];
                clump.localPosition = new Vector3(local.x, _water.SampleHeight(world) + RideHeight, local.y);
                clump.localRotation = Quaternion.Euler(0f, (_phases[i] * Mathf.Rad2Deg) + (_seconds * TurnDegreesPerSecond * (i % 2 == 0 ? 1f : -1f)), 0f);
            }
        }

        private void Build()
        {
            _water = GetComponent<PoolWater>();
            foreach (Transform child in transform)
            {
                if (child.name.StartsWith(ClumpPrefix, System.StringComparison.Ordinal))
                {
                    Destroy(child.gameObject);
                }
            }

            var random = new System.Random(seed);
            var half = (_water.Size / 2f) - (Vector2.one * EdgeMargin);
            _clumps = new Transform[clumps];
            _homes = new Vector2[clumps];
            _drifts = new Vector4[clumps];
            _phases = new float[clumps];
            for (var i = 0; i < clumps; i++)
            {
                var clump = new GameObject($"{ClumpPrefix}{i + 1}");
                clump.transform.SetParent(transform, false);
                clump.AddComponent<MeshFilter>().sharedMesh = ClumpMesh(random, $"{ClumpPrefix}{i + 1}");
                var renderer = clump.AddComponent<MeshRenderer>();
                renderer.sharedMaterial = material;
                renderer.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
                _clumps[i] = clump.transform;
                _homes[i] = new Vector2(Range(random, -half.x, half.x) * 0.8f, Range(random, -half.y, half.y) * 0.8f);

                // Amplitude times angular speed stays under the drift speed limit on each axis.
                var ax = Range(random, 0.4f, 1.2f);
                var az = Range(random, 0.3f, 0.8f);
                var limit = MaxDriftSpeed / Mathf.Sqrt(2f);
                _drifts[i] = new Vector4(ax, az, Range(random, 0.3f, 1f) * limit / ax, Range(random, 0.3f, 1f) * limit / az);
                _phases[i] = Range(random, 0f, Mathf.PI * 2f);
            }

            Float(0f);
        }

        /// <summary>A clump: curled ribbons, each a strand lying on the water with its tip lifted a little, fanning out from a tangle at the center.</summary>
        private Mesh ClumpMesh(System.Random random, string name)
        {
            var vertices = new Vector3[strandsPerClump * (Segments + 1) * 2];
            var normals = new Vector3[vertices.Length];
            var triangles = new int[strandsPerClump * Segments * 6];
            var v = 0;
            var t = 0;
            for (var s = 0; s < strandsPerClump; s++)
            {
                var angle = Range(random, 0f, Mathf.PI * 2f);
                var start = new Vector2(Mathf.Cos(angle), Mathf.Sin(angle)) * Range(random, 0f, ClumpRadius);
                var heading = angle + Range(random, -1.2f, 1.2f);
                var curl = Range(random, -6f, 6f);
                var length = Range(random, MinStrand, MaxStrand);
                var point = start;
                for (var k = 0; k <= Segments; k++)
                {
                    var along = k / (float)Segments;
                    var direction = new Vector2(Mathf.Cos(heading), Mathf.Sin(heading));
                    var side = new Vector2(-direction.y, direction.x) * (StrandWidth * (1f - (0.6f * along)) / 2f);
                    var lift = 0.006f * along * along;
                    vertices[v] = new Vector3(point.x - side.x, lift, point.y - side.y);
                    vertices[v + 1] = new Vector3(point.x + side.x, lift, point.y + side.y);
                    normals[v] = Vector3.up;
                    normals[v + 1] = Vector3.up;
                    if (k < Segments)
                    {
                        triangles[t] = v;
                        triangles[t + 1] = v + 2;
                        triangles[t + 2] = v + 1;
                        triangles[t + 3] = v + 1;
                        triangles[t + 4] = v + 2;
                        triangles[t + 5] = v + 3;
                        t += 6;
                    }

                    v += 2;
                    point += direction * (length / Segments);
                    heading += curl * (length / Segments);
                }
            }

            var mesh = new Mesh { name = name };
            mesh.vertices = vertices;
            mesh.normals = normals;
            mesh.triangles = triangles;
            mesh.RecalculateBounds();
            return mesh;
        }

        private void SetVisible(bool visible)
        {
            foreach (var clump in _clumps)
            {
                if (clump != null && clump.TryGetComponent<MeshRenderer>(out var renderer))
                {
                    renderer.enabled = visible;
                }
            }
        }

        private static float Range(System.Random random, float min, float max) => min + ((float)random.NextDouble() * (max - min));
    }
}
