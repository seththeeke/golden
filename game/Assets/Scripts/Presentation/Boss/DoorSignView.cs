using System;
using Golden.Core.Boss;
using Golden.Core.Ids;
using Golden.Core.Session;
using UnityEngine;

namespace Golden.Presentation.Boss
{
    /// <summary>
    /// Hangs Goldie's sign from its rope hook tilted 8 degrees, and on <see cref="DoorGateReached"/> drops it to the floor over 0.5 s;
    /// a session that starts with the gate reached shows it on the floor already (docs/specs/27-final-boss.md rules 3.1.6 and 6).
    /// </summary>
    public sealed class DoorSignView : MonoBehaviour, IGameRootConsumer
    {
        /// <summary>The sign's tilt on its hook, in degrees.</summary>
        public const float TiltDegrees = 8f;

        /// <summary>How long the drop takes.</summary>
        public const float DropSeconds = 0.5f;

        /// <summary>The sign falls forward to lie flat on the floor.</summary>
        private const float LyingDegrees = 90f;

        private const float FloorClearance = 0.02f;

        [SerializeField] private string doorId = "";
        [SerializeField] private Transform? pivot;
        [SerializeField] private float floorY;

        private IDisposable? _reached;
        private bool _captured;
        private Vector3 _restPosition;
        private float _progress;
        private bool _dropping;

        /// <summary>0 hanging on the hook, 1 on the floor.</summary>
        public float DropFraction => _progress;

        /// <summary>True while the sign falls.</summary>
        public bool IsDropping => _dropping;

        /// <summary>True once the sign lies on the floor.</summary>
        public bool OnFloor => _progress >= 1f;

        /// <inheritdoc/>
        public void Bind(GameSession session)
        {
            Capture();
            _reached?.Dispose();
            _reached = null;
            _dropping = false;
            _progress = 0f;
            if (!IdFormat.IsValid(doorId))
            {
                Apply();
                return;
            }

            var id = new DoorId(doorId);
            _reached = session.Events.Subscribe<DoorGateReached>(reached =>
            {
                if (reached.Door == id && _progress < 1f)
                {
                    _dropping = true;
                }
            });
            if (session.Definition.Level.Doors.TryGet(id, out var door)
                && (session.Doors.IsOpen(id) || session.Hair.OverallCleanliness >= door.RequiredCleanliness))
            {
                _progress = 1f;
            }

            Apply();
        }

        /// <summary>Sets the serialized fields; for tests and the builders.</summary>
        internal void Configure(string door, Transform? signPivot, float floorHeight)
        {
            doorId = door;
            pivot = signPivot;
            floorY = floorHeight;
            _captured = false;
            Capture();
            Apply();
        }

        private void Awake() => Capture();

        private void Capture()
        {
            if (_captured || pivot == null)
            {
                return;
            }

            _captured = true;
            _restPosition = pivot.localPosition;
        }

        private void Update()
        {
            if (!_dropping)
            {
                return;
            }

            _progress = Mathf.Min(1f, _progress + (Time.deltaTime / DropSeconds));
            _dropping = _progress < 1f;
            Apply();
        }

        /// <summary>Places the pivot between its hook and the floor: an ease-in fall, the tilt giving way to lying flat.</summary>
        private void Apply()
        {
            if (pivot == null)
            {
                return;
            }

            var fall = _progress * _progress;
            var parent = pivot.parent;
            var restWorld = parent != null ? parent.TransformPoint(_restPosition) : _restPosition;
            var dropMeters = Mathf.Max(0f, restWorld.y - floorY - FloorClearance);
            var world = restWorld + (Vector3.down * (dropMeters * fall));
            pivot.localPosition = parent != null ? parent.InverseTransformPoint(world) : world;
            pivot.localRotation = Quaternion.Euler(LyingDegrees * fall, 0f, TiltDegrees * (1f - fall));
        }

        private void OnDestroy() => _reached?.Dispose();
    }
}
