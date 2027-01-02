using System;
using System.Collections.Generic;
using Golden.Core.Boss;
using Golden.Core.Session;
using Golden.Presentation.Hair;
using UnityEngine;

namespace Golden.Presentation.Boss
{
    /// <summary>
    /// Goldie (docs/specs/27-final-boss.md rule 7.5, docs/specs/29-goldie-art.md section 3.3): posed each frame from
    /// <see cref="BossEncounter.Goldie"/>, position, facing and scale, and animated by <see cref="GoldieMotion"/>, each action blending into the
    /// next, her eyes on the player, her lids blinking, and <see cref="GoldieFx"/> throwing dust, dirt and fur as she moves. With no Blender
    /// model configured she is the house's placeholder dog of boxes. Once the campaign is complete she lies asleep in a small bed at the
    /// level's final bed point (rule 3.9.2).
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
        [SerializeField] private Transform? model;
        [SerializeField] private Renderer[] sleepBed = Array.Empty<Renderer>();
        [SerializeField] private HairVisualConfig? hairConfig;
        [SerializeField] private Material? fxDot;
        [SerializeField] private Material? fxRing;
        [SerializeField] private Material? fxSparkle;
        private const float BlendSeconds = 0.3f;

        /// <summary>The cushion's height over the floor, as a share of the bed's.</summary>
        private const float BedCushion = 0.55f;
        private readonly GoldieRig.Frame _pose = new GoldieRig.Frame();
        private readonly GoldieRig.Frame _from = new GoldieRig.Frame();
        private readonly GoldieRig.Frame _target = new GoldieRig.Frame();
        private GoldieRig? _rig;
        private GoldieFx? _fx;
        private IDisposable? _launches;
        private GoldieAction _current = GoldieAction.HIDDEN;
        private float _actionSeconds;
        private float _blend = 1f;
        private float _hurl;
        private float _nextBlink = 2f;
        private float _blink;
        private float _lastEvent;
        private float _lastScale = 1f;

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
        public bool BedVisible => sleepBed.Length > 0 ? sleepBed[0].enabled : _bed != null && _bed.enabled;

        /// <summary>True when the Blender Goldie and her full rig draw in place of the dog of boxes.</summary>
        public bool Rigged => _rig != null && _rig.Complete;

        /// <summary>The rig, for tests.</summary>
        internal GoldieRig? Rig => _rig;

        /// <inheritdoc/>
        public void Bind(GameSession session)
        {
            EnsureBuilt();
            _session = session;
            _launches?.Dispose();
            _launches = session.Events.Subscribe<HairballLaunched>(_ => _hurl = 1f);
            Pose();
        }

        /// <summary>Sets the Blender model under this object, the small bed she sleeps in, the hair she sheds and her effects' materials; for the builders.</summary>
        internal void ConfigureModel(Transform? dog, Renderer[] bed, HairVisualConfig? hair, Material? dot, Material? ring, Material? sparkle)
        {
            model = dog;
            sleepBed = bed;
            hairConfig = hair;
            fxDot = dot;
            fxRing = ring;
            fxSparkle = sparkle;
        }

