using System;
using Golden.Core.Goldie;
using Golden.Core.Session;
using Golden.Presentation.Boss;
using UnityEngine;

namespace Golden.Presentation.Goldie
{
    /// <summary>
    /// Goldie around the house (docs/specs/20-goldie-store.md): the rigged Blender Goldie at <see cref="GoldieStory.Current"/>, posed for the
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
        internal void Configure(Transform? dog, Renderer[] stand)
        {
            model = dog;
            replaces = stand;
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
            IsVisible = spot != null && _rig != null;
            foreach (var renderer in _renderers)
            {
                renderer.enabled = IsVisible;
            }

            if (spot == null || _rig == null || _face == null)
            {
                _spot = "";
                return;
            }

            if (spot.Id != _spot)
            {
                _spot = spot.Id;
                _spotSeconds = 0f;
            }

            _spotSeconds += deltaSeconds;
            _clock += deltaSeconds;
            var upsideDown = spot.Pose == GoldieSpotPose.HANG_PEEK;
            transform.SetPositionAndRotation(new Vector3(spot.Position.X, spot.Position.Y, spot.Position.Z), Quaternion.Euler(0f, (float)spot.YawDegrees, upsideDown ? 180f : 0f));

            // Her head follows the player around the room, easing after them rather than snapping.
            var camera = Camera.main;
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
            var face = GoldieMotion.EvaluateSpot(spot.Pose, _session!.Goldie.Mood, _spotSeconds, _clock, context, _frame);
            _rig.Apply(_frame);
            _face.Apply(face, deltaSeconds);
        }
    }
}
