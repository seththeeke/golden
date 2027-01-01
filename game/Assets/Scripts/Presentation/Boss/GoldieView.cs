using System.Collections.Generic;
using Golden.Core.Boss;
using Golden.Core.Session;
using UnityEngine;

namespace Golden.Presentation.Boss
{
    /// <summary>
    /// The gray-box Goldie (docs/specs/27-final-boss.md rule 7.5): the house's placeholder dog of boxes, built in code under this object
    /// with no collider, posed each frame from <see cref="BossEncounter.Goldie"/>: position, facing, scale and a pose per action. Once the
    /// campaign is complete she lies asleep in a small bed at the level's final bed point (rule 3.9.2).
    /// </summary>
    public sealed class GoldieView : MonoBehaviour, IGameRootConsumer
    {
        /// <summary>The house dog's size (docs/specs/23-house-graybox.md rule 3.14.8): Goldie at scale 1.</summary>
        public const float DogScale = 1.4f;

        private const float HipHeight = 0.3f;
        private const float StrollSwingDegrees = 20f;
        private const float StrollHertz = 2f;
        private const float RunSwingDegrees = 35f;
        private const float RunHertz = 4f;
        private const float BoundHopMeters = 0.25f;
        private const float DigSwingDegrees = 45f;
        private const float DigHertz = 6f;
        private const float DigPitchDegrees = 15f;
        private const float BarkHertz = 8f;
        private const float BarkDegrees = 12f;
        private const float PantHertz = 3f;
        private const float PantDegrees = 5f;
        private const float LookDegrees = 25f;
        private const float LookHertz = 0.5f;
        private const float RoarPitchDegrees = -30f;
        private const float HurlPitchDegrees = -20f;
        private const float WagDegrees = 30f;
        private const float WagHertz = 2.6f;
        private const float BellyUpLift = 0.55f;
        private const float AsleepDrop = 0.28f;
        private const float AsleepHeadDegrees = 25f;
        private const float BedRadius = 0.7f;
        private const float BedHeight = 0.12f;

        [SerializeField] private Material? coat;
        [SerializeField] private Material? bedMaterial;

        private readonly List<Renderer> _dogRenderers = new List<Renderer>();
        private readonly List<Transform> _legs = new List<Transform>();
        private GameSession? _session;
        private Transform? _model;
        private Transform? _head;
        private Transform? _tail;
        private Renderer? _bed;
        private float _seconds;
        private bool _built;

        /// <summary>The action the view shows.</summary>
        public GoldieAction Action { get; private set; } = GoldieAction.HIDDEN;

        /// <summary>True while any part of Goldie draws.</summary>
        public bool IsVisible => Action != GoldieAction.HIDDEN;

        /// <summary>The pose scale the view shows, 1 for her normal size.</summary>
        public float Scale { get; private set; } = 1f;

        /// <summary>True while the small bed under the sleeping Goldie draws.</summary>
        public bool BedVisible => _bed != null && _bed.enabled;

        /// <inheritdoc/>
        public void Bind(GameSession session)
        {
            EnsureBuilt();
            _session = session;
            Pose();
        }

        /// <summary>Sets the materials; for tests and the builders.</summary>
        internal void Configure(Material? coatMaterial, Material? bed)
        {
            coat = coatMaterial;
            bedMaterial = bed;
        }

        private void Awake() => EnsureBuilt();

        private void Update()
        {
            _seconds += Time.deltaTime;
            Pose();
        }

