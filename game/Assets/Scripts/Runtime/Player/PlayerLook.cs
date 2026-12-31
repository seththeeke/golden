using Golden.Core.Session;
using UnityEngine;

namespace Golden.Runtime.Player
{
    /// <summary>Turns the body with yaw and the camera pivot with pitch from the mouse and the arrow keys (docs/specs/02-player-controller.md section 3.4).</summary>
    public sealed class PlayerLook : MonoBehaviour, IGameRootConsumer
    {
        [SerializeField] private PlayerInputReader? input;
        [SerializeField] private Transform? cameraPivot;
        [SerializeField] private float pitchLimitDegrees = 85f;

        private GameSession? _session;
        private float _pitch;
        private Camera? _camera;

        /// <summary>The player's camera.</summary>
        public Camera ViewCamera => _camera != null ? _camera : _camera = GetComponentInChildren<Camera>();

        /// <summary>The camera pitch in degrees, positive looking down.</summary>
        public float Pitch => _pitch;

        /// <inheritdoc/>
        public void Bind(GameSession session) => _session = session;

        /// <summary>Faces <paramref name="point"/>: yaw on the body, pitch on the pivot; for tests and scripted views.</summary>
        internal void LookAt(Vector3 point)
        {
            var direction = point - ViewCamera.transform.position;
            var flat = new Vector3(direction.x, 0f, direction.z);
            transform.rotation = Quaternion.LookRotation(flat.sqrMagnitude > 0f ? flat : transform.forward, Vector3.up);
            _pitch = Mathf.Clamp(-Mathf.Atan2(direction.y, flat.magnitude) * Mathf.Rad2Deg, -pitchLimitDegrees, pitchLimitDegrees);
            if (cameraPivot != null)
            {
                cameraPivot.localRotation = Quaternion.Euler(_pitch, 0f, 0f);
            }
        }

        /// <summary>Sets the body yaw and the clamped camera pitch directly, both in degrees; a development affordance used only by scenarios (docs/specs/11-playground.md rule 3.3.4).</summary>
        public void SetAim(float yawDegrees, float pitchDegrees)
        {
            transform.rotation = Quaternion.Euler(0f, yawDegrees, 0f);
            _pitch = Mathf.Clamp(pitchDegrees, -pitchLimitDegrees, pitchLimitDegrees);
            if (cameraPivot != null)
            {
                cameraPivot.localRotation = Quaternion.Euler(_pitch, 0f, 0f);
            }
        }

        private void Update()
        {
            if (_session == null || input == null || cameraPivot == null || _session.Paused || input.HasUiOwner)
            {
                return;
            }

            var player = _session.Definition.Player;
            var gameplay = input.Input.Gameplay;
            var mouse = gameplay.Look.ReadValue<Vector2>() * (float)player.LookSensitivityDegreesPerCount;
            var keys = gameplay.LookKeys.ReadValue<Vector2>() * (float)(player.KeyLookDegreesPerSecond * Time.deltaTime);
            var delta = mouse + keys;
            transform.Rotate(0f, delta.x, 0f, Space.World);
            _pitch = Mathf.Clamp(_pitch - delta.y, -pitchLimitDegrees, pitchLimitDegrees);
            cameraPivot.localRotation = Quaternion.Euler(_pitch, 0f, 0f);
        }
    }
}
