using System;
using System.Collections.Generic;
using Golden.Core.Collection;
using Golden.Core.Equipment;
using Golden.Core.Session;
using Golden.Runtime.Player;
using UnityEngine;
using Numerics = System.Numerics;

namespace Golden.Runtime.Collection
{
    /// <summary>Throws the pocket black holes: the throw, the physical flight and the landing (docs/specs/16-equipment-tiers.md rules 3.6.1 to 3.6.3).</summary>
    public sealed class BlackHoleLauncher : MonoBehaviour, IGameRootConsumer
    {
        /// <summary>How far in front of the camera a body leaves the hand.</summary>
        public const float ThrowForwardMeters = 0.5f;

        /// <summary>How far above the camera's forward the throw is tilted.</summary>
        public const float LaunchTiltDegrees = 15f;

        /// <summary>The body's collider radius: a sphere 0.25 m across.</summary>
        public const float BodyRadiusMeters = 0.125f;

        /// <summary>The body's mass.</summary>
        public const float BodyMassKilograms = 0.5f;

        /// <summary>How high above the point it hit a landed body hovers.</summary>
        public const float HoverMeters = 0.6f;

        /// <summary>How long a landed body takes to rise to its hover point.</summary>
        public const float RiseSeconds = 0.3f;

        /// <summary>The built-in Ignore Raycast layer, so focus and collection rays pass through a body.</summary>
        public const int BodyLayer = 2;

        private const float GroundProbeMeters = 5f;
        private const int GroundMask = (1 << 6) | (1 << 7) | (1 << 9);

        [SerializeField] private PlayerInputReader? input;
        [SerializeField] private PlayerLook? look;

        private readonly Dictionary<int, Flight> _flights = new Dictionary<int, Flight>();
        private readonly List<Collider> _playerColliders = new List<Collider>();
        private GameSession? _session;
        private IDisposable? _landed;
        private IDisposable? _collapsed;

        /// <summary>Bodies this launcher has spawned that have not collapsed yet.</summary>
        public int LiveBodies => _flights.Count;

        /// <summary>The result of the last throw tried; <c>NOT_A_THROWER</c> before any.</summary>
        public ThrowOutcome LastOutcome { get; private set; } = ThrowOutcome.NOT_A_THROWER;

        /// <summary>The physical body standing for simulation body <paramref name="id"/>, or null.</summary>
        public Rigidbody? BodyOf(int id) => _flights.TryGetValue(id, out var flight) ? flight.Body : null;

        /// <summary>Where the throw of simulation body <paramref name="id"/> started; <c>Vector3.zero</c> for an unknown id.</summary>
        public Vector3 OriginOf(int id) => _flights.TryGetValue(id, out var flight) ? flight.Origin : Vector3.zero;

        /// <inheritdoc/>
        public void Bind(GameSession session)
        {
            Unsubscribe();
            DestroyBodies();
            _session = session;
            _landed = session.Events.Subscribe<BlackHoleLanded>(OnLanded);
            _collapsed = session.Events.Subscribe<BlackHoleCollapsed>(OnCollapsed);
        }

        /// <summary>Sets the serialized fields; for tests and the playground builder.</summary>
        internal void Configure(PlayerInputReader? reader, PlayerLook? playerLook)
        {
            input = reader;
            look = playerLook;
        }

        /// <summary>The speed that carries a throw tilted <see cref="LaunchTiltDegrees"/> up from <paramref name="heightMeters"/> above flat ground to <paramref name="rangeMeters"/> away under <paramref name="gravity"/>; 0 for no range or no gravity.</summary>
        public static float LaunchSpeed(float rangeMeters, float heightMeters, float gravity)
        {
            if (!(rangeMeters > 0f) || !(gravity > 0f))
            {
                return 0f;
            }

            var angle = LaunchTiltDegrees * Mathf.Deg2Rad;
            var cos = Mathf.Cos(angle);
            var denominator = 2f * cos * cos * (Mathf.Max(0f, heightMeters) + (rangeMeters * Mathf.Tan(angle)));
            return Mathf.Sqrt(gravity * rangeMeters * rangeMeters / denominator);
        }

        /// <summary>A body's first collision; called by <see cref="BlackHoleBody"/>.</summary>
        internal void BodyHit(int id, Collision collision)
        {
            if (!_flights.TryGetValue(id, out var flight) || !flight.Flying)
            {
                return;
            }

            var point = collision.contactCount > 0 ? collision.GetContact(0).point : flight.Body.position;
            LandAt(flight, point);
        }

        private void Update()
        {
            if (_session == null || input == null || look == null)
            {
                return;
            }

            if (_session.Loadout.Equipped.Activation != Activation.THROW || _session.Paused || input.HasUiOwner)
            {
                return;
            }

            if (input.Input.Gameplay.UsePrimary.WasPressedThisFrame())
            {
                Throw(look.ViewCamera.transform);
            }
        }

        private void Throw(Transform view)
        {
            var blackHoles = _session!.BlackHoles;
            var origin = view.position + (view.forward * ThrowForwardMeters);
            var range = (float)blackHoles.EffectiveRangeMeters;
            LastOutcome = blackHoles.TryThrow(new Numerics.Vector3(origin.x, origin.y, origin.z), out var id);
            if (LastOutcome != ThrowOutcome.THROWN)
            {
                return;
            }

            var height = origin.y - look!.transform.position.y;
            var speed = LaunchSpeed(range, height, Physics.gravity.magnitude);
            var direction = Quaternion.AngleAxis(-LaunchTiltDegrees, view.right) * view.forward;
            _flights[id] = new Flight(id, Spawn(id, origin, direction * speed), origin, range);
        }

