using System;
using System.Collections.Generic;
using Golden.Core.Ids;
using Golden.Core.Session;
using Golden.DevTools.Panel;
using Golden.Runtime.Root;
using UnityEngine;

namespace Golden.DevTools.Overlays
{
    /// <summary>A world label over each hair zone with its id, remaining hair and cleanliness, refreshed every 0.25 s (docs/specs/10-hud-and-devtools.md rule 3.4.1).</summary>
    public sealed class ZoneLabels : MonoBehaviour, IGameRootConsumer
    {
        private const float RefreshSeconds = 0.25f;
        private const float HeightMeters = 1.5f;
        private const float CharacterSize = 0.04f;
        private const int FontSize = 64;

        private readonly List<(ZoneId Zone, TextMesh Text)> _labels = new List<(ZoneId, TextMesh)>();
        private GameSession? _session;
        private bool _on;
        private float _nextRefresh;

        /// <summary>True while the labels show.</summary>
        public bool IsOn => _on;

        /// <summary>The labels in zone order; for tests.</summary>
        internal IReadOnlyList<TextMesh> Labels => _labels.ConvertAll(l => l.Text);

        /// <inheritdoc/>
        public void Bind(GameSession session)
        {
            _session = session;
            if (_on)
            {
                Build();
            }
        }

        /// <summary>Shows or hides the labels.</summary>
        public void Toggle()
        {
            _on = !_on;
            if (_on)
            {
                Build();
            }
            else
            {
                DestroyLabels();
            }
        }

        private void Build()
        {
            DestroyLabels();
            if (_session == null)
            {
                return;
            }

            var font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
            foreach (var zone in _session.Definition.Level.Zones.Items)
            {
                var label = new GameObject("ZoneLabel " + zone.Id);
                label.transform.SetParent(transform, false);
                label.transform.position = new Vector3(zone.Center.X, zone.Center.Y + HeightMeters, zone.Center.Z);
                var text = label.AddComponent<TextMesh>();
                text.font = font;
                text.fontSize = FontSize;
                text.characterSize = CharacterSize;
                text.anchor = TextAnchor.MiddleCenter;
                text.alignment = TextAlignment.Center;
                text.color = Color.white;
                label.GetComponent<MeshRenderer>().sharedMaterial = font.material;
                _labels.Add((zone.Id, text));
            }

            Refresh();
        }

        private void Refresh()
        {
            if (_session == null)
            {
                return;
            }

            var hair = _session.Hair;
            foreach (var (zone, text) in _labels)
            {
                var initial = _session.Definition.Level.Zones[zone].InitialHair;
                text.text = $"{zone}\n{Math.Floor(hair.Remaining(zone)):0} / {initial:0}\n{Math.Floor(hair.ZoneCleanliness(zone) * 100):0}% clean";
            }

            _nextRefresh = Time.unscaledTime + RefreshSeconds;
        }

        private void LateUpdate()
        {
            if (!_on)
            {
                return;
            }

            if (Time.unscaledTime >= _nextRefresh)
            {
                Refresh();
            }

            var view = TryGetComponent<DevPanel>(out var panel) ? panel.ViewCamera : Camera.main;
            if (view == null)
            {
                return;
            }

            var eye = view.transform.position;
            foreach (var (_, text) in _labels)
            {
                var away = text.transform.position - eye;
                if (away.sqrMagnitude > 1e-6f)
                {
                    text.transform.rotation = Quaternion.LookRotation(away);
                }
            }
        }

        private void DestroyLabels()
        {
            foreach (var (_, text) in _labels)
            {
                if (text != null)
                {
                    Destroy(text.gameObject);
                }
            }

            _labels.Clear();
        }
    }
}
