using Golden.Core.Player;
using Golden.Core.Session;
using UnityEngine;
using Numerics = System.Numerics;

namespace Golden.Runtime.Player
{
    /// <summary>Moves the player's CharacterController (docs/specs/02-player-controller.md section 3.3).</summary>
    public sealed class PlayerMotor : MonoBehaviour, IGameRootConsumer
    {
        /// <summary>Vertical velocity while grounded and not rising, so the controller stays on slopes and steps.</summary>
        public const float GroundedVerticalVelocity = -2f;

        [SerializeField] private PlayerInputReader? input;
        [SerializeField] private CharacterController? controller;

        private GameSession? _session;
        private Numerics.Vector2 _horizontal;
        private float _vertical;

        /// <summary>True when the controller touched the ground on its last move.</summary>
        public bool IsGrounded => controller != null && controller.isGrounded;

        /// <summary>The current velocity in world space.</summary>
        public Vector3 Velocity => new Vector3(_horizontal.X, _vertical, _horizontal.Y);

        /// <inheritdoc/>
        public void Bind(GameSession session) => _session = session;

        /// <summary>Moves the controller to <paramref name="position"/> at rest; for tests and spawning.</summary>
        public void Teleport(Vector3 position)
        {
            if (controller == null)
            {
                return;
            }

            controller.enabled = false;
            transform.position = position;
            controller.enabled = true;
            _horizontal = Numerics.Vector2.Zero;
            _vertical = 0f;
        }

        private void Update()
        {
            if (_session == null || input == null || controller == null)
            {
                return;
            }

            if (_session.Paused || input.HasUiOwner)
            {
                _horizontal = Numerics.Vector2.Zero;
                return;
            }

            var player = _session.Definition.Player;
            var dt = Time.deltaTime;
            var grounded = controller.isGrounded;

            var move = input.Input.Gameplay.Move.ReadValue<Vector2>();
            var clamped = MovementMath.ClampInput(new Numerics.Vector2(move.x, move.y));
            var speed = (float)MovementMath.TargetSpeed(_session.Stats.MoveSpeedMetersPerSecond, false, player.SprintMultiplier);
            var world = ((transform.right * clamped.X) + (transform.forward * clamped.Y)) * speed;
            var acceleration = player.GroundAccelerationMetersPerSecond2 * (grounded ? 1.0 : player.AirControl);
            _horizontal = MovementMath.Accelerate(_horizontal, new Numerics.Vector2(world.x, world.z), acceleration, dt);

            if (grounded && _vertical <= 0f)
            {
                _vertical = GroundedVerticalVelocity;
            }
            else
            {
                _vertical -= (float)(player.GravityMetersPerSecond2 * dt);
            }

            controller.Move(Velocity * dt);
        }
    }
}
