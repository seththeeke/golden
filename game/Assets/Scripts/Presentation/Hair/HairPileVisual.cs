using System;
using Golden.Core.Ids;
using Golden.Core.Services;
using Golden.Core.Session;
using Golden.Core.Util;
using UnityEngine;

namespace Golden.Presentation.Hair
{
    /// <summary>A golden mound and clumps sized by a <c>PILE</c> zone's remaining hair (docs/specs/04-hair-world.md rules 3.8.1 to 3.8.3, 3.8.5).</summary>
    /// <remarks>Sits on the zone object, whose position is the zone center. The primitives are built on <see cref="Bind"/>, because their size and clump spread come from the zone definition.</remarks>
    public sealed class HairPileVisual : MonoBehaviour, IGameRootConsumer
    {
        private const string LogCategory = "Hair";
        private const float ClumpWidth = 0.12f;
        private const float ClumpHeight = 0.06f;
        private const float ClumpSpread = 0.95f;
        private const float MinFootprint = 0.35f;
        private const float FootprintGrowth = 0.65f;

        [SerializeField] private string zoneId = "";
        [SerializeField] private HairVisualConfig? config;
        [SerializeField] private Material? hairMaterial;

        private GameSession? _session;
        private ZoneId _zone;
        private float _radius;
        private float _displayed;
        private MeshRenderer? _mound;
        private MeshRenderer[] _clumps = Array.Empty<MeshRenderer>();

        /// <summary>The fraction of the zone's hair the pile currently shows, eased toward the actual fraction.</summary>
        public float DisplayedFraction => _displayed;

        /// <summary>The mound's height above the floor in meters; for tests.</summary>
        public float MoundHeight => _mound == null ? 0f : _mound.transform.localScale.y / 2f;

        /// <summary>The number of clumps currently drawn; for tests.</summary>
        public int VisibleClumpCount
        {
            get
            {
                var count = 0;
                for (var i = 0; i < _clumps.Length; i++)
                {
                    if (_clumps[i].enabled)
                    {
                        count++;
                    }
                }

                return count;
            }
        }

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
            if (_mound == null)
            {
                Build(config);
            }

            _displayed = Actual();
            Apply();
        }

        /// <summary>Sets the serialized fields; for tests and Editor tooling.</summary>
        internal void Configure(string zoneId, HairVisualConfig config, Material? hairMaterial)
        {
            this.zoneId = zoneId;
            this.config = config;
            this.hairMaterial = hairMaterial;
        }

        private void Build(HairVisualConfig visuals)
        {
            _mound = PrimitiveFactory.Create(PrimitiveType.Sphere, "PileMound", transform, hairMaterial, true);
            _mound.transform.localPosition = Vector3.zero;

            var count = Mathf.Max(0, visuals.ClumpCount);
            _clumps = new MeshRenderer[count];
            var random = new SeededRandom(StableHash.Fnv1a32(zoneId));
            for (var i = 0; i < count; i++)
            {
                var angle = 2.0 * Math.PI * random.NextDouble();
                var distance = ClumpSpread * _radius * Math.Sqrt(random.NextDouble());
                var clump = PrimitiveFactory.Create(PrimitiveType.Cube, $"PileClump{i:00}", transform, hairMaterial, true);
                clump.transform.localPosition = new Vector3((float)(Math.Cos(angle) * distance), ClumpHeight / 2f, (float)(Math.Sin(angle) * distance));
                clump.transform.localScale = new Vector3(ClumpWidth, ClumpHeight, ClumpWidth);
                _clumps[i] = clump;
            }
        }

        private float Actual() => _session == null ? 0f : (float)_session.Hair.RemainingFraction(_zone);

        private void Update()
        {
            if (_session == null || config == null)
            {
                return;
            }

            _displayed = HairEase.Step(_displayed, Actual(), config.EaseRate, Time.deltaTime);
            Apply();
        }

        private void Apply()
        {
            if (_mound == null || config == null)
            {
                return;
            }

            var visible = enabled && _displayed >= HairEase.HiddenBelow;
            var height = config.PileHeightPerRadius * _radius * _displayed;
            var footprint = _radius * (MinFootprint + (FootprintGrowth * Mathf.Sqrt(Mathf.Max(0f, _displayed))));
            _mound.transform.localScale = new Vector3(2f * footprint, 2f * height, 2f * footprint);
            _mound.enabled = visible;
            for (var i = 0; i < _clumps.Length; i++)
            {
                _clumps[i].enabled = visible && _displayed >= (i + 1f) / (_clumps.Length + 1f);
            }
        }

        private void OnEnable() => Apply();

        private void OnDisable()
        {
            if (_mound != null)
            {
                _mound.enabled = false;
            }

            for (var i = 0; i < _clumps.Length; i++)
            {
                _clumps[i].enabled = false;
            }
        }
    }
}
