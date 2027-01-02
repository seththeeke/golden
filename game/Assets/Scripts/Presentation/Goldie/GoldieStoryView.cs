using System;
using Golden.Core.Goldie;
using Golden.Core.Session;
using Golden.Presentation.Boss;
using UnityEngine;

namespace Golden.Presentation.Goldie
{
    /// <summary>
    /// Goldie around the house (docs/specs/20-goldie-story.md): the rigged Blender Goldie at <see cref="GoldieStory.Current"/>, posed for the
    /// spot and her mood, her head and eyes following the player wherever they walk in the room, blinking, her lids happy or cross with
    /// her mood. A spot that hangs her upside down turns her over. While she is seen nowhere she draws nothing. The house's static dog
    /// skin gives way to her.
    /// </summary>
    public sealed class GoldieStoryView : MonoBehaviour, IGameRootConsumer
    {
        /// <summary>The house dog's size: Goldie at scale 1 (docs/specs/23-house-graybox.md rule 3.14.8).</summary>
        public const float DogScale = 1.4f;
        private const float HeadTurnPerSecond = 4f;

        [SerializeField] private Transform? model;
        [SerializeField] private Renderer[] replaces = Array.Empty<Renderer>();
        [SerializeField] private SpotMotion[] motions = Array.Empty<SpotMotion>();
        private const float RunMetersPerSecond = 7f;
        private const float StillMeters = 0.15f;
        private Vector3 _trackPosition;
        private bool _tracking;
        private bool _passed;
        private int _gate = -1;
        private readonly GoldieRig.Frame _frame = new GoldieRig.Frame();
        private GameSession? _session;
        private GoldieRig? _rig;
        private GoldieFace? _face;
        private Renderer[] _renderers = Array.Empty<Renderer>();
        private string _spot = "";
        private float _spotSeconds;
        private float _clock;
        private float _lookYaw;
        private float _lookPitch;

        /// <summary>The spot she is drawn at, or empty.</summary>
        public string ShownSpot => _spot;

        /// <summary>Where she is drawn, for tests.</summary>
        public Vector3 ShownPosition => transform.position;

        /// <summary>True once the player has passed a corner spot this visit, so she is gone from it.</summary>
        public bool Passed => _passed;

        /// <summary>True while she draws.</summary>
        public bool IsVisible { get; private set; }

        /// <summary>How far her head and eyes are turned toward the player, in degrees, for tests.</summary>
        public float LookYaw => _lookYaw;

        /// <summary>The rig, for tests.</summary>
        internal GoldieRig? Rig => _rig;

        /// <summary>Her eyelids, for tests.</summary>
        internal GoldieFace? Face => _face;

        /// <inheritdoc/>
        public void Bind(GameSession session)
        {
            Build();
            _session = session;
            foreach (var renderer in replaces)
            {
                if (renderer != null)
                {
                    renderer.enabled = false;
                }
            }

            Pose(0f);
        }

        /// <summary>Sets her dressed model and the renderers she replaces; for the builders.</summary>
        internal void Configure(Transform? dog, Renderer[] stand, SpotMotion[]? spotMotions = null)
        {
            model = dog;
            replaces = stand;
            motions = spotMotions ?? Array.Empty<SpotMotion>();
        }

        private void Awake() => Build();

        private void Build()
        {
            if (_rig != null || model == null)
            {
                return;
            }

            model.localScale = Vector3.one * DogScale;
            _rig = GoldieRig.Build(model);
            _face = new GoldieFace(_rig);
            _renderers = model.GetComponentsInChildren<Renderer>(true);
        }

        private void Update() => Pose(Time.deltaTime);

