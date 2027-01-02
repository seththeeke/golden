using UnityEngine;
using UnityEngine.Rendering;

namespace Golden.Presentation.House
{
    /// <summary>
    /// The pool's water surface (docs/specs/23-house-graybox.md rule 3.26.2): a grid mesh over the water rectangle whose heights follow
    /// a damped height-field wave simulation stepped on the CPU at a fixed rate, kept moving by random drips and a slow wind ripple.
    /// </summary>
    /// <remarks>
    /// Visual only: it holds no collider, reads nothing from the simulation, and only the floating hair on it reads it. The surface lies in the object's
    /// local xz plane, centered on its origin. Every buffer is allocated once when the mesh is built, so a frame allocates nothing.
    /// </remarks>
    [RequireComponent(typeof(MeshFilter))]
    public sealed class PoolWater : MonoBehaviour
    {
        /// <summary>The most grid points along the water's length (local x).</summary>
        public const int MaxColumns = 96;

        /// <summary>The most grid points across the water's width (local z).</summary>
        public const int MaxRows = 64;

        private const float StepSeconds = 1f / 60f;
        private const int MaxStepsPerFrame = 4;

        // The explicit wave step is stable while the two Courant terms sum to at most one half.
        private const float MaxCourant = 0.45f;
        private const int DisturbRadius = 2;
        private const float BoundsMargin = 0.05f;

        [SerializeField] private Vector2 size = new Vector2(8f, 4.5f);
        [SerializeField] private int columns = MaxColumns;
        [SerializeField] private int rows = 54;
        [Tooltip("How fast a ripple crosses the water, in meters per second.")]
        [SerializeField] private float waveSpeed = 0.9f;
        [Tooltip("The share of a ripple's motion lost per second.")]
        [SerializeField] private float damping = 0.5f;
        [Tooltip("The mean number of drips per second.")]
        [SerializeField] private float dripsPerSecond = 1.2f;
        [SerializeField] private float dripStrength = 0.012f;
        [SerializeField] private float windAmplitude = 0.004f;
        [SerializeField] private float windWavelength = 1.6f;
        [SerializeField] private float windSpeed = 0.35f;
        [Tooltip("The highest the field rises or falls from rest, in meters.")]
        [SerializeField] private float maxHeight = 0.12f;
        [SerializeField] private int seed = 1;

        private float[] _current = System.Array.Empty<float>();
        private float[] _previous = System.Array.Empty<float>();
        private Vector3[] _vertices = System.Array.Empty<Vector3>();
        private Vector3[] _normals = System.Array.Empty<Vector3>();
        private Mesh? _mesh;
        private int _columns;
        private int _rows;
        private float _dx;
        private float _dz;
        private float _accumulator;
        private float _dripTimer;
        private float _seconds;
        private uint _random = 1u;

        /// <summary>The surface mesh, or null before the component wakes.</summary>
        internal Mesh? Surface => _mesh;

        /// <summary>The water rectangle's length (local x) and width (local z), in meters.</summary>
        internal Vector2 Size => size;

        /// <summary>The grid points along local x.</summary>
        internal int Columns => _columns;

        /// <summary>The grid points along local z.</summary>
        internal int Rows => _rows;

        /// <summary>Sets the surface's size and its tuning; for the house builder and tests. Rebuilds the mesh when it exists.</summary>
        internal void Configure(Vector2 waterSize, int gridColumns, int gridRows, float speed, float dampingPerSecond, float drips)
        {
            size = waterSize;
            columns = gridColumns;
            rows = gridRows;
            waveSpeed = speed;
            damping = dampingPerSecond;
            dripsPerSecond = drips;
            if (_mesh != null)
            {
                Build();
            }
        }

        /// <summary>
        /// Pushes the water down around <paramref name="worldPoint"/> by <paramref name="strength"/> meters at its center, falling off over
        /// two grid cells, so a ripple spreads from it. A point off the water does nothing.
        /// </summary>
        internal void Disturb(Vector3 worldPoint, float strength)
        {
            if (_mesh == null)
            {
                return;
            }

            var local = transform.InverseTransformPoint(worldPoint);
            var gx = Mathf.RoundToInt((local.x + (size.x / 2f)) / _dx);
            var gz = Mathf.RoundToInt((local.z + (size.y / 2f)) / _dz);
            if (gx < 0 || gx >= _columns || gz < 0 || gz >= _rows)
            {
                return;
            }

            for (var dz = -DisturbRadius; dz <= DisturbRadius; dz++)
            {
                for (var dx = -DisturbRadius; dx <= DisturbRadius; dx++)
                {
                    var x = gx + dx;
                    var z = gz + dz;
                    if (x < 1 || x > _columns - 2 || z < 1 || z > _rows - 2)
                    {
                        continue;
                    }

                    var weight = 1f - (Mathf.Sqrt((dx * dx) + (dz * dz)) / (DisturbRadius + 0.5f));
                    if (weight <= 0f)
                    {
                        continue;
                    }

                    Lower((z * _columns) + x, strength * weight);
                }
            }
        }

