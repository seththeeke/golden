using System;
using Golden.Core.Ids;
using Golden.Core.Services;
using Golden.Core.Session;
using UnityEngine;
using UnityEngine.Rendering;

namespace Golden.Presentation.Hair
{
    /// <summary>A baked fur drape over a piece of furniture that thins tuft by tuft with a <c>DRAPE</c> zone's remaining hair (docs/specs/14-furniture.md rule 3.3).</summary>
    /// <remarks>Sits on the zone object. The mesh is settled and covered in the Editor by <see cref="DrapeCloth"/> and <see cref="DrapeFur"/>; at run time nothing simulates, and the drawn index count changes only when the shown tuft count does.</remarks>
    public sealed class HairDrapeVisual : MonoBehaviour, IGameRootConsumer
    {
        private const string LogCategory = "Hair";

        [SerializeField] private string zoneId = "";
        [SerializeField] private HairVisualConfig? config;
        [SerializeField] private Mesh? drapeMesh;
        [SerializeField] private int tuftCount;
        [SerializeField] private Material? furMaterial;

        private GameSession? _session;
        private ZoneId _zone;
        private float _displayed;
        private Mesh? _mesh;
        private MeshRenderer? _renderer;
        private int _shown = -1;

        /// <summary>The fraction of the zone's hair the drape currently shows, eased toward the actual fraction.</summary>
        public float DisplayedFraction => _displayed;

        /// <summary>The tufts in the full drape.</summary>
        public int TuftCount => tuftCount;

        /// <summary>The tufts drawn now: <c>ceil(TuftCount x displayed)</c>, or 0 while hidden.</summary>
        public int ShownTufts => Mathf.Max(0, _shown);

        /// <summary>The index count the drape draws; for tests.</summary>
        internal int DrawnIndices => _mesh == null ? 0 : (int)_mesh.GetSubMesh(0).indexCount;

        /// <summary>True while the drape draws.</summary>
        public bool IsShown => _renderer != null && _renderer.enabled;

        /// <inheritdoc/>
        public void Bind(GameSession session)
        {
            if (config == null)
            {
                session.Services.Log.Error(LogCategory, $"{name}.{nameof(HairDrapeVisual)}.config is not set");
                return;
            }

            if (drapeMesh == null)
            {
                session.Services.Log.Error(LogCategory, $"{name}.{nameof(HairDrapeVisual)}.drapeMesh is not set");
                return;
            }

            try
            {
                _zone = new ZoneId(zoneId);
            }
            catch (ArgumentException exception)
            {
                session.Services.Log.Error(LogCategory, $"{name}.{nameof(HairDrapeVisual)}.zoneId: {exception.Message}");
                return;
            }

            if (!session.Definition.Level.Zones.TryGet(_zone, out var zone))
            {
                session.Services.Log.Error(LogCategory, $"{name}.{nameof(HairDrapeVisual)}.zoneId: no zone {zoneId}");
                return;
            }

            Room = zone.RoomId.Value;

            _session = session;
            if (_renderer == null)
            {
                Build(drapeMesh);
            }

            _displayed = Actual();
            HairField.For(gameObject).RegisterSheet(this);
            Apply();
        }

        /// <summary>Sets the serialized fields; for tests and Editor tooling.</summary>
        [SerializeField] private Mesh? sheetMesh;
        private readonly Vector4[] _bites = new Vector4[HairField.MaxBites];
        private readonly float[] _depths = new float[HairField.MaxBites];
        private int _nextBite;

        /// <summary>The settled cloth the field grows shell fur on (docs/specs/28-hair-at-scale.md rule 3.5), or null for none.</summary>
        public Mesh? SheetMesh => sheetMesh;

        /// <summary>The deepest bite in the drape's fur, for tests.</summary>
        public float DeepestBite => Mathf.Max(Mathf.Max(_depths[0], _depths[1]), Mathf.Max(_depths[2], _depths[3]));

        internal HairVisualConfig? Config => config;

        /// <summary>Changes whenever the tufts shown change, so the strands' roots are sent again.</summary>
        internal int ShownVersion { get; private set; }

        /// <summary>Counts the drape's refills: its strands grow back in place when it changes.</summary>
        internal uint Generation { get; private set; } = 1u;

        private Vector3[]? _rootNormals;