        private Rigidbody Spawn(int id, Vector3 origin, Vector3 velocity)
        {
            var body = new GameObject($"BlackHoleBody{id}") { layer = BodyLayer };
            body.transform.position = origin;
            var sphere = body.AddComponent<SphereCollider>();
            sphere.radius = BodyRadiusMeters;
            look!.GetComponentsInChildren(true, _playerColliders);
            foreach (var playerCollider in _playerColliders)
            {
                Physics.IgnoreCollision(sphere, playerCollider, true);
            }

            var rigidbody = body.AddComponent<Rigidbody>();
            rigidbody.mass = BodyMassKilograms;
            rigidbody.useGravity = true;
            rigidbody.collisionDetectionMode = CollisionDetectionMode.ContinuousDynamic;
            rigidbody.linearVelocity = velocity;
            body.AddComponent<BlackHoleBody>().Attach(this, id);
            return rigidbody;
        }

        private void FixedUpdate()
        {
            if (_session == null)
            {
                return;
            }

            var deltaSeconds = Time.fixedDeltaTime;
            foreach (var pair in _flights)
            {
                var flight = pair.Value;
                if (flight.Body == null)
                {
                    continue;
                }

                if (flight.Flying)
                {
                    var position = flight.Body.position;
                    _session.BlackHoles.MoveFlying(pair.Key, new Numerics.Vector3(position.x, position.y, position.z));
                    var travel = new Vector2(position.x - flight.Origin.x, position.z - flight.Origin.z).magnitude;
                    if (travel >= flight.RangeMeters)
                    {
                        LandAt(flight, Ground(position));
                    }
                }
                else if (flight.RiseElapsed < RiseSeconds)
                {
                    flight.RiseElapsed = Mathf.Min(RiseSeconds, flight.RiseElapsed + deltaSeconds);
                    var t = Mathf.SmoothStep(0f, 1f, flight.RiseElapsed / RiseSeconds);
                    flight.Body.MovePosition(Vector3.Lerp(flight.RiseFrom, flight.Hover, t));
                }
            }
        }

        /// <summary>The ground under <paramref name="position"/>, or the position itself over nothing.</summary>
        private static Vector3 Ground(Vector3 position)
        {
            return Physics.Raycast(position, Vector3.down, out var hit, GroundProbeMeters, GroundMask, QueryTriggerInteraction.Ignore) ? hit.point : position;
        }

        /// <summary>Stops the flight, lands the simulation body at its hover point over <paramref name="hitPoint"/> and starts the rise.</summary>
        private void LandAt(Flight flight, Vector3 hitPoint)
        {
            var hover = hitPoint + (Vector3.up * HoverMeters);
            Freeze(flight, hover);
            _session!.BlackHoles.Land(flight.Id, new Numerics.Vector3(hover.x, hover.y, hover.z));
        }

        /// <summary>Makes the body kinematic and sets it rising from where it is to <paramref name="hover"/>.</summary>
        private static void Freeze(Flight flight, Vector3 hover)
        {
            flight.Flying = false;
            var body = flight.Body;
            flight.RiseFrom = body.position;
            flight.Hover = hover;
            flight.RiseElapsed = 0f;
            body.linearVelocity = Vector3.zero;
            body.angularVelocity = Vector3.zero;
            body.collisionDetectionMode = CollisionDetectionMode.ContinuousSpeculative;
            body.isKinematic = true;
            var sphere = body.GetComponent<SphereCollider>();
            if (sphere != null)
            {
                sphere.enabled = false;
            }
        }

        /// <summary>The simulation landed a body itself (its flight ran out): the body stops where it is.</summary>
        private void OnLanded(BlackHoleLanded landed)
        {
            if (_flights.TryGetValue(landed.Id, out var flight) && flight.Flying && flight.Body != null)
            {
                var position = flight.Body.position;
                Freeze(flight, position);
                flight.RiseElapsed = RiseSeconds;
            }
        }

        private void OnCollapsed(BlackHoleCollapsed collapsed)
        {
            if (_flights.TryGetValue(collapsed.Id, out var flight))
            {
                _flights.Remove(collapsed.Id);
                if (flight.Body != null)
                {
                    Destroy(flight.Body.gameObject);
                }
            }
        }

        private void OnDestroy()
        {
            Unsubscribe();
            DestroyBodies();
        }

        private void Unsubscribe()
        {
            _landed?.Dispose();
            _collapsed?.Dispose();
            _landed = null;
            _collapsed = null;
        }

        private void DestroyBodies()
        {
            foreach (var flight in _flights.Values)
            {
                if (flight.Body != null)
                {
                    Destroy(flight.Body.gameObject);
                }
            }

            _flights.Clear();
        }

        /// <summary>One spawned body and the state of its flight.</summary>
        private sealed class Flight
        {
            internal Flight(int id, Rigidbody body, Vector3 origin, float rangeMeters)
            {
                Id = id;
                Body = body;
                Origin = origin;
                RangeMeters = rangeMeters;
            }

            /// <summary>The simulation body's id.</summary>
            internal int Id { get; }

            /// <summary>The physical body.</summary>
            internal Rigidbody Body { get; }

            /// <summary>Where the throw started.</summary>
            internal Vector3 Origin { get; }

            /// <summary>The effective throw range at the time of the throw.</summary>
            internal float RangeMeters { get; }

            /// <summary>True until the body lands.</summary>
            internal bool Flying { get; set; } = true;

            /// <summary>Where the rise starts.</summary>
            internal Vector3 RiseFrom { get; set; }

            /// <summary>The point the body hovers at once landed.</summary>
            internal Vector3 Hover { get; set; }

            /// <summary>Seconds of the rise run so far.</summary>
            internal float RiseElapsed { get; set; }
        }
    }
}
