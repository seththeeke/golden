using System;
using Golden.Core.Boss;
using Golden.Core.Session;
using UnityEngine;
using UnityEngine.UIElements;

namespace Golden.Presentation.Boss
{
    /// <summary>Covers the screen with fur for the storm's splat time on <see cref="PlayerSplatted"/>, fading out over its last half second (docs/specs/27-final-boss.md rule 3.7.4).</summary>
    public sealed class SplatOverlay : MonoBehaviour, IGameRootConsumer
    {
        private const float FadeSeconds = 0.5f;
        private const float FurAlpha = 0.45f;
        private const int Tufts = 14;
        private const float TuftMinPercent = 18f;
        private const float TuftMaxPercent = 38f;

        [SerializeField] private UIDocument? document;

        [SerializeField] private Texture2D? tuftTexture;
        [SerializeField] private Texture2D? wispTexture;
        private IDisposable? _splatted;
        private GameSession? _session;
        private VisualElement? _root;
        private VisualElement? _overlay;
        private float _remaining;

        /// <summary>True while the fur covers the screen.</summary>
        public bool IsShowing => _remaining > 0f;

        /// <summary>The seconds the fur stays.</summary>
        public float RemainingSeconds => _remaining;

        /// <summary>The fur's opacity, 1 until its last half second.</summary>
        public float Opacity => _remaining <= 0f ? 0f : Mathf.Clamp01(_remaining / FadeSeconds);

        private static Color Fur => new Color32(0xD9, 0xA4, 0x41, 0xFF);

        private static Color FurDark => new Color32(0xB0, 0x7A, 0x2A, 0xFF);

        /// <inheritdoc/>
        public void Bind(GameSession session)
        {
            _splatted?.Dispose();
            _session = session;
            _remaining = 0f;
            _splatted = session.Events.Subscribe<PlayerSplatted>(_ => Splat());
            Apply();
        }

        /// <summary>Sets the document; for tests and the builders.</summary>
        internal void Configure(UIDocument? overlay) => document = overlay;

        /// <summary>Sets the fur the splat is drawn with; for the builders (docs/specs/31-goldie-art.md rule 3.4.4).</summary>
        internal void ConfigureFur(Texture2D? tuft, Texture2D? wisp)
        {
            tuftTexture = tuft;
            wispTexture = wisp;
        }

        private void Splat()
        {
            var seconds = _session?.Definition.Level.Boss?.Storm.SplatSeconds ?? 0.0;
            _remaining = Mathf.Max(_remaining, (float)seconds);
            Apply();
        }

        private void Update()
        {
            Resolve();
            if (_remaining <= 0f)
            {
                return;
            }

            _remaining = Mathf.Max(0f, _remaining - Time.deltaTime);
            Apply();
        }

        private void OnDestroy() => _splatted?.Dispose();

        /// <summary>Builds the fur layer, a wash and a ring of tufts fixed by their index, whenever the document's root changes.</summary>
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
            _overlay = new VisualElement { name = "splat", pickingMode = PickingMode.Ignore };
            _overlay.style.position = Position.Absolute;
            _overlay.style.left = 0f;
            _overlay.style.top = 0f;
            _overlay.style.right = 0f;
            _overlay.style.bottom = 0f;
            _overlay.style.backgroundColor = new Color(Fur.r, Fur.g, Fur.b, FurAlpha);
            for (var i = 0; i < Tufts; i++)
            {
                var angle = 2f * Mathf.PI * i / Tufts;
                var size = Mathf.Lerp(TuftMinPercent, TuftMaxPercent, (i * 7 % Tufts) / (float)Tufts);
                var tuft = new VisualElement { pickingMode = PickingMode.Ignore };
                tuft.style.position = Position.Absolute;
                tuft.style.width = Length.Percent(size);
                tuft.style.height = Length.Percent(size);
                tuft.style.left = Length.Percent(50f + (40f * Mathf.Cos(angle)) - (size / 2f));
                tuft.style.top = Length.Percent(50f + (40f * Mathf.Sin(angle)) - (size / 2f));
                if (tuftTexture != null)
                {
                    // A fan of strands pointing in from the screen's edge, as if a wad of fur stuck to the view.
                    tuft.style.backgroundImage = new StyleBackground(tuftTexture);
                    tuft.style.unityBackgroundImageTintColor = i % 2 == 0 ? Fur : FurDark;
                    tuft.style.rotate = new Rotate(new Angle((angle * Mathf.Rad2Deg) + 90f, AngleUnit.Degree));
                    tuft.style.scale = new Scale(new Vector3(1.6f, 1.6f, 1f));
                }
                else
                {
                    var radius = new StyleLength(Length.Percent(50f));
                    tuft.style.borderTopLeftRadius = radius;
                    tuft.style.borderTopRightRadius = radius;
                    tuft.style.borderBottomLeftRadius = radius;
                    tuft.style.borderBottomRightRadius = radius;
                    tuft.style.backgroundColor = FurDark;
                }
                _overlay.Add(tuft);
            }

            if (wispTexture != null)
            {
                // The wad itself: wisps of fur matted over the middle of the view.
                for (var k = 0; k < 4; k++)
                {
                    var wisp = new VisualElement { pickingMode = PickingMode.Ignore };
                    var size = 30f + (k * 7f);
                    wisp.style.position = Position.Absolute;
                    wisp.style.width = Length.Percent(size);
                    wisp.style.height = Length.Percent(size * 1.7f);
                    wisp.style.left = Length.Percent(50f - (size / 2f) + ((k % 3) - 1) * 9f);
                    wisp.style.top = Length.Percent(50f - (size * 0.85f) + ((k % 2) - 0.5f) * 12f);
                    wisp.style.backgroundImage = new StyleBackground(wispTexture);
                    var tint = k % 2 == 0 ? Fur : FurDark;
                    tint.a = 0.8f;
                    wisp.style.unityBackgroundImageTintColor = tint;
                    wisp.style.rotate = new Rotate(new Angle(k * 51f, AngleUnit.Degree));
                    _overlay.Add(wisp);
                }
            }

            root.Add(_overlay);
            Apply();
        }

        private void Apply()
        {
            if (_overlay == null)
            {
                return;
            }

            _overlay.style.opacity = Opacity;
            _overlay.style.display = IsShowing ? DisplayStyle.Flex : DisplayStyle.None;
        }
    }
}