        private void OnDestroy() => _launches?.Dispose();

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
            _actionSeconds += Time.deltaTime;
            _hurl = Mathf.Max(0f, _hurl - (Time.deltaTime * 3.5f));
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
                _bed.enabled = action == GoldieAction.ASLEEP && sleepBed.Length == 0;
            }

            foreach (var renderer in sleepBed)
            {
                renderer.enabled = action == GoldieAction.ASLEEP;
            }

            if (!visible)
            {
                _current = GoldieAction.HIDDEN;
                return;
            }

            // Over her bed she stands, rolls and sleeps on its cushion, not inside it (docs/specs/29-goldie-art.md rule 3.3.6).
            var lift = 0f;
            if (boss != null && !_session.State.Boss.CampaignComplete)
            {
                var dx = (position.X - boss.BedCenter.X) / Mathf.Max(0.01f, boss.BedHalfExtents.X);
                var dz = (position.Z - boss.BedCenter.Z) / Mathf.Max(0.01f, boss.BedHalfExtents.Z);
                var inside = 1f - Mathf.InverseLerp(0.75f, 1f, Mathf.Sqrt((dx * dx) + (dz * dz)));
                lift = inside * boss.BedHalfExtents.Y * 2f * BedCushion;
            }

            transform.SetPositionAndRotation(new Vector3(position.X, position.Y + lift, position.Z), Quaternion.Euler(0f, facing, 0f));
            transform.localScale = Vector3.one * Mathf.Max(0.01f, scale);
            if (_rig != null)
            {
                Animate(action, scale);
            }
            else
            {
                ApplyAction(action);
            }
        }

        /// <summary>Poses the rig: the action's motion blended from the last pose, the eyes on the camera, a blink now and then, and the action's effects.</summary>
        private void Animate(GoldieAction action, float scale)
        {
            if (action != _current)
            {
                _from.CopyFrom(_pose);
                _current = action;
                _actionSeconds = 0f;
                _lastEvent = -1f;
                _blend = 0f;
            }

            var context = new GoldieMotion.Context { Hurl = _hurl };
            var camera = Camera.main;
            if (camera != null && _rig!.Joint(GoldieRig.Head) is Transform head)
            {
                var local = transform.InverseTransformDirection(camera.transform.position - head.position);
                context.LookYaw = Mathf.Atan2(local.x, local.z) * Mathf.Rad2Deg;
                context.LookPitch = Mathf.Atan2(local.y, new Vector2(local.x, local.z).magnitude) * Mathf.Rad2Deg;
            }

            var lids = GoldieMotion.Evaluate(action, _actionSeconds, _seconds, context, _target);
            _blend = Mathf.Min(1f, _blend + (Time.deltaTime / BlendSeconds));
            _pose.CopyFrom(_from);
            _pose.BlendToward(_target, _blend * _blend * (3f - (2f * _blend)));

            // Blinks: now and then, quick.
            _nextBlink -= Time.deltaTime;
            if (_nextBlink <= 0f)
            {
                _blink = 0.14f;
                _nextBlink = UnityEngine.Random.Range(1.8f, 4.5f);
            }

            _blink = Mathf.Max(0f, _blink - Time.deltaTime);
            var blink = _blink > 0f ? Mathf.Sin(_blink / 0.14f * Mathf.PI) : 0f;
            var lid = GoldieMotion.LidDegrees(Mathf.Max(lids, blink));
            _pose.Rotate(GoldieRig.LidL, lid);
            _pose.Rotate(GoldieRig.LidR, lid);
            _rig!.Apply(_pose);
            Effects(action, scale);
            _lastScale = scale;
        }

        /// <summary>Dust, dirt, fur and sparkles on the action's beats.</summary>
        private void Effects(GoldieAction action, float scale)
        {
            _fx ??= new GoldieFx(transform.parent != null ? transform.parent : transform, fxDot, fxRing, fxSparkle, hairConfig);
            var size = scale * DogScale;
            var t = _actionSeconds;
            var feet = transform.position;
            bool Crossed(float at) => _lastEvent < at && t >= at;
            switch (action)
            {
                case GoldieAction.RUN:
                    if (Mathf.Repeat(t, 1f / 3.2f) < Time.deltaTime)
                    {
                        _fx.Dust(feet - (transform.forward * 0.2f * size), size, 4);
                    }

                    if (Mathf.Repeat(t, 0.16f) < Time.deltaTime)
                    {
                        _fx.Hair(transform.position + (transform.up * 0.45f * size) - (transform.forward * 0.3f * size), size, 1, 0.1f);
                    }

                    break;
                case GoldieAction.BOUND:
                    if (Mathf.Repeat(t + 0.15f, 1f / 1.7f) < Time.deltaTime)
                    {
                        _fx.Dust(feet, size, 10);
                    }

                    break;
                case GoldieAction.BARK:
                    foreach (var at in GoldieMotion.BarkTimes)
                    {
                        if (Crossed(at))
                        {
                            _fx.Shockwave(feet + (transform.forward * 0.5f * size), size, new Color(1f, 0.85f, 0.5f, 0.8f), 2.5f);
                        }
                    }

                    break;
                case GoldieAction.GROW:
                    if (t > GoldieMotion.ShakeStart && t < GoldieMotion.ShakeEnd && Mathf.Repeat(t, 0.05f) < Time.deltaTime)
                    {
                        _fx.Hair(transform.position + (transform.up * 0.42f * size), size, 2, 0.35f);
                    }

                    if (Crossed(GoldieMotion.GrowBark))
                    {
                        _fx.Shockwave(feet, size, new Color(1f, 0.8f, 0.4f, 0.9f), 4f);
                        _fx.Sparkle(transform.position + (transform.up * 0.5f * size), size, 30, new Color(1.6f, 1.2f, 0.5f));
                    }

                    if (scale > _lastScale + 0.001f && Mathf.Repeat(t, 0.1f) < Time.deltaTime)
                    {
                        _fx.Dust(feet, size, 8);
                    }

                    break;
                case GoldieAction.DIG:
                    if (Mathf.Repeat(t, 1f / GoldieMotion.DigHertz) < Time.deltaTime)
                    {
                        _fx.Dig(transform.position + (transform.forward * 0.25f * size), -transform.forward, size);
                    }

                    break;
                case GoldieAction.ROAR:
                    if (Crossed(GoldieMotion.RoarAt))
                    {
                        _fx.Shockwave(feet, size, new Color(1.2f, 0.5f, 1.6f, 0.9f), 6f);
                        _fx.Hair(transform.position + (transform.up * 0.5f * size), size, 14, 0.5f);
                    }

                    break;
                case GoldieAction.HURL:
                    if (_hurl > 0.95f)
                    {
                        _fx.Hair(transform.position + (transform.up * 0.65f * size) + (transform.forward * 0.5f * size), size, 3, 0.15f);
                    }

                    break;
                case GoldieAction.BELLY_UP:
                    if (Mathf.Repeat(t, 0.25f) < Time.deltaTime)
                    {
                        _fx.Sparkle(transform.position + (transform.up * 0.5f * size), size, 3, new Color(1.6f, 0.6f, 0.9f));
                    }

                    break;
                case GoldieAction.SHRINK:
                    if (Mathf.Repeat(t, 0.08f) < Time.deltaTime)
                    {
                        _fx.Sparkle(transform.position + (transform.up * 0.4f * size), size, 2, new Color(1.5f, 1.2f, 0.6f));
                    }

                    break;
            }

            _lastEvent = t;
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
            if (model != null)
            {
                // The Blender Goldie: her parts nested into a rig, at the house dog's size.
                _model = model;
                _model.localScale = Vector3.one * DogScale;
                _rig = GoldieRig.Build(_model);
                foreach (var renderer in _model.GetComponentsInChildren<Renderer>(true))
                {
                    _dogRenderers.Add(renderer);
                    renderer.enabled = false;
                }

                foreach (var renderer in sleepBed)
                {
                    renderer.enabled = false;
                }

                return;
            }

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
