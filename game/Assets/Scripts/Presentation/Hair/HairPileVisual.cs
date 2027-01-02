using System;
using Golden.Core.Ids;
using Golden.Core.Services;
using Golden.Core.Session;
using Golden.Core.Util;
using UnityEngine;

namespace Golden.Presentation.Hair
{
    /// <summary>One hair pile (docs/specs/04-hair-world.md rule 3.8, docs/specs/28-hair-at-scale.md section 3): it holds no renderers; the scene's <see cref="HairField"/> draws it. It eases its displayed fraction toward the zone's, picks its model by the hair it shows, sizes its footprint, and keeps up to four bites where hair was taken.</summary>
    public sealed class HairPileVisual : MonoBehaviour, IGameRootConsumer, Golden.Core.Hair.IHairHeapTop
    {
        private const string LogCategory = "Hair";
        private const double FullTurnDegrees = 360.0;

        /// <summary>The share of the footprint that stays however little hair is left: bites, not shrinking, show most of what was taken.</summary>
        public const float FootprintFloor = 0.45f;

        /// <summary>The heap's height against its model's (docs/specs/28-hair-at-scale.md rule 3.2.1).</summary>
        public const float HeapFlattening = 0.7f;

        [SerializeField] private string zoneId = "";
        [SerializeField] private HairVisualConfig? config;
        [Tooltip("How wet the heap is, 0 dry to 1 soaked (docs/specs/30-room-hair.md rule 3.12.1): darker, glossier, flatter fur.")]
        [SerializeField, Range(0f, 1f)] private float wetness;

        private readonly Vector4[] _bites = new Vector4[HairField.MaxBites];
        private readonly float[] _depths = new float[HairField.MaxBites];
        private GameSession? _session;
        private HairField? _field;
        private ZoneId _zone;
        private float _radius;
        private float _initialHair;
        private float _displayed;
        private float _lastActual = -1f;
        private float _removed;
        private float _yaw;
        private int _shown = -1;
        private int _nextBite;
        private float[] _tierHeights = Array.Empty<float>();
        private uint _seed;
        private float _lumpiness;
        private float _normalization = 1f;
        private Func<float>? _external;
        private bool _growing;

        /// <summary>The id of the room the pile lies in.</summary>
        public string Room { get; private set; } = "";

        /// <summary>Counts the pile's refills: strands grow back in place when it changes.</summary>
        public uint Generation { get; private set; } = 1u;

        /// <summary>The heap's height in model units, easing with the hair shown from one model's height to the next, so the pile never jumps between shapes (docs/specs/28-hair-at-scale.md rule 3.2.1).</summary>
        public float HeapHeight
        {
            get
            {
                if (config == null || _tierHeights.Length == 0)
                {
                    return 0f;
                }

                var hair = _displayed * _initialHair;
                var models = config.PileModels;
                var below = 0f;
                var belowHeight = _tierHeights[0] * 0.3f;
                for (var i = 0; i < models.Count; i++)
                {
                    if (hair <= models[i].MaxHair)
                    {
                        var t = Mathf.InverseLerp(below, models[i].MaxHair, hair);
                        return Mathf.Lerp(belowHeight, _tierHeights[i], t) * Sinking;
                    }

                    below = models[i].MaxHair;
                    belowHeight = _tierHeights[i];
                }

                return _tierHeights[_tierHeights.Length - 1] * Sinking;
            }
        }

        /// <summary>A pile settles as it empties: 0.6 of its height when nearly bare, all of it when full. A pile packed denser than the reference stands taller, up to <see cref="HairVisualConfig.MaxHeapMeters"/> at its peak.</summary>
        private float Sinking
        {
            get
            {
                var settle = 0.6f + (0.4f * Mathf.Sqrt(Mathf.Clamp01(_displayed)));
                if (config == null || _radius <= 0f || config.HeapReferenceDensity <= 0f)
                {
                    return settle;
                }

                var density = _initialHair / (Mathf.PI * _radius * _radius);
                var taller = Mathf.Pow(Mathf.Max(1f, density / config.HeapReferenceDensity), config.HeapDensityExponent);
                var tallest = config.MaxHeapMeters / Mathf.Max(0.01f, FootprintRadius * _tierHeights[_tierHeights.Length - 1]);
                return settle * Mathf.Min(taller, Mathf.Max(1f, tallest));
            }
        }

        /// <summary>The heap's peak above the floor, in meters.</summary>
        public float TopMeters => transform.position.y + (HeapHeight * FootprintRadius * transform.lossyScale.y);

        /// <summary>The heap's shape for the shaders (HairHeap.hlsl): height, seed, lumpiness, normalization.</summary>
        internal Vector4 Heap => new Vector4(Visible ? HeapHeight : 0f, _seed % 65521u, _lumpiness, _normalization);

        /// <summary>The fraction of the zone's hair the pile shows, easing toward the actual one.</summary>
        public float DisplayedFraction => _displayed;

