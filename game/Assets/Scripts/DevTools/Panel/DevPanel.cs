using System;
using System.Collections.Generic;
using Golden.Core.Session;
using Golden.DevTools.Overlays;
using Golden.Runtime.Player;
using Golden.Runtime.Root;
using UnityEngine;
using UnityEngine.UIElements;

namespace Golden.DevTools.Panel
{
    /// <summary>The developer panel: F1 toggles a left-side column of command buttons grouped by section (docs/specs/10-hud-and-devtools.md rule 3.3).</summary>
    public sealed class DevPanel : MonoBehaviour, IGameRootConsumer
    {
        private const string Category = "Dev";
        private const string Title = "Developer";

        [SerializeField] private UIDocument? document;
        [SerializeField] private PlayerInputReader? input;
        [SerializeField] private PlayerLook? look;
        [SerializeField] private GameRoot? root;

        private GameSession? _session;
        private bool _open;
        private VisualElement? _root;
        private VisualElement? _panel;
        private IReadOnlyList<IDevCommand> _commands = DevCommandCatalog.All;

        /// <summary>The zone labels overlay on this object.</summary>
        public ZoneLabels ZoneLabels => GetComponent<ZoneLabels>();

        /// <summary>The state inspector on this object.</summary>
        public StateInspector StateInspector => GetComponent<StateInspector>();

        /// <summary>The service list on this object.</summary>
        public ServiceList ServiceList => GetComponent<ServiceList>();

        /// <summary>The FPS overlay on this object.</summary>
        public FpsOverlay FpsOverlay => GetComponent<FpsOverlay>();

        /// <summary>The presentation toggle on this object.</summary>
        public PresentationToggle PresentationToggle => GetComponent<PresentationToggle>();

        /// <summary>The player's view camera, else the main camera.</summary>
        internal Camera ViewCamera => look != null ? look.ViewCamera : Camera.main;

        /// <summary>True while the panel shows and owns input.</summary>
        public bool IsOpen => _open;

        /// <summary>The commands the panel shows; tests add their own.</summary>
        internal IReadOnlyList<IDevCommand> Commands
        {
            get => _commands;
            set
            {
                _commands = value;
                _root = null;
                ResolveElements();
            }
        }

        /// <inheritdoc/>
        public void Bind(GameSession session) => _session = session;

        /// <summary>Opens the panel and hands input to it, or closes it and gives input back (rule 3.3.1).</summary>
        public void Toggle()
        {
            _open = !_open;
            if (input != null)
            {
                if (_open)
                {
                    input.OpenUi(this);
                }
                else
                {
                    input.CloseUi(this);
                }
            }

            ResolveElements();
            ApplyVisibility();
        }

        /// <summary>Runs the command <paramref name="group"/> / <paramref name="name"/>, logging it, and logs any exception it throws as an error (rule 3.3.3).</summary>
        public void Execute(string group, string name)
        {
            if (_session == null)
            {
                return;
            }

            var log = _session.Services.Log;
            IDevCommand? command = null;
            foreach (var candidate in _commands)
            {
                if (candidate.Group == group && candidate.Name == name)
                {
                    command = candidate;
                    break;
                }
            }

            if (command == null)
            {
                log.Error(Category, $"{group}/{name} failed: no such command");
                return;
            }

            log.Info(Category, $"{group}/{name}");
            try
            {
                command.Execute(new DevContext(_session, ViewCamera, root!, this));
            }
            catch (Exception exception)
            {
                log.Error(Category, $"{group}/{name} failed: {exception.Message}");
            }
        }

        private void Update()
        {
            ResolveElements();
            if (input != null && (input.Input.Gameplay.ToggleDevTools.WasPressedThisFrame() || input.Input.UI.ToggleDevTools.WasPressedThisFrame()))
            {
                Toggle();
            }
        }

        private void OnDestroy()
        {
            if (_open && input != null)
            {
                input.CloseUi(this);
            }
        }

        /// <summary>UIDocument rebuilds its tree in its own OnEnable, so the buttons are built whenever the root changes.</summary>
        private void ResolveElements()
        {
            if (document == null)
            {
                return;
            }

            var tree = document.rootVisualElement;
            if (tree == null || tree == _root)
            {
                return;
            }

            _root = tree;
            _panel = tree.Q<VisualElement>("dev-panel");
            var title = tree.Q<Label>("dev-title");
            if (title != null)
            {
                title.text = Title;
            }

            var groups = tree.Q<ScrollView>("dev-groups");
            if (groups != null)
            {
                BuildButtons(groups);
            }

            ApplyVisibility();
        }

        private void BuildButtons(ScrollView groups)
        {
            groups.Clear();
            var sections = new Dictionary<string, VisualElement>();
            foreach (var command in _commands)
            {
                if (!sections.TryGetValue(command.Group, out var section))
                {
                    section = new VisualElement { name = "dev-group-" + command.Group };
                    section.AddToClassList("dev-group");
                    var heading = new Label(command.Group);
                    heading.AddToClassList("dev-heading");
                    section.Add(heading);
                    groups.Add(section);
                    sections.Add(command.Group, section);
                }

                var group = command.Group;
                var name = command.Name;
                var button = new Button(() => Execute(group, name)) { text = name, name = $"{group}/{name}" };
                button.AddToClassList("dev-button");
                section.Add(button);
            }
        }

        private void ApplyVisibility()
        {
            if (_panel != null)
            {
                _panel.style.display = _open ? DisplayStyle.Flex : DisplayStyle.None;
            }
        }
    }
}
