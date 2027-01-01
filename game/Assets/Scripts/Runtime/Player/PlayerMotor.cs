using Golden.Core.Player;
using Golden.Core.Session;
using Golden.Core.Shell;
using UnityEngine;
using Numerics = System.Numerics;

namespace Golden.Runtime.Player
{
    /// <summary>Moves the player's CharacterController (docs/specs/02-player-controller.md section 3.3) and publishes its steps, jumps and landings (docs/specs/12-audio-feedback.md rules 3.3.1 and 3.3.2).</summary>
    public sealed class PlayerMotor : MonoBehaviour, IGameRootConsumer
    {
        /// <summary>Vertical velocity while grounded and not rising, so the controller stays on slopes and steps.</summary>
        public const float GroundedVerticalVelocity = -2f;

        [SerializeField] private PlayerInputReader? input;
        [SerializeField] private CharacterController? controller;

        private GameSession? _session;
        private CoyoteTimer? _coyote;
        private StrideCounter? _stride;
        private Numerics.Vector2 _horizontal;
        private float _vertical;
        private bool _airborne;
        private float _peakHeight;

        /// <summary>True when the controller touched the ground on its last move.</summary>
        public bool IsGrounded => controller != null && controller.isGrounded;

        /// <summary>While true the player takes no horizontal input and cannot jump; gravity still applies (docs/specs/27-final-boss.md rule 3.4.2).</summary>
        public bool MovementLocked { get; set; }

        /// <summary>The current velocity in world space.</summary>
        public Vector3 Velocity => new Vector3(_horizontal.X, _vertical, _horizontal.Y);

        /// <inheritdoc/>
        public void Bind(GameSession session)
        {
            _session = session;
            _coyote = new CoyoteTimer(session.Definition.Player.CoyoteTimeSeconds);
            _stride = new StrideCounter(session.Definition.Player.StrideMeters);
            _airborne = false;
        }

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
            _coyote?.Reset();
            _stride?.Reset();
            _airborne = false;
        }

        private void Update()
        {
            if (_session == null || _coyote == null || _stride == null || input == null || controller == null)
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
            var gameplay = input.Input.Gameplay;
            _coyote.Update(grounded, dt);

            if (MovementLocked)
            {
                _horizontal = Numerics.Vector2.Zero;
            }
            else
            {
                var move = gameplay.Move.ReadValue<Vector2>();
                var clamped = MovementMath.ClampInput(new Numerics.Vector2(move.x, move.y));
                var speed = (float)MovementMath.TargetSpeed(_session.Stats.MoveSpeedMetersPerSecond, gameplay.Sprint.IsPressed(), player.SprintMultiplier);
                var world = ((transform.right * clamped.X) + (transform.forward * clamped.Y)) * speed;
                var acceleration = player.GroundAccelerationMetersPerSecond2 * (grounded ? 1.0 : player.AirControl);
                _horizontal = MovementMath.Accelerate(_horizontal, new Numerics.Vector2(world.x, world.z), acceleration, dt);
            }

            if (grounded && _vertical <= 0f)
            {
                _vertical = GroundedVerticalVelocity;
            }
            else
            {
                _vertical -= (float)(player.GravityMetersPerSecond2 * dt);
            }

            if (!MovementLocked && gameplay.Jump.WasPressedThisFrame() && _coyote.CanJump)
            {
                _vertical = (float)MovementMath.JumpVelocity(player.JumpHeightMeters, player.GravityMetersPerSecond2);
                _coyote.ConsumeJump();
                _session.Events.Publish(new PlayerJumped());
            }

            var before = transform.position;
            var flags = controller.Move(Velocity * dt);
            if ((flags & CollisionFlags.Above) != 0 && _vertical > 0f)
            {
                _vertical = 0f;
            }

            TrackGround(before, transform.position, controller.isGrounded);
        }

        /// <summary>Publishes landings and footsteps for one move from <paramref name="before"/> to <paramref name="after"/>.</summary>
        private void TrackGround(Vector3 before, Vector3 after, bool grounded)
        {
            if (_session == null || _stride == null)
            {
                return;
            }

            if (!grounded)
            {
                if (!_airborne)
                {
                    _airborne = true;
                    _peakHeight = Mathf.Max(before.y, after.y);
                    _stride.Reset();
                }
                else
                {
                    _peakHeight = Mathf.Max(_peakHeight, after.y);
                }

                return;
            }

            if (_airborne)
            {
                _airborne = false;
                _session.Events.Publish(new PlayerLanded(_peakHeight - after.y));
            }

            var horizontal = new Vector2(after.x - before.x, after.z - before.z).magnitude;
            var steps = _stride.Advance(horizontal);
            for (var i = 0; i < steps; i++)
            {
                _session.Events.Publish(new PlayerStepped());
            }
        }
    }
}