        /// <summary>The surface's displayed height, in local meters from rest, at the grid point nearest <paramref name="worldPoint"/>.</summary>
        internal float SampleHeight(Vector3 worldPoint)
        {
            if (_mesh == null)
            {
                return 0f;
            }

            var local = transform.InverseTransformPoint(worldPoint);
            var gx = Mathf.Clamp(Mathf.RoundToInt((local.x + (size.x / 2f)) / _dx), 0, _columns - 1);
            var gz = Mathf.Clamp(Mathf.RoundToInt((local.z + (size.y / 2f)) / _dz), 0, _rows - 1);
            return _vertices[(gz * _columns) + gx].y;
        }

        /// <summary>
        /// Advances the surface by <paramref name="deltaTime"/> seconds in fixed steps (at most four a call), then writes the vertices and
        /// normals into the mesh. Allocates nothing.
        /// </summary>
        internal void Simulate(float deltaTime)
        {
            if (_mesh == null)
            {
                return;
            }

            _seconds += deltaTime;
            _accumulator = Mathf.Min(_accumulator + deltaTime, StepSeconds * MaxStepsPerFrame);
            while (_accumulator >= StepSeconds)
            {
                _accumulator -= StepSeconds;
                Drip();
                Step();
            }

            WriteMesh();
        }

        private void Awake() => Build();

        private void Update() => Simulate(Time.deltaTime);

        /// <summary>Hides the water surface while presentation is hidden (docs/specs/10-hud-and-devtools.md rule 3.4.5).</summary>
        private void OnDisable() => SetVisible(false);

        /// <summary>Shows the water surface again.</summary>
        private void OnEnable() => SetVisible(true);

        private void SetVisible(bool visible)
        {
            if (TryGetComponent<MeshRenderer>(out var surface))
            {
                surface.enabled = visible;
            }
        }

        private void OnDestroy()
        {
            if (_mesh != null)
            {
                Destroy(_mesh);
                _mesh = null;
            }
        }

        /// <summary>Allocates the two height buffers, the vertex and normal arrays and the flat grid mesh.</summary>
        private void Build()
        {
            _columns = Mathf.Clamp(columns, 3, MaxColumns);
            _rows = Mathf.Clamp(rows, 3, MaxRows);
            _dx = size.x / (_columns - 1);
            _dz = size.y / (_rows - 1);
            var count = _columns * _rows;
            _current = new float[count];
            _previous = new float[count];
            _vertices = new Vector3[count];
            _normals = new Vector3[count];
            _random = unchecked(((uint)seed * 2654435761u) | 1u);
            _dripTimer = NextInterval();
            _accumulator = 0f;
            _seconds = 0f;

            for (var z = 0; z < _rows; z++)
            {
                for (var x = 0; x < _columns; x++)
                {
                    var i = (z * _columns) + x;
                    _vertices[i] = new Vector3((x * _dx) - (size.x / 2f), 0f, (z * _dz) - (size.y / 2f));
                    _normals[i] = Vector3.up;
                }
            }

            // Two triangles a cell, wound so their front faces look up (+y).
            var triangles = new int[(_columns - 1) * (_rows - 1) * 6];
            var t = 0;
            for (var z = 0; z < _rows - 1; z++)
            {
                for (var x = 0; x < _columns - 1; x++)
                {
                    var a = (z * _columns) + x;
                    var b = a + 1;
                    var c = a + _columns;
                    var d = c + 1;
                    triangles[t++] = a;
                    triangles[t++] = c;
                    triangles[t++] = b;
                    triangles[t++] = b;
                    triangles[t++] = c;
                    triangles[t++] = d;
                }
            }

            if (_mesh != null)
            {
                Destroy(_mesh);
            }

            _mesh = new Mesh { name = "PoolWaterSurface" };
            _mesh.MarkDynamic();
            _mesh.SetVertices(_vertices);
            _mesh.SetNormals(_normals);
            _mesh.SetTriangles(triangles, 0);
            _mesh.bounds = new Bounds(Vector3.zero, new Vector3(size.x, 2f * (maxHeight + windAmplitude + BoundsMargin), size.y));
            GetComponent<MeshFilter>().sharedMesh = _mesh;
        }

