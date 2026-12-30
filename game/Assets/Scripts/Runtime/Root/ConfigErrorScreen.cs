using System.Collections.Generic;
using Golden.Core.Definitions;
using UnityEngine;
using UnityEngine.UIElements;

namespace Golden.Runtime.Root
{
    /// <summary>A full-screen overlay listing configuration problems, built at runtime with UI Toolkit.</summary>
    public sealed class ConfigErrorScreen : MonoBehaviour
    {
        public const string Heading = "Configuration problems";

        [SerializeField] private PanelSettings? panelSettings;

        private readonly List<ConfigProblem> _shown = new List<ConfigProblem>();

        /// <summary>The problems on screen; empty while hidden.</summary>
        internal IReadOnlyList<ConfigProblem> Shown => _shown;

        /// <summary>Shows <paramref name="problems"/>, one line each as <c>path: message</c>.</summary>
        public void Show(IReadOnlyList<ConfigProblem> problems)
        {
            _shown.Clear();
            _shown.AddRange(problems);

            var document = gameObject.GetComponent<UIDocument>();
            if (document == null)
            {
                document = gameObject.AddComponent<UIDocument>();
            }

            document.panelSettings = panelSettings;
            document.sortingOrder = 1000;
            var root = document.rootVisualElement;
            if (root == null)
            {
                return;
            }

            root.Clear();
            var backing = new VisualElement();
            backing.style.position = Position.Absolute;
            backing.style.left = 0;
            backing.style.right = 0;
            backing.style.top = 0;
            backing.style.bottom = 0;
            backing.style.backgroundColor = Color.black;
            backing.style.paddingLeft = 48;
            backing.style.paddingTop = 48;
            backing.Add(Line(Heading, 32));
            foreach (var problem in problems)
            {
                backing.Add(Line($"{problem.Path}: {problem.Message}", 20));
            }

            root.Add(backing);
        }

        private static Label Line(string text, int size)
        {
            var label = new Label(text);
            label.style.color = Color.white;
            label.style.fontSize = size;
            label.style.marginBottom = 8;
            return label;
        }

        /// <summary>Sets the panel settings; for tests.</summary>
        internal void Configure(PanelSettings? settings)
        {
            panelSettings = settings;
        }
    }
}
