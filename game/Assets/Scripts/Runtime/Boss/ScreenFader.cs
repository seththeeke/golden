using System;
using UnityEngine;
using UnityEngine.UIElements;

namespace Golden.Runtime.Boss
{
    /// <summary>One full-screen overlay that fades to a color and back over set times; the arena portals, the kick-out and the victory use it (docs/specs/27-final-boss.md rules 3.2.1, 3.4.5 and 3.9.2).</summary>
    /// <remarks>Counts frame time, so a paused game holds the fade where it is.</remarks>
    public sealed class ScreenFader : MonoBehaviour
    {
        [SerializeField] private UIDocument? document;

        private VisualElement? _root;
        private VisualElement? _overlay;
        private Color _color = Color.black;
        private float _alpha;
        private float _from;
        private float _to;
        private float _seconds;
        private float _elapsed;
        private bool _fading;
        private Action? _done;
        private float _inSeconds;
        private Action? _covered;

        /// <summary>The overlay's opacity: 0 clear, 1 covering the screen.</summary>
        public float Alpha => _alpha;

        /// <summary>The overlay's color.</summary>
        public Color Color => _color;

        /// <summary>True while a fade runs, including the fade back of <see cref="Cover"/>.</summary>
        public bool IsFading => _fading;

        /// <summary>Fades to <paramref name="color"/> over <paramref name="outSeconds"/>, runs <paramref name="covered"/>, then fades back to clear over <paramref name="inSeconds"/>; a fade already running is replaced.</summary>
        public void Cover(Color color, float outSeconds, Action covered, float inSeconds)
        {
            _inSeconds = inSeconds;
            _covered = covered;
            Start(color, 1f, outSeconds, OnCovered);
        }

        /// <summary>Fades to <paramref name="color"/> at full opacity over <paramref name="seconds"/> and stays, then runs <paramref name="done"/> when given.</summary>
        public void FadeTo(Color color, float seconds, Action? done = null) => Start(color, 1f, seconds, done);

        /// <summary>Fades back to clear over <paramref name="seconds"/>, keeping the color, then runs <paramref name="done"/> when given.</summary>
        public void FadeIn(float seconds, Action? done = null) => Start(_color, 0f, seconds, done);

        /// <summary>Shows <paramref name="color"/> at <paramref name="alpha"/> at once, ending any fade without running its action.</summary>
        public void Set(Color color, float alpha)
        {
            _fading = false;
            _done = null;
            _covered = null;
            _color = color;
            _alpha = Mathf.Clamp01(alpha);
            Apply();
        }

        /// <summary>Sets the document; for tests and the builders.</summary>
        internal void Configure(UIDocument? overlayDocument) => document = overlayDocument;

        private void Start(Color color, float target, float seconds, Action? done)
        {
            _color = color;
            _from = _alpha;
            _to = target;
            _seconds = Mathf.Max(0f, seconds);
            _elapsed = 0f;
            _done = done;
            _fading = true;
            if (_seconds <= 0f)
            {
                Finish();
                return;
            }

            Apply();
        }

        private void OnCovered()
        {
            var covered = _covered;
            _covered = null;
            covered?.Invoke();
            Start(_color, 0f, _inSeconds, null);
        }

        private void Update()
        {
            Resolve();
            if (!_fading)
            {
                return;
            }

            _elapsed += Time.deltaTime;
            if (_elapsed >= _seconds)
            {
                Finish();
                return;
            }

            _alpha = Mathf.Lerp(_from, _to, _elapsed / _seconds);
            Apply();
        }

        private void Finish()
        {
            _alpha = _to;
            _fading = false;
            Apply();
            var done = _done;
            _done = null;
            done?.Invoke();
        }

        /// <summary>UIDocument rebuilds its tree in its own OnEnable, so the overlay is added whenever the root changes.</summary>
        private void Resolve()
        {
            if (document == null)
            {
                return;
            }

            var root = document.rootVisualElement;
            if (root == null || root == _root)
            {
                return;
            }

            _root = root;
            _overlay = new VisualElement { name = "screen-fader", pickingMode = PickingMode.Ignore };
            _overlay.style.position = Position.Absolute;
            _overlay.style.left = 0f;
            _overlay.style.top = 0f;
            _overlay.style.right = 0f;
            _overlay.style.bottom = 0f;
            root.Add(_overlay);
            Apply();
        }

        private void Apply()
        {
            if (_overlay == null)
            {
                return;
            }

            _overlay.style.backgroundColor = new Color(_color.r, _color.g, _color.b, _alpha);
            _overlay.style.display = _alpha > 0f ? DisplayStyle.Flex : DisplayStyle.None;
        }
    }
}
