using System;
using Golden.Core.Ids;
using Golden.Core.Services;
using Golden.Core.Session;
using Golden.Core.Util;
using UnityEngine;

namespace Golden.Presentation.Hair
{
    /// <summary>A fur layer over a piece of furniture's top that thins, and a fringe over its edges that shortens, with a <c>DRAPE</c> zone's remaining hair (docs/specs/14-furniture.md rule 3.3).</summary>
    /// <remarks>Sits on the zone object. The top rectangle comes from the surface's <c>FurnitureAuthoring.Top</c>, which the builder copies in; the primitives are built on <see cref="Bind"/>.</remarks>
    public sealed class HairDrapeVisual : MonoBehaviour, IGameRootConsumer
    {
        /// <summary>How far the layer reaches past the top on every side, in meters.</summary>
        public const float Margin = 0.03f;

        /// <summary>The layer's thickness at a full zone, in meters; it scales with the square root of the fraction.</summary>
        public const float FullThickness = 0.06f;

        /// <summary>How far the fringe hangs below the top at a full zone, in meters; it scales with the fraction.</summary>
        public const float FullFringe = 0.25f;

        /// <summary>The fringe's thickness, in meters.</summary>
        public const float FringeThickness = 0.015f;

        /// <summary>The number of tufts scattered on the layer.</summary>
        public const int TuftCount = 12;

        private const string LogCategory = "Hair";
        private const float TuftWidth = 0.12f;
        private const float TuftHeight = 0.04f;
        private const float TuftSpread = 0.9f;

        [SerializeField] private string zoneId = "";
        [SerializeField] private HairVisualConfig? config;
        [SerializeField] private Material? hairMaterial;
        [SerializeField] private Vector3 topCenter;
        [SerializeField] private Vector2 topSize;
        [SerializeField] private Quaternion topRotation = Quaternion.identity;

        private GameSession? _session;
        private ZoneId _zone;
        private float _displayed;
        private Transform? _drape;
        private MeshRenderer? _layer;
        private MeshRenderer[] _fringe = Array.Empty<MeshRenderer>();
        private MeshRenderer[] _tufts = Array.Empty<MeshRenderer>();
        private Vector2[] _tuftSpots = Array.Empty<Vector2>();

        /// <summary>The fraction of the zone's hair the drape currently shows, eased toward the actual fraction.</summary>
        public float DisplayedFraction => _displayed;

        /// <summary>The layer's current thickness, <c>0.06 x sqrt(displayed)</c> m.</summary>
        public float LayerThickness => FullThickness * Mathf.Sqrt(Mathf.Max(0f, _displayed));

        /// <summary>How far the fringe currently hangs below the top, <c>0.25 x displayed</c> m.</summary>
        public float FringeLength => FullFringe * Mathf.Max(0f, _displayed);

        /// <summary>True while the layer draws; the fringe and tufts show and hide with it.</summary>
        public bool IsShown => _layer != null && _layer.enabled;

        /// <inheritdoc/>
        public void Bind(GameSession session)
        {
            if (config == null)
            {
                session.Services.Log.Error(LogCategory, $"{name}.{nameof(HairDrapeVisual)}.config is not set");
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

            if (!session.Definition.Level.Zones.TryGet(_zone, out _))
            {
                session.Services.Log.Error(LogCategory, $"{name}.{nameof(HairDrapeVisual)}.zoneId: no zone {zoneId}");
                return;
            }

            _session = session;
            if (_drape == null)
            {
                Build();
            }

            _displayed = Actual();
            Apply();
        }

        /// <summary>Sets the serialized fields; <paramref name="center"/>, <paramref name="size"/> (x by z) and <paramref name="rotation"/> are the surface's top in world space. For tests and Editor tooling.</summary>
        internal void Configure(string zoneId, HairVisualConfig config, Material? hairMaterial, Vector3 center, Vector2 size, Quaternion rotation)
        {
            this.zoneId = zoneId;
            this.config = config;
            this.hairMaterial = hairMaterial;
            topCenter = center;
            topSize = size;
            topRotation = rotation;
        }

        private void Build()
        {
            _drape = PrimitiveFactory.Empty("Drape", transform, Vector3.zero);
            _drape.SetPositionAndRotation(topCenter, topRotation);
            _layer = PrimitiveFactory.Create(PrimitiveType.Cube, "Layer", _drape, hairMaterial, true);
            _fringe = new MeshRenderer[4];
            for (var i = 0; i < _fringe.Length; i++)
            {
                _fringe[i] = PrimitiveFactory.Create(PrimitiveType.Cube, $"Fringe{i}", _drape, hairMaterial, true);
            }

            _tufts = new MeshRenderer[TuftCount];
            _tuftSpots = new Vector2[TuftCount];
            var random = new SeededRandom(StableHash.Fnv1a32(zoneId));
            for (var i = 0; i < TuftCount; i++)
            {
                var x = (float)(random.NextDouble() - 0.5) * TuftSpread * topSize.x;
                var z = (float)(random.NextDouble() - 0.5) * TuftSpread * topSize.y;
                _tuftSpots[i] = new Vector2(x, z);
                _tufts[i] = PrimitiveFactory.Create(PrimitiveType.Sphere, $"Tuft{i:00}", _drape, hairMaterial, false);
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
            if (_layer == null)
            {
                return;
            }

            var visible = enabled && _displayed >= HairEase.HiddenBelow;
            var thickness = LayerThickness;
            var hang = FringeLength;
            var width = topSize.x + (2f * Margin);
            var depth = topSize.y + (2f * Margin);

            _layer.transform.localPosition = new Vector3(0f, thickness / 2f, 0f);
            _layer.transform.localScale = new Vector3(width, thickness, depth);
            _layer.enabled = visible;

            // Each skirt runs from the layer's top down to the hang below the top, flush inside the layer's edge.
            var skirtHeight = thickness + hang;
            var skirtY = (thickness - hang) / 2f;
            var alongX = new Vector3(width, skirtHeight, FringeThickness);
            var alongZ = new Vector3(FringeThickness, skirtHeight, depth);
            var edgeZ = (depth / 2f) - (FringeThickness / 2f);
            var edgeX = (width / 2f) - (FringeThickness / 2f);
            Place(_fringe[0], new Vector3(0f, skirtY, -edgeZ), alongX, visible);
            Place(_fringe[1], new Vector3(0f, skirtY, edgeZ), alongX, visible);
            Place(_fringe[2], new Vector3(-edgeX, skirtY, 0f), alongZ, visible);
            Place(_fringe[3], new Vector3(edgeX, skirtY, 0f), alongZ, visible);

            var tuft = new Vector3(TuftWidth, TuftHeight, TuftWidth) * Mathf.Max(0f, _displayed);
            for (var i = 0; i < _tufts.Length; i++)
            {
                Place(_tufts[i], new Vector3(_tuftSpots[i].x, thickness, _tuftSpots[i].y), tuft, visible);
            }
        }

        private static void Place(MeshRenderer part, Vector3 localPosition, Vector3 localScale, bool visible)
        {
            part.transform.localPosition = localPosition;
            part.transform.localScale = localScale;
            part.enabled = visible;
        }

        private void OnEnable() => Apply();

        private void OnDisable()
        {
            if (_layer == null)
            {
                return;
            }

            _layer.enabled = false;
            foreach (var part in _fringe)
            {
                part.enabled = false;
            }

            foreach (var part in _tufts)
            {
                part.enabled = false;
            }
        }
    }
}
