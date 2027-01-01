using System.Collections.Generic;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace Golden.DevTools.Overlays
{
    /// <summary>Disables every enabled <c>Golden.Presentation</c> component in the loaded scenes, and re-enables exactly those on the next toggle (docs/specs/10-hud-and-devtools.md rule 3.4.5).</summary>
    public sealed class PresentationToggle : MonoBehaviour
    {
        private const string PresentationAssembly = "Golden.Presentation";

        private readonly List<MonoBehaviour> _hidden = new List<MonoBehaviour>();
        private bool _presentationHidden;

        /// <summary>True while presentation is hidden.</summary>
        public bool PresentationHidden => _presentationHidden;

        /// <summary>The components this toggle disabled; for tests.</summary>
        internal IReadOnlyList<MonoBehaviour> Hidden => _hidden;

        /// <summary>Hides or restores presentation.</summary>
        public void Toggle()
        {
            if (_presentationHidden)
            {
                foreach (var behaviour in _hidden)
                {
                    if (behaviour != null)
                    {
                        behaviour.enabled = true;
                    }
                }

                _hidden.Clear();
                _presentationHidden = false;
                return;
            }

            for (var i = 0; i < SceneManager.sceneCount; i++)
            {
                var scene = SceneManager.GetSceneAt(i);
                if (!scene.isLoaded)
                {
                    continue;
                }

                foreach (var root in scene.GetRootGameObjects())
                {
                    foreach (var behaviour in root.GetComponentsInChildren<MonoBehaviour>(false))
                    {
                        if (behaviour.enabled && behaviour.GetType().Assembly.GetName().Name == PresentationAssembly)
                        {
                            behaviour.enabled = false;
                            _hidden.Add(behaviour);
                        }
                    }
                }
            }

            _presentationHidden = true;
        }
    }
}
