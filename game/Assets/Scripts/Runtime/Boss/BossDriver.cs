using System;
using System.Collections.Generic;
using Golden.Core.Boss;
using Golden.Core.Session;
using Golden.Runtime.Hair;
using Golden.Runtime.Player;
using UnityEngine;
using Numerics = System.Numerics;

namespace Golden.Runtime.Boss
{
    /// <summary>
    /// Joins the encounter to the scene (docs/specs/27-final-boss.md section 6): reports the player's position and velocity to
    /// <see cref="BossEncounter.SetPlayer"/> every frame before the session ticks, locks movement while the encounter does, closes the
    /// arena's gates while an attempt runs, stands the storm cloud's cylinder during <c>RAGE</c> and <c>STORM</c>, and on
    /// <see cref="BossAttemptLost"/> fades and puts the player at the kick-out point (rules 3.2.7, 3.4.5 to 3.4.7).
    /// </summary>
    [DefaultExecutionOrder(-1100)]
    public sealed class BossDriver : MonoBehaviour, IGameRootConsumer
    {
        /// <summary>The kick-out's fade out and fade back in, each (rule 3.4.5).</summary>
        public const float KickOutFadeSeconds = 0.5f;

        /// <summary>The storm cloud's height above the arena floor (rule 3.4.6).</summary>
        public const float CloudHeightMeters = 20f;

        /// <summary>How far past the cloud's edge a player caught inside it is moved when it forms.</summary>
        private const float CloudClearanceMeters = 0.5f;

        [SerializeField] private PlayerMotor? motor;
        [SerializeField] private PlayerLook? look;
        [SerializeField] private ScreenFader? fader;
        [SerializeField] private Transform? arenaEntrance;
        [SerializeField] private CapsuleCollider? cloudBlocker;
        [SerializeField] private GameObject[] gates = Array.Empty<GameObject>();
        [SerializeField] private ArenaPortal[] portals = Array.Empty<ArenaPortal>();

        private readonly List<IDisposable> _subscriptions = new List<IDisposable>();
        private GameSession? _session;

        /// <summary>True while an attempt runs.</summary>
        public bool AttemptRunning => _session != null && _session.Boss.Step != BossStep.IDLE;

        /// <summary>True while the storm cloud's cylinder blocks movement.</summary>
        public bool CloudBlocking => cloudBlocker != null && cloudBlocker.enabled;

        /// <summary>True while the arena's gates are shut.</summary>
        public bool GatesClosed => gates.Length > 0 && gates[0] != null && gates[0].activeSelf;

        /// <summary>The arena's entrance point, facing the bed.</summary>
        public Transform? ArenaEntrance => arenaEntrance;

        /// <inheritdoc/>
        public void Bind(GameSession session)
        {
            DisposeSubscriptions();
            _session = session;
            _subscriptions.Add(session.Events.Subscribe<BossAttemptLost>(_ => KickOut()));
            var boss = session.Definition.Level.Boss;
            if (cloudBlocker != null)
            {
                cloudBlocker.enabled = false;
                if (boss != null)
                {
                    var radius = (float)boss.CloudRadiusMeters;
                    cloudBlocker.direction = 1;
                    cloudBlocker.radius = radius;
                    cloudBlocker.height = CloudHeightMeters + (2f * radius);
                    cloudBlocker.center = new Vector3(0f, CloudHeightMeters / 2f, 0f);
                    cloudBlocker.transform.position = ToUnity(boss.ArenaCenter);
                }
            }

            Apply();
        }

        /// <summary>Moves the player to the arena's entrance, facing the bed, with no fade.</summary>
        public void TeleportToArena()
        {
            if (arenaEntrance == null)
            {
                return;
            }

            Place(arenaEntrance.position, arenaEntrance.eulerAngles.y);
        }

        /// <summary>How far outside the storm cloud <see cref="TeleportBesideBed"/> places the player for Phase 3.</summary>
        private const float PhaseThreeStandMeters = 1f;

        /// <summary>Moves the player beside the bed on the entrance side, half the bed's reach from its edge, facing the bed.</summary>
        public void TeleportBesideBed(bool outsideCloud = false)
        {
            var boss = _session?.Definition.Level.Boss;
            if (boss == null)
            {
                return;
            }

            var bed = ToUnity(boss.BedCenter);
            var toward = arenaEntrance != null ? arenaEntrance.position - bed : Vector3.back;
            toward.y = 0f;
            toward = toward.sqrMagnitude > 0f ? toward.normalized : Vector3.back;
            var half = Mathf.Abs(toward.x) > Mathf.Abs(toward.z) ? boss.BedHalfExtents.X : boss.BedHalfExtents.Z;
            var offset = half + ((float)boss.BedReachMeters / 2f);
            if (outsideCloud)
            {
                offset = Mathf.Max(offset, (float)boss.CloudRadiusMeters + PhaseThreeStandMeters);
            }

            var position = bed + (toward * offset);
            position.y = boss.ArenaCenter.Y;
            Place(position, Yaw(-toward));
        }