        private void Pose(float deltaSeconds)
        {
            var spot = _session?.Goldie.Current;
            if (spot != null && spot.Id != _spot)
            {
                _spot = spot.Id;
                _spotSeconds = 0f;
                _passed = false;
                _tracking = false;
                _gate = -1;
            }

            var camera = Camera.main;
            var player = camera != null ? camera.transform.position : transform.position;
            var position = spot == null ? Vector3.zero : new Vector3(spot.Position.X, spot.Position.Y, spot.Position.Z);
            var yawDegrees = spot == null ? 0f : (float)spot.YawDegrees;
            var pose = spot?.Pose ?? GoldieSpotPose.STAND;
            var motion = spot == null ? null : Array.Find(motions, m => m.SpotId == spot.Id);
            if (motion != null)
            {
                Move(motion, player, deltaSeconds, ref position, ref yawDegrees, ref pose);
            }

            IsVisible = spot != null && _rig != null && !_passed;
            foreach (var renderer in _renderers)
            {
                renderer.enabled = IsVisible;
            }

            if (spot == null || _rig == null || _face == null)
            {
                _spot = "";
                return;
            }

            _spotSeconds += deltaSeconds;
            _clock += deltaSeconds;
            var upsideDown = pose == GoldieSpotPose.HANG_PEEK;
            transform.SetPositionAndRotation(position, Quaternion.Euler(0f, yawDegrees, upsideDown ? 180f : 0f));

            // Her head follows the player around the room, easing after them rather than snapping.
            var head = _rig.Joint(GoldieRig.Head);
            if (camera != null && head != null)
            {
                var local = transform.InverseTransformDirection(camera.transform.position - head.position);
                var yaw = Mathf.Atan2(local.x, local.z) * Mathf.Rad2Deg;
                var pitch = Mathf.Atan2(local.y, new Vector2(local.x, local.z).magnitude) * Mathf.Rad2Deg;
                var ease = deltaSeconds <= 0f ? 1f : 1f - Mathf.Exp(-HeadTurnPerSecond * deltaSeconds);
                _lookYaw = Mathf.LerpAngle(_lookYaw, yaw, ease);
                _lookPitch = Mathf.Lerp(_lookPitch, pitch, ease);
            }

            var context = new GoldieMotion.Context { LookYaw = _lookYaw, LookPitch = _lookPitch };
            var face = GoldieMotion.EvaluateSpot(pose, _session!.Goldie.Mood, _spotSeconds, _clock, context, _frame);
            _rig.Apply(_frame);
            _face.Apply(face, deltaSeconds);
        }

        /// <summary>A spot that moves with the player (docs/specs/20-goldie-story.md section 2): the garden's gates, the game room's run, a hall's corner.</summary>
        private void Move(SpotMotion motion, Vector3 player, float deltaSeconds, ref Vector3 position, ref float yawDegrees, ref GoldieSpotPose pose)
        {
            switch (motion.Kind)
            {
                case SpotMotionKind.GATES:
                    // Each gate crossed along the axis flashes her to the next place.
                    var coordinate = player[motion.Axis];
                    var gate = 0;
                    foreach (var line in motion.Gates)
                    {
                        gate += coordinate >= line ? 1 : 0;
                    }

                    gate = Mathf.Clamp(gate, 0, motion.Anchors.Length - 1);
                    if (gate != _gate)
                    {
                        _gate = gate;
                        _spotSeconds = 0f;
                    }

                    position = motion.Anchors[gate];
                    yawDegrees = motion.Yaws[Mathf.Min(gate, motion.Yaws.Length - 1)];
                    break;
                case SpotMotionKind.TRACK:
                    // She runs along the windows to stay level with the player.
                    var a = motion.Anchors[0];
                    var b = motion.Anchors[1];
                    var along = b - a;
                    var t = Mathf.Clamp01(Vector3.Dot(player - a, along) / Mathf.Max(1e-4f, along.sqrMagnitude));
                    var target = a + (along * t);
                    if (!_tracking)
                    {
                        _trackPosition = target;
                        _tracking = true;
                    }

                    var step = target - _trackPosition;
                    var moving = step.magnitude > StillMeters;
                    _trackPosition = Vector3.MoveTowards(_trackPosition, target, RunMetersPerSecond * deltaSeconds);
                    position = _trackPosition;
                    if (moving)
                    {
                        yawDegrees = Mathf.Atan2(step.x, step.z) * Mathf.Rad2Deg;
                        pose = GoldieSpotPose.RUN_ALONG;
                    }
                    else
                    {
                        pose = GoldieSpotPose.STAND;
                    }

                    break;
                case SpotMotionKind.CORNER:
                    // Once the player comes up to her corner she is gone from it for the rest of the visit.
                    var flat = new Vector2(player.x - position.x, player.z - position.z);
                    if (flat.magnitude < motion.VanishMeters)
                    {
                        _passed = true;
                    }

                    break;
            }
        }
    }

    /// <summary>How a spot moves with the player.</summary>
    public enum SpotMotionKind
    {
        /// <summary>Fixed places, one after each gate line crossed along an axis.</summary>
        GATES,

        /// <summary>Along the line between two anchors, level with the player.</summary>
        TRACK,

        /// <summary>At its corner until the player comes within reach, then gone for the visit.</summary>
        CORNER,
    }

    /// <summary>One spot's movement, set by the builders.</summary>
    [Serializable]
    public sealed class SpotMotion
    {
        public string SpotId = "";
        public SpotMotionKind Kind;
        public Vector3[] Anchors = Array.Empty<Vector3>();
        public float[] Yaws = Array.Empty<float>();
        public float[] Gates = Array.Empty<float>();
        public int Axis = 2;
        public float VanishMeters = 3f;
    }
}
