using System.Collections.Generic;
using Golden.Core.Services;
using Golden.Core.Session;
using UnityEngine;
using UnityEngine.UIElements;

namespace Golden.DevTools.Overlays
{
    /// <summary>One line per service in <see cref="GameServices"/>: its property name, implementation type and status (docs/specs/10-hud-and-devtools.md rule 3.4.3).</summary>
    public sealed class ServiceList : MonoBehaviour, IGameRootConsumer
    {
        [SerializeField] private UIDocument? document;

        private readonly List<string> _lines = new List<string>();
        private bool _on;
        private VisualElement? _root;
        private VisualElement? _panel;
        private Label? _text;

        /// <summary>True while the list shows.</summary>
        public bool IsOn => _on;

        /// <summary>The lines, one per service.</summary>
        public IReadOnlyList<string> Lines => _lines;

        /// <inheritdoc/>
        public void Bind(GameSession session)
        {
            var services = session.Services;
            _lines.Clear();
            Add(nameof(GameServices.Clock), services.Clock, services.Clock.Status);
            Add(nameof(GameServices.Random), services.Random, services.Random.Status);
            Add(nameof(GameServices.Log), services.Log, services.Log.Status);
            Add(nameof(GameServices.SaveStorage), services.SaveStorage, services.SaveStorage.Status);
            Show();
        }

        /// <summary>Shows or hides the list.</summary>
        public void Toggle()
        {
            _on = !_on;
            ResolveElements();
            Apply();
        }

        /// <summary>Sets the document; for tests and the builders.</summary>
        internal void Configure(UIDocument? panelDocument) => document = panelDocument;

        private void Add(string property, object service, ServiceStatus status) =>
            _lines.Add($"{property}: {service.GetType().Name}, {status.Detail}");

        private void Update() => ResolveElements();

        private void ResolveElements()
        {
            var tree = document != null ? document.rootVisualElement : null;
            if (tree == null || tree == _root)
            {
                return;
            }

            _root = tree;
            _panel = tree.Q<VisualElement>("service-list");
            _text = tree.Q<Label>("service-lines");
            Show();
            Apply();
        }

        private void Show()
        {
            if (_text != null)
            {
                _text.text = string.Join("\n", _lines);
            }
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
