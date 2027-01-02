using System;
using System.Collections.Generic;
using Golden.Core.Economy;
using Golden.Core.Finds;
using Golden.Core.Session;
using UnityEngine;
using UnityEngine.Rendering;

namespace Golden.Presentation.Finds
{
    /// <summary>A golden <c>+amount</c> that rises 0.5 m ahead of the view and fades over 1 s for each find picked up (docs/specs/31-hair-finds.md rule 3.6.3).</summary>
    public sealed class FindAmountText : MonoBehaviour, IGameRootConsumer
    {
        /// <summary>How long the amount shows.</summary>
        public const float Seconds = 1f;

        /// <summary>How far the amount rises.</summary>
        public const float RiseMeters = 0.5f;

        /// <summary>How far ahead of the view the amount starts.</summary>
        public const float AheadMeters = 0.8f;

        private const float CharacterSize = 0.05f;

        private readonly List<Shown> _shown = new List<Shown>();
        private IDisposable? _subscription;

        /// <summary>The amounts showing now, oldest first.</summary>
        public IReadOnlyList<TextMesh> Showing => _shown.ConvertAll(shown => shown.Text);

        /// <inheritdoc/>
        public void Bind(GameSession session)
        {
            _subscription?.Dispose();
            _subscription = session.Events.Subscribe<FindCollected>(OnCollected);
        }

        private static Color Golden(float alpha) => new Color(0xD9 / 255f, 0xA4 / 255f, 0x41 / 255f, alpha);

        private void OnCollected(FindCollected collected)
        {
            var view = Camera.main;
            var start = view != null ? view.transform.position + (view.transform.forward * AheadMeters) : transform.position;
            var textObject = new GameObject("FindAmount") { layer = gameObject.layer };
            textObject.transform.SetParent(transform, false);
            textObject.transform.position = start;
            var font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
            var text = textObject.AddComponent<TextMesh>();
            text.font = font;
            text.characterSize = CharacterSize;
            text.anchor = TextAnchor.MiddleCenter;
            text.alignment = TextAlignment.Center;
            text.color = Golden(1f);
            text.text = "+" + CoinFormat.FormatAmount(collected.Value);
            var renderer = textObject.GetComponent<MeshRenderer>();
            renderer.sharedMaterial = font.material;
            renderer.shadowCastingMode = ShadowCastingMode.Off;
            _shown.Add(new Shown(text, start));
            Place(_shown[_shown.Count - 1]);
        }

        private void Update()
        {
            for (var i = _shown.Count - 1; i >= 0; i--)
            {
                var shown = _shown[i];
                shown.Seconds += Time.deltaTime;
                if (shown.Seconds >= Seconds || shown.Text == null)
                {
                    if (shown.Text != null)
                    {
                        Destroy(shown.Text.gameObject);
                    }

                    _shown.RemoveAt(i);
                    continue;
                }

                Place(shown);
            }
        }

        private static void Place(Shown shown)
        {
            var progress = Mathf.Clamp01(shown.Seconds / Seconds);
            var textTransform = shown.Text.transform;
            textTransform.position = shown.Start + (Vector3.up * (RiseMeters * progress));
            shown.Text.color = Golden(1f - progress);
            var view = Camera.main;
            if (view != null)
            {
                // A TextMesh reads correctly when its forward axis points away from the viewer.
                textTransform.rotation = Quaternion.LookRotation(textTransform.position - view.transform.position);
            }
        }

        private void OnDestroy() => _subscription?.Dispose();

        private sealed class Shown
        {
            public Shown(TextMesh text, Vector3 start)
            {
                Text = text;
                Start = start;
            }

            public TextMesh Text { get; }

            public Vector3 Start { get; }

            public float Seconds { get; set; }
        }
    }
}
