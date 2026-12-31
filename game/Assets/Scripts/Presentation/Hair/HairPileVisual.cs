using System;
using System.Collections.Generic;
using Golden.Core.Ids;
using Golden.Core.Services;
using Golden.Core.Session;
using Golden.Core.Util;
using UnityEngine;
using UnityEngine.Rendering;

namespace Golden.Presentation.Hair
{
    /// <summary>A cartoon hair pile sized and chosen by a <c>PILE</c> zone's remaining hair (docs/specs/04-hair-world.md rule 3.8, docs/specs/25-art-pipeline.md section 4.4).</summary>
    /// <remarks>Sits on the zone object, whose position is the zone center. The models are instantiated on <see cref="Bind"/>, because their size comes from the zone definition.</remarks>
    public sealed class HairPileVisual : MonoBehaviour, IGameRootConsumer
    {
        private const string LogCategory = "Hair";
        private const double FullTurnDegrees = 360.0;

        [SerializeField] private string zoneId = "";
        [SerializeField] private HairVisualConfig? config;

        private readonly List<Transform> _instances = new List<Transform>();
        private readonly List<Renderer[]> _renderers = new List<Renderer[]>();
        private readonly List<float> _maxHair = new List<float>();
        private GameSession? _session;
        private ZoneId _zone;
        private float _radius;
        private float _initialHair;
        private float _displayed;
        private int _shown = -1;

        /// <summary>The fraction of the zone's hair the pile currently shows, eased toward the actual fraction.</summary>
        public float DisplayedFraction => _displayed;

        /// <summary>The name of the model currently drawn, or an empty string when none is.</summary>
        public string ShownModel => _shown < 0 ? "" : _instances[_shown].name;

        /// <summary>The drawn pile's footprint radius in meters: the zone radius times the square root of the displayed fraction.</summary>
        public float FootprintRadius => _radius * Mathf.Sqrt(Mathf.Max(0f, _displayed));

        /// <summary>The number of model instances built, one per configured model; for tests.</summary>
        public int ModelCount => _instances.Count;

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
            if (_instances.Count == 0)
            {
                Build(config);
            }

            _displayed = Actual();
            Apply();
        }

        /// <summary>Sets the serialized fields; for tests and Editor tooling.</summary>
        internal void Configure(string zoneId, HairVisualConfig config)
        {
            this.zoneId = zoneId;
            this.config = config;
        }

        /// <summary>One instance of every configured model, turned to a yaw fixed by the zone id so piles differ.</summary>
        private void Build(HairVisualConfig visuals)
        {
            var yaw = (float)(new SeededRandom(StableHash.Fnv1a32(zoneId)).NextDouble() * FullTurnDegrees);
            for (var i = 0; i < visuals.PileModels.Count; i++)
            {
                var prefab = visuals.PileModels[i].Model;
                if (prefab == null)
                {
                    continue;
                }

                var instance = Instantiate(prefab, transform, false);
                instance.name = prefab.name;
                instance.transform.localRotation = Quaternion.Euler(0f, yaw, 0f);
                foreach (var child in instance.GetComponentsInChildren<Transform>(true))
                {
                    child.gameObject.layer = gameObject.layer;
                }

                var renderers = instance.GetComponentsInChildren<Renderer>(true);
                foreach (var renderer in renderers)
                {
                    renderer.shadowCastingMode = ShadowCastingMode.On;
                }

                _instances.Add(instance.transform);
                _renderers.Add(renderers);
                _maxHair.Add(visuals.PileModels[i].MaxHair);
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

        /// <summary>The index of the first instance whose model holds <paramref name="hair"/>, or the last.</summary>
        private int ModelFor(float hair)
        {
            for (var i = 0; i < _maxHair.Count; i++)
            {
                if (hair <= _maxHair[i])
                {
                    return i;
                }
            }

            return _instances.Count - 1;
        }

        private void Apply()
        {
            var visible = enabled && _session != null && _displayed >= HairEase.HiddenBelow;
            _shown = visible ? ModelFor(_displayed * _initialHair) : -1;
            var scale = Vector3.one * FootprintRadius;
            for (var i = 0; i < _instances.Count; i++)
            {
                var shown = i == _shown;
                if (shown)
                {
                    _instances[i].localScale = scale;
                }

                SetEnabled(_renderers[i], shown);
            }
        }

        private static void SetEnabled(Renderer[] renderers, bool shown)
        {
            for (var i = 0; i < renderers.Length; i++)
            {
                renderers[i].enabled = shown;
            }
        }

        private void OnEnable() => Apply();

        private void OnDisable()
        {
            _shown = -1;
            for (var i = 0; i < _renderers.Count; i++)
            {
                SetEnabled(_renderers[i], false);
            }
        }
    }
}