        /// <summary>Each tuft's root and the cloth's normal there, the normal's w 1 while the tuft shows, for the strands (docs/specs/28-hair-at-scale.md rule 3.6.2): two float4 per tuft in tuft order.</summary>
        internal Vector4[] StrandRoots(int count)
        {
            var data = new Vector4[count * 2];
            if (_roots == null || _slots == null)
            {
                return data;
            }

            _rootNormals ??= RootNormals();
            var shown = new bool[tuftCount];
            for (var i = 0; i < _shown && i < _slots.Length; i++)
            {
                shown[_slots[i]] = true;
            }

            for (var t = 0; t < count && t < _roots.Length; t++)
            {
                var n = _rootNormals[t];
                data[t * 2] = _roots[t];
                data[(t * 2) + 1] = new Vector4(n.x, n.y, n.z, shown[t] ? 1f : 0f);
            }

            return data;
        }

        /// <summary>The cloth's normal under each tuft's root: that of the nearest sheet vertex.</summary>
        private Vector3[] RootNormals()
        {
            var normals = new Vector3[_roots!.Length];
            var sheet = sheetMesh;
            if (sheet == null || !sheet.isReadable)
            {
                for (var t = 0; t < normals.Length; t++)
                {
                    normals[t] = Vector3.up;
                }

                return normals;
            }

            var vertices = sheet.vertices;
            var sheetNormals = sheet.normals;
            // A sample of the sheet's vertices is close enough, and keeps this to a few million steps.
            var stride = Mathf.Max(1, vertices.Length / 1500);
            for (var t = 0; t < normals.Length; t++)
            {
                var best = float.MaxValue;
                var normal = Vector3.up;
                for (var v = 0; v < vertices.Length; v += stride)
                {
                    var d = (vertices[v] - _roots[t]).sqrMagnitude;
                    if (d < best)
                    {
                        best = d;
                        normal = sheetNormals[v];
                    }
                }

                normals[t] = normal;
            }

            return normals;
        }

        /// <summary>The id of the room the drape lies in.</summary>
        public string Room { get; private set; } = "";

        /// <summary>Sets the sheet mesh; for tests and Editor tooling.</summary>
        internal void ConfigureSheet(Mesh? sheet)
        {
            sheetMesh = sheet;
        }

        /// <summary>The drape's shell instance: the sheet is baked in world space, so its matrices are identity; its fur's height follows the hair it shows.</summary>
        internal HairField.Instance SheetInstance(float layer, int shells) => new HairField.Instance
        {
            ObjectToWorld = Matrix4x4.identity,
            WorldToObject = Matrix4x4.identity,
            Data = new Vector4(layer, 0f, shells, Mathf.Max(0.05f, _displayed)),
            Bite0 = _bites[0],
            Bite1 = _bites[1],
            Bite2 = _bites[2],
            Bite3 = _bites[3],
            Depths = new Vector4(_depths[0], _depths[1], _depths[2], _depths[3]),
        };

        /// <summary>A world-space bite where a tuft left, deepening the nearest one.</summary>
        private void Bite(Vector3 point)
        {
            for (var i = 0; i < _bites.Length; i++)
            {
                if (_bites[i].w > 0f && Vector3.Distance(point, _bites[i]) < 0.3f)
                {
                    _depths[i] = Mathf.Min(1f, _depths[i] + 0.06f);
                    return;
                }
            }

            _bites[_nextBite] = new Vector4(point.x, point.y, point.z, 0.4f);
            _depths[_nextBite] = 0.06f;
            _nextBite = (_nextBite + 1) % _bites.Length;
        }

        internal void Configure(string zoneId, HairVisualConfig config, Mesh? drapeMesh, int tuftCount, Material? furMaterial)
        {
            this.zoneId = zoneId;
            this.config = config;
            this.drapeMesh = drapeMesh;
            this.tuftCount = tuftCount;
            this.furMaterial = furMaterial;
        }

        private void Build(Mesh source)
        {
            var drape = new GameObject("Drape");
            drape.layer = gameObject.layer;
            drape.transform.SetParent(transform, false);
            drape.transform.SetPositionAndRotation(Vector3.zero, Quaternion.identity);
            drape.transform.localScale = Vector3.one;

            // The baked mesh is in world space; a copy keeps the asset untouched when the drawn count changes.
            _mesh = Instantiate(source);
            _mesh.name = source.name;
            _indices = _mesh.GetIndices(0);
            var vertices = _mesh.vertices;
            _roots = new Vector3[tuftCount];
            for (var t = 0; t < tuftCount && (t * DrapeFur.VerticesPerTuft) < vertices.Length; t++)
            {
                _roots[t] = vertices[t * DrapeFur.VerticesPerTuft];
            }

            _slots = new int[tuftCount];
            for (var t = 0; t < tuftCount; t++)
            {
                _slots[t] = t;
            }
            drape.AddComponent<MeshFilter>().sharedMesh = _mesh;
            _renderer = drape.AddComponent<MeshRenderer>();
            _renderer.sharedMaterial = furMaterial;
            _renderer.shadowCastingMode = ShadowCastingMode.On;
            _renderer.receiveShadows = true;
            _shown = -1;
        }

