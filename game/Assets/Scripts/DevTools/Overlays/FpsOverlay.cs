using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UIElements;

namespace Golden.DevTools.Overlays
{
    /// <summary>Frames per second and the worst frame over the last 2 s, refreshed every 0.5 s, under the playtime (docs/specs/10-hud-and-devtools.md rule 3.4.4).</summary>
    public sealed class FpsOverlay : MonoBehaviour
    {
        private const float WindowSeconds = 2f;
        private const float RefreshSeconds = 0.5f;

        [SerializeField] private UIDocument? document;

        private readonly Queue<(float At, float Seconds)> _frames = new Queue<(float, float)>();
        private float _windowSum;
        private bool _on;
        private float _nextRefresh;
        private VisualElement? _root;
        private Label? _label;

        /// <summary>True while the counter shows.</summary>
        public bool IsOn => _on;

        /// <summary>The text last shown; empty until the first refresh.</summary>
        public string Text { get; private set; } = string.Empty;

        /// <summary>Shows or hides the counter.</summary>
        public void Toggle()
        {
            _on = !_on;
            _frames.Clear();
            _windowSum = 0f;
            _nextRefresh = Time.unscaledTime + RefreshSeconds;
            ResolveElements();
            Apply();
        }

        /// <summary>Sets the document; for tests and the builders.</summary>
        internal void Configure(UIDocument? panelDocument) => document = panelDocument;

        private void Update()
        {
            ResolveElements();
            if (!_on)
            {
                return;
            }

            var now = Time.unscaledTime;
            var frame = Time.unscaledDeltaTime;
            _frames.Enqueue((now, frame));
            _windowSum += frame;
            while (_frames.Count > 0 && now - _frames.Peek().At > WindowSeconds)
            {
                _windowSum -= _frames.Dequeue().Seconds;
            }

            if (now < _nextRefresh)
            {
                return;
            }

            _nextRefresh = now + RefreshSeconds;
            var worst = 0f;
            foreach (var (_, seconds) in _frames)
            {
                worst = Mathf.Max(worst, seconds);
            }

            var fps = _windowSum > 0f ? _frames.Count / _windowSum : 0f;
            Text = $"{fps:0} FPS  worst {worst * 1000f:0.0} ms";
            if (_label != null)
            {
                _label.text = Text;
            }
        }

        private void ResolveElements()
        {
            var tree = document != null ? document.rootVisualElement : null;
            if (tree == null || tree == _root)
            {
                return;
            }

            _root = tree;
            _label = tree.Q<Label>("fps");
            Apply();
        }

        private void Apply()
        {
            if (_label != null)
            {
                _label.text = Text;
                _label.style.display = _on ? DisplayStyle.Flex : DisplayStyle.None;
            }
        }
    }
}
