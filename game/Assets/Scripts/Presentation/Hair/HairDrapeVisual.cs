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

            if (!session.Definition.Level.Zones.TryGet(_zone, out _))
            {
                session.Services.Log.Error(LogCategory, $"{name}.{nameof(HairDrapeVisual)}.zoneId: no zone {zoneId}");
                return;
            }

            _session = session;
            if (_renderer == null)
            {
                Build(drapeMesh);
            }

            _displayed = Actual();
            Apply();
        }

        /// <summary>Sets the serialized fields; for tests and Editor tooling.</summary>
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
            var shown = visible ? Mathf.Min(tuftCount, Mathf.CeilToInt(tuftCount * _displayed)) : 0;
            if (shown == _shown)
            {
                return;
            }

            _shown = shown;
            var bounds = _mesh.bounds;
            _mesh.SetSubMesh(0, new SubMeshDescriptor(0, shown * DrapeFur.IndicesPerTuft), MeshUpdateFlags.DontRecalculateBounds | MeshUpdateFlags.DontValidateIndices);
            _mesh.bounds = bounds;
        }

        private void OnEnable() => Apply();

        private void OnDisable()
        {
            if (_renderer != null)
            {
                _renderer.enabled = false;
            }
        }
    }
}
