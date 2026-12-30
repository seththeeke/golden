using System;
using Golden.Core.Economy;
using Golden.Core.Session;
using UnityEngine;
using UnityEngine.Rendering;

namespace Golden.Presentation.Stations
{
    /// <summary>The bin's answer to a deposit: the lid flips, hair falls in, and the coins earned float up (docs/specs/07-economy-and-disposal.md rule 3.4.3).</summary>
    public sealed class GarbageBinFeedback : MonoBehaviour, IGameRootConsumer
    {
        private const float LidOpenDegrees = 100f;
        private const float LidOpenSeconds = 0.2f;
        private const float LidCloseSeconds = 0.2f;
        private const int ParticleCount = 30;
        private const float ParticleHeightMeters = 1.3f;
        private const float ParticleLifetimeSeconds = 0.5f;
        private const float ParticleSizeMeters = 0.03f;
        private const float ParticleSpreadMeters = 0.15f;
        private const float TextStartHeightMeters = 1.0f;
        private const float TextRiseMeters = 0.5f;
        private const float TextSeconds = 1f;
        private const float TextCharacterSize = 0.05f;

        [SerializeField] private Transform? lidHinge;
        [SerializeField] private Material? hairMaterial;

        private IDisposable? _deposited;
        private bool _built;
        private Quaternion _lidClosed = Quaternion.identity;
        private bool _lidAnimating;
        private float _lidSeconds;
        private float _lidAngle;
        private bool _textAnimating;
        private float _textSeconds;
        private TextMesh? _text;
        private MeshRenderer? _textRenderer;
        private ParticleSystem? _particles;
        private ParticleSystemRenderer? _particleRenderer;
        private string _lastText = "";

        /// <summary>True while the lid or the floating text is moving.</summary>
        public bool IsAnimating => _lidAnimating || _textAnimating;

        /// <summary>How far the lid is open, in degrees; for tests.</summary>
        public float LidAngleDegrees => _lidAngle;

        /// <summary>The text of the most recent floating coin label, such as <c>+10.0</c>; empty before the first deposit.</summary>
        public string LastFloatingText => _lastText;

        /// <inheritdoc/>
        public void Bind(GameSession session)
        {
            EnsureBuilt();
            _deposited?.Dispose();
            _deposited = session.Events.Subscribe<HairDeposited>(OnDeposited);
        }

        /// <summary>Sets the serialized fields; for tests and Editor tooling.</summary>
        internal void Configure(Transform? lidHinge, Material? hairMaterial)
        {
            this.lidHinge = lidHinge;
            this.hairMaterial = hairMaterial;
        }

        private static Color GoldenColor() => new Color(217f / 255f, 164f / 255f, 65f / 255f, 1f);

        private void Awake() => EnsureBuilt();

        private void EnsureBuilt()
        {
            if (_built)
            {
                return;
            }

            _built = true;
            if (lidHinge != null)
            {
                _lidClosed = lidHinge.localRotation;
            }

            var textObject = new GameObject("DepositText");
            textObject.layer = gameObject.layer;
            textObject.transform.SetParent(transform, false);
            textObject.transform.localPosition = new Vector3(0f, TextStartHeightMeters, 0f);
            var font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
            _text = textObject.AddComponent<TextMesh>();
            _text.font = font;
            _text.characterSize = TextCharacterSize;
            _text.anchor = TextAnchor.MiddleCenter;
            _text.alignment = TextAlignment.Center;
            _text.color = GoldenColor();
            _textRenderer = textObject.GetComponent<MeshRenderer>();
            _textRenderer.sharedMaterial = font.material;
            _textRenderer.shadowCastingMode = ShadowCastingMode.Off;
            _textRenderer.enabled = false;

            var particleObject = new GameObject("DepositParticles");
            particleObject.layer = gameObject.layer;
            particleObject.transform.SetParent(transform, false);
            particleObject.transform.localPosition = new Vector3(0f, ParticleHeightMeters, 0f);
            _particles = particleObject.AddComponent<ParticleSystem>();
            _particles.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
            var main = _particles.main;
            main.playOnAwake = false;
            main.loop = false;
            main.startLifetime = ParticleLifetimeSeconds;
            main.startSpeed = 0f;
            main.startSize = ParticleSizeMeters;
            main.startColor = GoldenColor();
            main.gravityModifier = 1f;
            main.maxParticles = ParticleCount;
            main.simulationSpace = ParticleSystemSimulationSpace.Local;
            var emission = _particles.emission;
            emission.enabled = false;
            var shape = _particles.shape;
            shape.enabled = true;
            shape.shapeType = ParticleSystemShapeType.Sphere;
            shape.radius = ParticleSpreadMeters;
            _particleRenderer = particleObject.GetComponent<ParticleSystemRenderer>();
            if (hairMaterial != null)
            {
                _particleRenderer.sharedMaterial = hairMaterial;
            }

            _particleRenderer.shadowCastingMode = ShadowCastingMode.Off;
            _particleRenderer.enabled = enabled;
        }