        /// <summary>
        /// One fixed step of the damped wave equation on the interior points: the new height is the old one, plus its velocity kept by the
        /// damping, plus the Laplacian scaled by the Courant terms, clamped. The edges stay at rest like the pool's walls.
        /// </summary>
        private void Step()
        {
            var kx = Square(waveSpeed * StepSeconds / _dx);
            var kz = Square(waveSpeed * StepSeconds / _dz);
            var sum = kx + kz;
            if (sum > MaxCourant)
            {
                kx *= MaxCourant / sum;
                kz *= MaxCourant / sum;
            }

            var keep = Mathf.Clamp01(1f - (damping * StepSeconds));
            for (var z = 1; z < _rows - 1; z++)
            {
                var row = z * _columns;
                for (var x = 1; x < _columns - 1; x++)
                {
                    var i = row + x;
                    var h = _current[i];
                    var laplacian = (kx * (_current[i - 1] + _current[i + 1] - (2f * h))) + (kz * (_current[i - _columns] + _current[i + _columns] - (2f * h)));
                    var next = h + ((h - _previous[i]) * keep) + laplacian;

                    // The previous buffer is read only at i, so it takes the next heights in place.
                    _previous[i] = Mathf.Clamp(next, -maxHeight, maxHeight);
                }
            }

            (_current, _previous) = (_previous, _current);
        }

        /// <summary>Counts down to the next drip; each falls on a random interior point with a random share of the drip strength.</summary>
        private void Drip()
        {
            _dripTimer -= StepSeconds;
            if (_dripTimer > 0f)
            {
                return;
            }

            _dripTimer = NextInterval();
            var x = 1 + (int)(NextRandom() * (_columns - 2));
            var z = 1 + (int)(NextRandom() * (_rows - 2));
            var i = (Mathf.Min(z, _rows - 2) * _columns) + Mathf.Min(x, _columns - 2);
            Lower(i, dripStrength * (0.5f + NextRandom()));
        }

        /// <summary>Lowers point <paramref name="i"/> in both buffers, so it starts from rest and springs back as a ripple.</summary>
        private void Lower(int i, float depth)
        {
            _current[i] = Mathf.Clamp(_current[i] - depth, -maxHeight, maxHeight);
            _previous[i] = Mathf.Clamp(_previous[i] - depth, -maxHeight, maxHeight);
        }

        /// <summary>Writes each vertex's height (the field plus the wind ripple) and its normal from the heights' central differences.</summary>
        private void WriteMesh()
        {
            var k = 2f * Mathf.PI / Mathf.Max(windWavelength, 0.01f);
            var phase = k * windSpeed * _seconds;
            var swell = 0.7f + (0.3f * Mathf.Sin(0.37f * _seconds));
            for (var z = 0; z < _rows; z++)
            {
                var row = z * _columns;
                for (var x = 0; x < _columns; x++)
                {
                    var i = row + x;
                    var v = _vertices[i];
                    var along = (v.x * 0.8f) + (v.z * 0.6f);
                    var across = (v.z * 0.8f) - (v.x * 0.6f);
                    var wind = windAmplitude * swell * ((0.7f * Mathf.Sin((k * along) - phase)) + (0.3f * Mathf.Sin((1.7f * k * across) - (0.6f * phase))));
                    v.y = _current[i] + wind;
                    _vertices[i] = v;
                }
            }

            for (var z = 0; z < _rows; z++)
            {
                var down = Mathf.Max(z - 1, 0);
                var up = Mathf.Min(z + 1, _rows - 1);
                var spanZ = (up - down) * _dz;
                for (var x = 0; x < _columns; x++)
                {
                    var left = Mathf.Max(x - 1, 0);
                    var right = Mathf.Min(x + 1, _columns - 1);
                    var slopeX = (_vertices[(z * _columns) + right].y - _vertices[(z * _columns) + left].y) / ((right - left) * _dx);
                    var slopeZ = (_vertices[(up * _columns) + x].y - _vertices[(down * _columns) + x].y) / spanZ;
                    _normals[(z * _columns) + x] = new Vector3(-slopeX, 1f, -slopeZ).normalized;
                }
            }

            _mesh!.SetVertices(_vertices, 0, _vertices.Length, MeshUpdateFlags.DontRecalculateBounds);
            _mesh.SetNormals(_normals, 0, _normals.Length, MeshUpdateFlags.DontRecalculateBounds);
        }

        /// <summary>The seconds until the next drip: between a half and one and a half of the mean interval.</summary>
        private float NextInterval() => (0.5f + NextRandom()) / Mathf.Max(dripsPerSecond, 0.01f);

        /// <summary>A xorshift draw in [0, 1); allocation-free and repeatable from the seed.</summary>
        private float NextRandom()
        {
            _random ^= _random << 13;
            _random ^= _random >> 17;
            _random ^= _random << 5;
            return (_random & 0xFFFFFF) / 16777216f;
        }

        private static float Square(float value) => value * value;
    }
}
