using Golden.Core.Session;
using UnityEngine;

namespace Golden.Runtime.Player
{
    /// <summary>Turns the body with yaw and the camera pivot with pitch (docs/specs/02-player-controller.md section 3.4).</summary>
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

        private void Update()
        {
            if (_session == null || input == null || cameraPivot == null || _session.Paused || input.HasUiOwner)
            {
                return;
            }

            var delta = input.Input.Gameplay.Look.ReadValue<Vector2>() * (float)_session.Definition.Player.LookSensitivityDegreesPerCount;
            transform.Rotate(0f, delta.x, 0f, Space.World);
            _pitch = Mathf.Clamp(_pitch - delta.y, -pitchLimitDegrees, pitchLimitDegrees);
            cameraPivot.localRotation = Quaternion.Euler(_pitch, 0f, 0f);
        }
    }
}