        private float Actual() => _session == null ? 0f : (float)_session.Hair.RemainingFraction(_zone);

        private void Update()
        {
            if (_session == null || config == null)
            {
                return;
            }

            if (HairField.TryNearest(transform.position, out var seen))
            {
                _lastPull = seen;
                _lastPullTime = Time.time;
            }

            _displayed = HairEase.Step(_displayed, Actual(), config.EaseRate, Time.deltaTime);
            Apply();
        }

        private void Apply()
        {
            if (_renderer == null || _mesh == null)
            {
                return;
            }

            var visible = enabled && _displayed >= HairEase.HiddenBelow;
            _renderer.enabled = visible;
            // Where the GPU simulates strands, they and the cloth's shell fur are the drape's hair; the cards draw only without them.
            _renderer.forceRenderingOff = HairField.TryFor(gameObject, out var owner) && owner.SimulatesStrands;
            var shown = visible ? Mathf.Min(tuftCount, Mathf.CeilToInt(tuftCount * _displayed)) : 0;
            if (shown == _shown)
            {
                return;
            }

            if (shown > _shown && _shown >= 0)
            {
                Generation++;
                for (var i = 0; i < _bites.Length; i++)
                {
                    _bites[i] = Vector4.zero;
                    _depths[i] = 0f;
                }
            }

            if (_shown > shown && _indices != null && _roots != null)
            {
                TakeNearest(_shown - shown);
            }

            _shown = shown;
            ShownVersion++;
            var bounds = _mesh.bounds;
            _mesh.SetSubMesh(0, new SubMeshDescriptor(0, shown * DrapeFur.IndicesPerTuft), MeshUpdateFlags.DontRecalculateBounds | MeshUpdateFlags.DontValidateIndices);
            _mesh.bounds = bounds;
        }

        private int[]? _indices;
        private HairField.Pull _lastPull;
        private float _lastPullTime = -1f;
        private Vector3[]? _roots;
        private int[]? _slots;

        /// <summary>Takes <paramref name="count"/> tufts from the drawn ones, those nearest the tool pulling them (docs/specs/28-hair-at-scale.md rule 3.5): each victim swaps to the end of the drawn range, so the drape clears where the tool works, and tears off as a fur chunk.</summary>
        private void TakeNearest(int count)
        {
            var indices = _indices!;
            var roots = _roots!;
            var slots = _slots!;
            // The displayed count eases behind the hair taken, so the last pull stands for 2 s after the tool lets go.
            var pulled = HairField.TryNearest(transform.position, out var pull);
            if (pulled)
            {
                _lastPull = pull;
                _lastPullTime = Time.time;
            }
            else if (_lastPullTime > 0f && Time.time - _lastPullTime < 2f)
            {
                pull = _lastPull;
                pulled = true;
            }
            var field = HairField.For(gameObject);
            var drawn = _shown;
            for (var n = 0; n < count && drawn > 0; n++)
            {
                var victim = drawn - 1;
                if (pulled)
                {
                    var best = float.MaxValue;
                    for (var i = 0; i < drawn; i++)
                    {
                        var d = (roots[slots[i]] - pull.Point).sqrMagnitude;
                        if (d < best)
                        {
                            best = d;
                            victim = i;
                        }
                    }
                }

                var last = drawn - 1;
                if (victim != last)
                {
                    for (var k = 0; k < DrapeFur.IndicesPerTuft; k++)
                    {
                        (indices[(victim * DrapeFur.IndicesPerTuft) + k], indices[(last * DrapeFur.IndicesPerTuft) + k]) = (indices[(last * DrapeFur.IndicesPerTuft) + k], indices[(victim * DrapeFur.IndicesPerTuft) + k]);
                    }

                    (slots[victim], slots[last]) = (slots[last], slots[victim]);
                }

                Bite(roots[slots[last]]);
                if (n < 6 && config != null && !field.HoldsStrands(this))
                {
                    field.EmitAt(roots[slots[last]], 0.06f, 1, config, pulled ? pull : (HairField.Pull?)null);
                }

                drawn--;
            }

            _mesh!.SetIndices(indices, MeshTopology.Triangles, 0, false);
        }

        private void OnEnable() => Apply();

        private void OnDisable()
        {
            if (_renderer != null)
            {
                _renderer.enabled = false;
            }
        }

        private void OnDestroy()
        {
            if (HairField.TryFor(gameObject, out var field))
            {
                field.UnregisterSheet(this);
            }
        }
    }
}