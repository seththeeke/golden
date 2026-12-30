using System;
using Golden.Core.Ids;
using Golden.Core.Session;
using UnityEngine;

namespace Golden.Presentation.Hair
{
    /// <summary>A flat translucent disc that thins and fades with a <c>CARPET</c> zone's remaining hair (docs/specs/04-hair-world.md rules 3.8.1, 3.8.4, 3.8.5).</summary>
    /// <remarks>Sits on the zone object, whose position is the zone center. The disc is built on <see cref="Bind"/>, because its size comes from the zone definition.</remarks>
    public sealed class HairCarpetVisual : MonoBehaviour, IGameRootConsumer
    {
        private const string LogCategory = "Hair";
        private const float MinAlpha = 0.3f;
        private const float AlphaGrowth = 0.7f;

        private static readonly int BaseColorId = Shader.PropertyToID("_BaseColor");

        [SerializeField] private string zoneId = "";
        [SerializeField] private HairVisualConfig? config;
        [SerializeField] private Material? carpetMaterial;

        private GameSession? _session;
        private ZoneId _zone;
        private float _radius;
        private float _displayed;
        private MeshRenderer? _carpet;
        private MaterialPropertyBlock? _block;
        private Color _baseColor = Color.white;

        /// <summary>The fraction of the zone's hair the carpet currently shows, eased toward the actual fraction.</summary>
        public float DisplayedFraction => _displayed;

        /// <summary>The carpet's base color alpha, <c>0.3 + 0.7 x displayed</c>; for tests.</summary>
        public float CarpetAlpha => MinAlpha + (AlphaGrowth * _displayed);

        /// <inheritdoc/>
        public void Bind(GameSession session)
        {
            if (config == null)
            {
                session.Services.Log.Error(LogCategory, $"{name}.{nameof(HairCarpetVisual)}.config is not set");
                return;
            }

            try
            {
                _zone = new ZoneId(zoneId);
            }
            catch (ArgumentException exception)
            {
                session.Services.Log.Error(LogCategory, $"{name}.{nameof(HairCarpetVisual)}.zoneId: {exception.Message}");
                return;
            }

            if (!session.Definition.Level.Zones.TryGet(_zone, out var zone))
            {
                session.Services.Log.Error(LogCategory, $"{name}.{nameof(HairCarpetVisual)}.zoneId: no zone {zoneId}");
                return;
            }

            _session = session;
            _radius = (float)zone.RadiusMeters;
            if (_carpet == null)
            {
                Build();
            }

            _displayed = Actual();
            Apply();
        }

        /// <summary>Sets the serialized fields; for tests and Editor tooling.</summary>
        internal void Configure(string zoneId, HairVisualConfig config, Material? carpetMaterial)
        {
            this.zoneId = zoneId;
            this.config = config;
            this.carpetMaterial = carpetMaterial;
        }

        private void Build()
        {
            _carpet = PrimitiveFactory.Create(PrimitiveType.Cylinder, "Carpet", transform, carpetMaterial, false);
            _block = new MaterialPropertyBlock();
            if (carpetMaterial != null && carpetMaterial.HasProperty(BaseColorId))
            {
                _baseColor = carpetMaterial.GetColor(BaseColorId);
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
            if (_carpet == null || _block == null || config == null)
            {
                return;
            }

            // A unit cylinder is 2 m tall, so a y scale of height / 2 gives the height; raising it by half puts its base on the floor.
            var height = config.CarpetHeight * _displayed;
            _carpet.transform.localScale = new Vector3(2f * _radius, height / 2f, 2f * _radius);
            _carpet.transform.localPosition = new Vector3(0f, height / 2f, 0f);
            var color = _baseColor;
            color.a = CarpetAlpha;
            _block.SetColor(BaseColorId, color);
            _carpet.SetPropertyBlock(_block);
            _carpet.enabled = enabled && _displayed >= HairEase.HiddenBelow;
        }

        private void OnEnable() => Apply();

        private void OnDisable()
        {
            if (_carpet != null)
            {
                _carpet.enabled = false;
            }
        }
    }
}