        private void Pose()
        {
            if (_session == null || _model == null)
            {
                return;
            }

            var pose = _session.Boss.Goldie;
            var boss = _session.Definition.Level.Boss;
            var position = pose.Position;
            var facing = (float)pose.FacingRadians * Mathf.Rad2Deg;
            var scale = (float)pose.Scale;
            var action = pose.Action;
            if (_session.State.Boss.CampaignComplete && boss != null)
            {
                position = boss.FinalBedPoint;
                var shot = boss.FinalShotPosition - boss.FinalBedPoint;
                facing = Mathf.Atan2(shot.X, shot.Z) * Mathf.Rad2Deg;
                scale = 1f;
                action = GoldieAction.ASLEEP;
            }

            Action = action;
            Scale = scale;
            var visible = action != GoldieAction.HIDDEN;
            foreach (var renderer in _dogRenderers)
            {
                renderer.enabled = visible;
            }

            if (_bed != null)
            {
                _bed.enabled = action == GoldieAction.ASLEEP;
            }

            if (!visible)
            {
                return;
            }

            transform.SetPositionAndRotation(new Vector3(position.X, position.Y, position.Z), Quaternion.Euler(0f, facing, 0f));
            transform.localScale = Vector3.one * Mathf.Max(0.01f, scale);
            ApplyAction(action);
        }

        /// <summary>Sets the model's lift and tilt, the legs, the head and the tail for <paramref name="action"/> at the view's running time.</summary>
        private void ApplyAction(GoldieAction action)
        {
            var modelLift = 0f;
            var modelRotation = Quaternion.identity;
            var legSwing = 0f;
            var frontOnly = false;
            var headRotation = Quaternion.identity;
            var wag = Mathf.Sin(2f * Mathf.PI * WagHertz * _seconds) * WagDegrees;
            switch (action)
            {
                case GoldieAction.STROLL:
                    legSwing = Swing(StrollSwingDegrees, StrollHertz);
                    break;
                case GoldieAction.RUN:
                    legSwing = Swing(RunSwingDegrees, RunHertz);
                    break;
                case GoldieAction.BOUND:
                    legSwing = Swing(RunSwingDegrees, RunHertz);
                    modelLift = Mathf.Abs(Mathf.Sin(Mathf.PI * RunHertz * _seconds)) * BoundHopMeters;
                    break;
                case GoldieAction.LOOK:
                    headRotation = Quaternion.Euler(0f, Swing(LookDegrees, LookHertz), 0f);
                    break;
                case GoldieAction.BARK:
                    headRotation = Quaternion.Euler(-Mathf.Abs(Swing(BarkDegrees, BarkHertz)), 0f, 0f);
                    break;
                case GoldieAction.PANT:
                    headRotation = Quaternion.Euler(Swing(PantDegrees, PantHertz), 0f, 0f);
                    break;
                case GoldieAction.DIG:
                    legSwing = Swing(DigSwingDegrees, DigHertz);
                    frontOnly = true;
                    modelRotation = Quaternion.Euler(DigPitchDegrees, 0f, 0f);
                    break;
                case GoldieAction.ROAR:
                    headRotation = Quaternion.Euler(RoarPitchDegrees, 0f, 0f);
                    break;
                case GoldieAction.HURL:
                    modelRotation = Quaternion.Euler(HurlPitchDegrees * Mathf.Abs(Mathf.Sin(Mathf.PI * _seconds)), 0f, 0f);
                    break;
                case GoldieAction.BELLY_UP:
                    modelRotation = Quaternion.Euler(0f, 0f, 180f);
                    modelLift = BellyUpLift * DogScale;
                    legSwing = Swing(StrollSwingDegrees, StrollHertz);
                    break;
                case GoldieAction.ASLEEP:
                    modelLift = -AsleepDrop * DogScale;
                    headRotation = Quaternion.Euler(AsleepHeadDegrees, 0f, 0f);
                    wag = 0f;
                    break;
            }

            _model!.localPosition = new Vector3(0f, modelLift + (action == GoldieAction.ASLEEP ? BedHeight : 0f), 0f);
            _model.localRotation = modelRotation;
            for (var i = 0; i < _legs.Count; i++)
            {
                var front = i < 2;
                var swing = frontOnly && !front ? 0f : legSwing;
                var sign = (i % 2 == 0) == front ? 1f : -1f;
                _legs[i].localRotation = Quaternion.Euler(sign * swing, 0f, 0f);
                _legs[i].localScale = new Vector3(1f, action == GoldieAction.ASLEEP ? 0.2f : 1f, 1f);
            }

            if (_head != null)
            {
                _head.localRotation = headRotation;
            }

            if (_tail != null)
            {
                _tail.localRotation = Quaternion.Euler(30f, wag, 0f);
            }
        }

