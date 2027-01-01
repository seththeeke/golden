using Golden.Core.Persistence;
using Golden.Core.Session;
using UnityEngine;
using UnityEngine.UIElements;

namespace Golden.DevTools.Overlays
{
    /// <summary>A right-side panel with the save JSON of the current state, refreshed once a second, and a Copy button (docs/specs/10-hud-and-devtools.md rule 3.4.2).</summary>
    public sealed class StateInspector : MonoBehaviour, IGameRootConsumer
    {
        private const float RefreshSeconds = 1f;

        [SerializeField] private UIDocument? document;

        private GameSession? _session;
        private bool _on;
        private float _nextRefresh;
        private VisualElement? _root;
        private VisualElement? _panel;
        private Label? _text;

        /// <summary>True while the panel shows.</summary>
        public bool IsOn => _on;

        /// <summary>The JSON last shown; empty until the first refresh.</summary>
        public string Json { get; private set; } = string.Empty;

        /// <inheritdoc/>
        public void Bind(GameSession session) => _session = session;

        /// <summary>Shows or hides the panel.</summary>
        public void Toggle()
        {
            _on = !_on;
            ResolveElements();
            if (_on)
            {
                Refresh();
            }

            Apply();
        }

        /// <summary>Copies <see cref="Json"/> to the system clipboard.</summary>
        public void Copy() => GUIUtility.systemCopyBuffer = Json;

        /// <summary>Sets the document; for tests and the builders.</summary>
        internal void Configure(UIDocument? panelDocument) => document = panelDocument;

        private void Refresh()
        {
            if (_session != null)
            {
                Json = SaveJson.Serialize(SaveMapper.ToSave(_session.State, _session.Services.Clock.UtcNow));
                if (_text != null)
                {
                    _text.text = Json;
                }
            }

            _nextRefresh = Time.unscaledTime + RefreshSeconds;
        }

        private void Update()
        {
            ResolveElements();
            if (_on && Time.unscaledTime >= _nextRefresh)
            {
                Refresh();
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
            _panel = tree.Q<VisualElement>("state-inspector");
            _text = tree.Q<Label>("state-json");
            var copy = tree.Q<Button>("state-copy");
            if (copy != null)
            {
                copy.text = "Copy";
                copy.clicked += Copy;
            }

            if (_text != null)
            {
                _text.text = Json;
            }

            Apply();
        }

        private void Apply()
        {
            if (_panel != null)
            {
                _panel.style.display = _on ? DisplayStyle.Flex : DisplayStyle.None;
            }
        }
    }
}