        /// <summary>The name of the model the pile shows, or empty when hidden.</summary>
        public string ShownModel => ShownPrefab != null ? ShownPrefab.name : "";

        /// <summary>The model prefab the field draws for this pile, or null when hidden.</summary>
        public GameObject? ShownPrefab => _shown < 0 || config == null ? null : config.PileModels[_shown].Model;

        /// <summary>The pile's radius on the floor: the zone's at full hair, shrinking to <see cref="FootprintFloor"/> of it with the square root of the hair shown (docs/specs/28-hair-at-scale.md rule 3.3.4).</summary>
        public float FootprintRadius => _radius * (FootprintFloor + ((1f - FootprintFloor) * Mathf.Sqrt(Mathf.Max(0f, _displayed))));

        /// <summary>The pile models it chooses among.</summary>
        public int ModelCount => config == null ? 0 : config.PileModels.Count;

        /// <summary>True while the field draws the pile.</summary>
        public bool Visible => _shown >= 0;

        /// <summary>The depth of each bite, 0 to 1, for tests.</summary>
        public float BiteDepth(int index) => _depths[index];

        /// <summary>The deepest bite, for tests.</summary>
        public float DeepestBite => Mathf.Max(Mathf.Max(_depths[0], _depths[1]), Mathf.Max(_depths[2], _depths[3]));

        internal HairVisualConfig? Config => config;

        internal float InitialHair => _initialHair;

        /// <inheritdoc/>
        public void Bind(GameSession session)
        {
            if (config == null)
            {
                session.Services.Log.Error(LogCategory, $"{name}.{nameof(HairPileVisual)}.config is not set");
                return;
            }

            try
            {
                _zone = new ZoneId(zoneId);
            }
            catch (ArgumentException exception)
            {
                session.Services.Log.Error(LogCategory, $"{name}.{nameof(HairPileVisual)}.zoneId: {exception.Message}");
                return;
            }

            if (!session.Definition.Level.Zones.TryGet(_zone, out var zone))
            {
                session.Services.Log.Error(LogCategory, $"{name}.{nameof(HairPileVisual)}.zoneId: no zone {zoneId}");
                return;
            }

            _session = session;
            Setup(zone.RoomId.Value, (float)zone.RadiusMeters, (float)zone.InitialHair);
        }

        /// <summary>Binds the pile to hair that is not a level zone, such as the boss's (docs/specs/31-goldie-art.md rule 3.4.1): <paramref name="fraction"/> gives the hair shown, 0 to 1; a <paramref name="growing"/> pile's rising hair is growth, not a refill.</summary>
        internal void BindExternal(HairVisualConfig visuals, string id, string room, float radius, float fullHair, Func<float> fraction, bool growing)
        {
            config = visuals;
            zoneId = id;
            _external = fraction;
            _growing = growing;
            Setup(room, radius, fullHair);
        }

        private void Setup(string room, float radius, float initialHair)
        {
            Room = room;
            _seed = unchecked((uint)StableHash.Fnv1a32(zoneId));
            _lumpiness = 0.6f + (0.4f * HairHeap.Rand(_seed, 40u));
            _normalization = HairHeap.Normalization(_seed % 65521u, _lumpiness);
            _tierHeights = new float[config!.PileModels.Count];
            for (var i = 0; i < _tierHeights.Length; i++)
            {
                // Each model stands at least as tall as the one below it.
                _tierHeights[i] = Mathf.Max(TierHeight(config.PileModels[i].Model), i > 0 ? _tierHeights[i - 1] : 0f);
            }

            _radius = radius;
            _initialHair = initialHair;
            _yaw = (float)(new SeededRandom(StableHash.Fnv1a32(zoneId)).NextDouble() * FullTurnDegrees);
            _displayed = Actual();
            _lastActual = _displayed;
            ClearBites();
            _field = HairField.For(gameObject);
            _field.Register(this);
            Apply();
        }

        internal void Configure(string zoneId, HairVisualConfig config)
        {
            this.zoneId = zoneId;
            this.config = config;
        }

        /// <summary>The hair fraction taken since the last call; a refill clears the bites.</summary>
        internal float TakeRemoved()
        {
            var taken = _removed;
            _removed = 0f;
            return taken;
        }

        /// <summary>Deepens the bite near <paramref name="center"/> (model space), or starts one; a bite eaten to the floor spills into a new one beside it, so a pile is eaten away from the side facing the tool.</summary>
        internal void AddBite(Vector3 center, float radius, float depth)
        {
            var best = -1;
            var bestDistance = float.MaxValue;
            for (var i = 0; i < _bites.Length; i++)
            {
                if (_bites[i].w <= 0f)
                {
                    continue;
                }

                var d = Vector3.Distance(center, _bites[i]);
                if (d < radius * 0.8f && d < bestDistance && _depths[i] < 1f)
                {
                    best = i;
                    bestDistance = d;
                }
            }

            if (best < 0)
            {
                best = _nextBite;
                _nextBite = (_nextBite + 1) % _bites.Length;
                var turn = Quaternion.Euler(0f, 38f * (best % 2 == 0 ? best : -best), 0f);
                var placed = _depths[best] >= 1f || _bites[best].w <= 0f ? center : turn * center;
                _bites[best] = new Vector4(placed.x, placed.y, placed.z, radius);
                _depths[best] = 0f;
            }

            _depths[best] = Mathf.Min(1f, _depths[best] + depth);
        }

