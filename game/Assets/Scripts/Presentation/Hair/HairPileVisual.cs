using System;
using Golden.Core.Ids;
using Golden.Core.Services;
using Golden.Core.Session;
using Golden.Core.Util;
using UnityEngine;

namespace Golden.Presentation.Hair
{
    /// <summary>One hair pile (docs/specs/04-hair-world.md rule 3.8, docs/specs/28-hair-at-scale.md section 3): it holds no renderers; the scene's <see cref="HairField"/> draws it. It eases its displayed fraction toward the zone's, picks its model by the hair it shows, sizes its footprint, and keeps up to four bites where hair was taken.</summary>
    public sealed class HairPileVisual : MonoBehaviour, IGameRootConsumer
    {
        private const string LogCategory = "Hair";
        private const double FullTurnDegrees = 360.0;

        /// <summary>The share of the footprint that stays however little hair is left: bites, not shrinking, show most of what was taken.</summary>
        public const float FootprintFloor = 0.45f;

        [SerializeField] private string zoneId = "";
        [SerializeField] private HairVisualConfig? config;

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
            _radius = (float)zone.RadiusMeters;
            _initialHair = (float)zone.InitialHair;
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

        /// <summary>The pile's instance for the field: <paramref name="matrix"/>, its shell layer and count, and its bites in the part's space.</summary>
        internal HairField.Instance Instance(Matrix4x4 matrix, Matrix4x4 inverse, float layer, int shells)
        {
            return new HairField.Instance
            {
                ObjectToWorld = matrix,
                WorldToObject = inverse,
                Data = new Vector4(layer, StableHash.Fnv1a32(zoneId) % 997, shells, 0f),
                Bite0 = _bites[0],
                Bite1 = _bites[1],
                Bite2 = _bites[2],
                Bite3 = _bites[3],
                Depths = new Vector4(_depths[0], _depths[1], _depths[2], _depths[3]),
            };
        }

        private float Actual() => _session == null ? 0f : (float)_session.Hair.RemainingFraction(_zone);

        private void Update()
        {
            if (_session == null || config == null)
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
                else if (actual > _lastActual + 1e-4f)
                {
                    ClearBites();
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
            var visible = enabled && _session != null && config != null && _displayed >= HairEase.HiddenBelow;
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