        /// <summary>Sets the serialized fields; for tests and the builders.</summary>
        internal void Configure(PlayerMotor? playerMotor, PlayerLook? playerLook, ScreenFader? screenFader, Transform? entrance, CapsuleCollider? cloud, GameObject[] gateObjects, ArenaPortal[] arenaPortals)
        {
            motor = playerMotor;
            look = playerLook;
            fader = screenFader;
            arenaEntrance = entrance;
            cloudBlocker = cloud;
            gates = gateObjects;
            portals = arenaPortals;
        }

        private void Update()
        {
            if (_session == null || motor == null)
            {
                return;
            }

            var position = motor.transform.position;
            var velocity = motor.Velocity;
            _session.Boss.SetPlayer(ToNumerics(position), new Numerics.Vector3(velocity.x, velocity.y, velocity.z));
            Apply();
        }

        /// <summary>Applies the encounter's state again after the session ticked and stations ran, so a step change shows in the same frame.</summary>
        private void LateUpdate() => Apply();

        private void Apply()
        {
            if (_session == null)
            {
                return;
            }

            var boss = _session.Boss;
            if (motor != null)
            {
                motor.MovementLocked = boss.MovementLocked;
            }

            var running = boss.Step != BossStep.IDLE;
            foreach (var gate in gates)
            {
                if (gate != null && gate.activeSelf != running)
                {
                    gate.SetActive(running);
                }
            }

            foreach (var portal in portals)
            {
                if (portal != null)
                {
                    portal.GateClosed = running;
                }
            }

            ApplyCloud(boss.Step == BossStep.RAGE || boss.Step == BossStep.STORM);
        }

        private void ApplyCloud(bool blocking)
        {
            if (cloudBlocker == null || cloudBlocker.enabled == blocking)
            {
                return;
            }

            if (blocking)
            {
                PushOutOfCloud();
            }

            cloudBlocker.enabled = blocking;
        }

        /// <summary>A player standing where the cloud forms is moved straight out past its edge, so the cylinder never holds them inside.</summary>
        private void PushOutOfCloud()
        {
            var boss = _session?.Definition.Level.Boss;
            if (boss == null || motor == null || cloudBlocker == null)
            {
                return;
            }

            var center = cloudBlocker.transform.position;
            var position = motor.transform.position;
            var offset = position - center;
            offset.y = 0f;
            var clear = (float)boss.CloudRadiusMeters + HairZoneRegistry.PlayerRadius;
            if (offset.magnitude >= clear)
            {
                return;
            }

            var outward = offset.sqrMagnitude > 0f ? offset.normalized : Vector3.back;
            var target = center + (outward * (clear + CloudClearanceMeters));
            target.y = position.y;
            motor.Teleport(target);
        }

        private void KickOut()
        {
            if (fader == null)
            {
                SendToKickOut();
                return;
            }

            fader.Cover(Color.black, KickOutFadeSeconds, SendToKickOut, KickOutFadeSeconds);
        }

        /// <summary>Puts the player outside Goldie's door facing it, unless a new attempt began while the screen faded.</summary>
        private void SendToKickOut()
        {
            var boss = _session?.Definition.Level.Boss;
            if (boss == null || _session!.Boss.Step != BossStep.IDLE)
            {
                return;
            }

            Place(ToUnity(boss.KickOutPoint), (float)boss.KickOutYawDegrees);
        }

        private void Place(Vector3 position, float yawDegrees)
        {
            if (motor == null)
            {
                return;
            }

            motor.Teleport(position);
            if (look != null)
            {
                look.SetAim(yawDegrees, 0f);
            }

            _session?.Boss.SetPlayer(ToNumerics(position), Numerics.Vector3.Zero);
        }

        private static float Yaw(Vector3 direction) => Mathf.Atan2(direction.x, direction.z) * Mathf.Rad2Deg;

        private static Vector3 ToUnity(Numerics.Vector3 value) => new Vector3(value.X, value.Y, value.Z);

        private static Numerics.Vector3 ToNumerics(Vector3 value) => new Numerics.Vector3(value.x, value.y, value.z);

        private void DisposeSubscriptions()
        {
            foreach (var subscription in _subscriptions)
            {
                subscription.Dispose();
            }

            _subscriptions.Clear();
        }

        private void OnDestroy()
        {
            DisposeSubscriptions();
            if (motor != null)
            {
                motor.MovementLocked = false;
            }
        }
    }
}