        /// <summary>World point <paramref name="world"/> in the shown model's space.</summary>
        internal Vector3 ModelSpace(Vector3 world) => ModelMatrix(Matrix4x4.identity).inverse.MultiplyPoint3x4(world);

        /// <summary>Model-space point <paramref name="model"/> in the world.</summary>
        internal Vector3 WorldFromModel(Vector3 model) => ModelMatrix(Matrix4x4.identity).MultiplyPoint3x4(model);

        /// <summary>The shown model's matrix: the zone's pose, the pile's yaw, its footprint scale, then the part's offset in the model.</summary>
        internal Matrix4x4 ModelMatrix(Matrix4x4 part) =>
            transform.localToWorldMatrix * Matrix4x4.TRS(Vector3.zero, Quaternion.Euler(0f, _yaw, 0f), Vector3.one * FootprintRadius) * part;

        /// <summary>How wet the heap is, 0 to 1.</summary>
        internal float Wetness => wetness;

        /// <summary>Sets how wet the heap is, clamped to 0 to 1; for builders.</summary>
        internal void SetWetness(float value) => wetness = Mathf.Clamp01(value);

        /// <summary>The pile's instance for the field: <paramref name="matrix"/>, its shell layer and count, and its bites in the part's space.</summary>
        internal HairField.Instance Instance(Matrix4x4 matrix, Matrix4x4 inverse, float layer, int shells)
        {
            return new HairField.Instance
            {
                ObjectToWorld = matrix,
                WorldToObject = inverse,
                Data = new Vector4(layer, wetness, shells, 0f),
                Bite0 = _bites[0],
                Bite1 = _bites[1],
                Bite2 = _bites[2],
                Bite3 = _bites[3],
                Depths = new Vector4(_depths[0], _depths[1], _depths[2], _depths[3]),
                Heap = Heap,
            };
        }

        /// <summary>A pile model's height in model units: the top of its envelope, or of its tallest mesh when it has none.</summary>
        private static float TierHeight(GameObject? model)
        {
            if (model == null)
            {
                return 0.6f;
            }

            var top = 0f;
            var filters = model.GetComponentsInChildren<MeshFilter>(true);
            var shell = System.Array.Find(filters, f => f.name == "Shell");
            foreach (var filter in shell != null ? new[] { shell } : filters)
            {
                if (filter.sharedMesh != null)
                {
                    top = Mathf.Max(top, (model.transform.worldToLocalMatrix * filter.transform.localToWorldMatrix).MultiplyPoint3x4(filter.sharedMesh.bounds.max).y);
                }
            }

            // A heap of shed fur lies lower than the clumped models stood.
            return (top > 0f ? top : 0.6f) * HeapFlattening;
        }

        private float Actual() => _external != null ? Mathf.Clamp01(_external()) : _session == null ? 0f : (float)_session.Hair.RemainingFraction(_zone);

        private void Update()
        {
            if ((_session == null && _external == null) || config == null)
            {
                return;
            }

            var actual = Actual();
            if (_lastActual >= 0f)
            {
                if (actual < _lastActual)
                {
                    _removed += _lastActual - actual;
                }
                else if (actual > _lastActual + 1e-4f && !_growing)
                {
                    ClearBites();
                    Generation++;
                }
            }

            _lastActual = actual;
            _displayed = HairEase.Step(_displayed, actual, config.EaseRate, Time.deltaTime);
            Apply();
        }

        private void ClearBites()
        {
            for (var i = 0; i < _bites.Length; i++)
            {
                _bites[i] = Vector4.zero;
                _depths[i] = 0f;
            }

            _nextBite = 0;
            _removed = 0f;
        }

        private int ModelFor(float hair)
        {
            var models = config!.PileModels;
            for (var i = 0; i < models.Count; i++)
            {
                if (hair <= models[i].MaxHair)
                {
                    return i;
                }
            }

            return models.Count - 1;
        }

        private void Apply()
        {
            var visible = enabled && (_session != null || _external != null) && config != null && _displayed >= HairEase.HiddenBelow;
            _shown = visible ? ModelFor(_displayed * _initialHair) : -1;
        }

        private void OnEnable() => Apply();

        private void OnDisable() => _shown = -1;

        private void OnDestroy()
        {
            if (_field != null)
            {
                _field.Unregister(this);
            }
        }
    }
}