        private void OnDeposited(HairDeposited deposited)
        {
            if (!isActiveAndEnabled)
            {
                return;
            }

            _lastText = "+" + CoinFormat.FormatAmount(deposited.CoinsEarned);
            _lidAnimating = true;
            _lidSeconds = 0f;
            _textAnimating = true;
            _textSeconds = 0f;
            if (_text != null && _textRenderer != null)
            {
                _text.text = _lastText;
                _textRenderer.enabled = true;
                PlaceText();
            }

            if (_particles != null)
            {
                _particles.Play();
                _particles.Emit(ParticleCount);
            }
        }

        private void Update()
        {
            var deltaSeconds = Time.deltaTime;
            if (_lidAnimating)
            {
                _lidSeconds += deltaSeconds;
                _lidAnimating = _lidSeconds < LidOpenSeconds + LidCloseSeconds;
                SetLidAngle(_lidAnimating ? LidAngle(_lidSeconds) : 0f);
            }

            if (_textAnimating)
            {
                _textSeconds += deltaSeconds;
                _textAnimating = _textSeconds < TextSeconds;
                if (_textAnimating)
                {
                    PlaceText();
                }
                else if (_textRenderer != null)
                {
                    _textRenderer.enabled = false;
                }
            }
        }

        private static float LidAngle(float seconds) =>
            seconds < LidOpenSeconds
                ? LidOpenDegrees * seconds / LidOpenSeconds
                : LidOpenDegrees * (1f - ((seconds - LidOpenSeconds) / LidCloseSeconds));

        private void SetLidAngle(float degrees)
        {
            _lidAngle = degrees;
            if (lidHinge != null)
            {
                // The lid extends forward (+z) from its hinge on the back edge, so a negative x rotation lifts its front.
                lidHinge.localRotation = _lidClosed * Quaternion.Euler(-degrees, 0f, 0f);
            }
        }

        private void PlaceText()
        {
            if (_text == null)
            {
                return;
            }

            var progress = Mathf.Clamp01(_textSeconds / TextSeconds);
            var textTransform = _text.transform;
            textTransform.localPosition = new Vector3(0f, TextStartHeightMeters + (TextRiseMeters * progress), 0f);
            var color = GoldenColor();
            color.a = 1f - progress;
            _text.color = color;
            var view = Camera.main;
            if (view != null)
            {
                // A TextMesh reads correctly when its forward axis points away from the viewer.
                textTransform.rotation = Quaternion.LookRotation(textTransform.position - view.transform.position);
            }
        }

        private void OnEnable()
        {
            if (_particleRenderer != null)
            {
                _particleRenderer.enabled = true;
            }
        }

        private void OnDisable()
        {
            _lidAnimating = false;
            _textAnimating = false;
            SetLidAngle(0f);
            if (_textRenderer != null)
            {
                _textRenderer.enabled = false;
            }

            if (_particles != null)
            {
                _particles.Clear();
            }

            if (_particleRenderer != null)
            {
                _particleRenderer.enabled = false;
            }
        }

        private void OnDestroy() => _deposited?.Dispose();
    }
}