        private float Swing(float degrees, float hertz) => Mathf.Sin(2f * Mathf.PI * hertz * _seconds) * degrees;

        /// <summary>Builds the dog of boxes of the house's rule 3.14.8 at <see cref="DogScale"/>, with pivots for the legs, the head and the tail, and the small bed; local +z is her nose.</summary>
        private void EnsureBuilt()
        {
            if (_built)
            {
                return;
            }

            _built = true;
            const float s = DogScale;
            _model = PrimitiveFactory.Empty("Model", transform, Vector3.zero);
            foreach (var (name, x, z) in new[] { ("LegFrontLeft", -0.1f, 0.22f), ("LegFrontRight", 0.1f, 0.22f), ("LegBackLeft", -0.1f, -0.22f), ("LegBackRight", 0.1f, -0.22f) })
            {
                var hip = PrimitiveFactory.Empty(name, _model, new Vector3(x * s, HipHeight * s, z * s));
                Part(PrimitiveType.Cube, "Leg", hip, new Vector3(0f, -0.15f * s, 0f), new Vector3(0.08f * s, 0.3f * s, 0.08f * s));
                _legs.Add(hip);
            }

            Part(PrimitiveType.Cube, "Body", _model, new Vector3(0f, 0.42f * s, -0.02f * s), new Vector3(0.26f * s, 0.24f * s, 0.6f * s));
            _head = PrimitiveFactory.Empty("Neck", _model, new Vector3(0f, 0.5f * s, 0.22f * s));
            Part(PrimitiveType.Cube, "Head", _head, new Vector3(0f, 0.03f * s, 0.08f * s), new Vector3(0.2f * s, 0.2f * s, 0.2f * s));
            Part(PrimitiveType.Cube, "Snout", _head, new Vector3(0f, -0.01f * s, 0.18f * s), new Vector3(0.1f * s, 0.08f * s, 0.1f * s));
            Part(PrimitiveType.Cube, "EarLeft", _head, new Vector3(-0.07f * s, 0.115f * s, 0.04f * s), new Vector3(0.05f * s, 0.07f * s, 0.05f * s));
            Part(PrimitiveType.Cube, "EarRight", _head, new Vector3(0.07f * s, 0.115f * s, 0.04f * s), new Vector3(0.05f * s, 0.07f * s, 0.05f * s));
            _tail = PrimitiveFactory.Empty("TailRoot", _model, new Vector3(0f, 0.5f * s, -0.28f * s));
            Part(PrimitiveType.Cube, "Tail", _tail, new Vector3(0f, 0f, -0.08f * s), new Vector3(0.04f * s, 0.04f * s, 0.2f * s));

            _bed = PrimitiveFactory.Create(PrimitiveType.Cylinder, "Bed", transform, bedMaterial, true);
            _bed.transform.localPosition = new Vector3(0f, BedHeight / 2f, 0f);
            _bed.transform.localScale = new Vector3(2f * BedRadius, BedHeight / 2f, 2f * BedRadius * 1.3f);
            _bed.enabled = false;
            foreach (var renderer in _dogRenderers)
            {
                renderer.enabled = false;
            }
        }

        private void Part(PrimitiveType type, string name, Transform parent, Vector3 localPosition, Vector3 localScale)
        {
            var renderer = PrimitiveFactory.Create(type, name, parent, coat, true);
            renderer.transform.localPosition = localPosition;
            renderer.transform.localScale = localScale;
            _dogRenderers.Add(renderer);
        }
    }
}
