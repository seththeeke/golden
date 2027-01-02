using System.Collections.Generic;
using Golden.Core.Collection;
using Golden.Core.Equipment;
using Golden.Core.Ids;
using Golden.Core.Session;
using Golden.Runtime.Boss;
using Golden.Runtime.Hud;
using Golden.Runtime.Player;
using Golden.Runtime.Root;
using Golden.Runtime.Text;
using UnityEngine;
using Numerics = System.Numerics;

namespace Golden.Runtime.Collection
{
    /// <summary>Turns the player's aim and clicks into collection requests (docs/specs/05-collection-and-equipment.md rules 3.5.1 to 3.5.6); a thrown tool is left to <see cref="BlackHoleLauncher"/> (docs/specs/16-equipment-tiers.md section 4.4). The ray resolves boss piles beside level zones (docs/specs/27-final-boss.md rule 3.3.3).</summary>
    public sealed class CollectionDriver : MonoBehaviour, IGameRootConsumer
    {
        /// <summary>Length of the aim ray.</summary>
        public const float RayLength = 50f;

        /// <summary>Hair, Environment and Station.</summary>
        public const int TargetingMask = (1 << 8) | (1 << 6) | (1 << 7);

        private const float FullMessageInterval = 3f;

        [SerializeField] private PlayerInputReader? input;
        [SerializeField] private PlayerLook? look;
        [SerializeField] private HudController? hud;
        [SerializeField] private GameRoot? root;
        [SerializeField] private BossPileRegistry? bossPiles;

        private readonly List<ZoneId> _nearby = new List<ZoneId>();
        private readonly List<ZoneId> _nearbyPiles = new List<ZoneId>();
        private GameSession? _session;
        private bool _holding;
        private bool _firstFrameOfPress;
        private float _lastFullMessage = float.NegativeInfinity;

        /// <summary>The result of the last request sent.</summary>
        public CollectionResult LastResult { get; private set; }

        /// <inheritdoc/>
        public void Bind(GameSession session)
        {
            _session = session;
            session.Loadout.EquippedChanged += EndHold;
        }

        /// <summary>Sets the serialized fields; for tests and the playground builder.</summary>
        internal void Configure(PlayerInputReader? reader, PlayerLook? playerLook, HudController? hudController, GameRoot? gameRoot)
        {
            input = reader;
            look = playerLook;
            hud = hudController;
            root = gameRoot;
        }

        /// <summary>Sets the boss pile registry; for tests and the playground builder.</summary>
        internal void ConfigureBossPiles(BossPileRegistry? registry) => bossPiles = registry;

        private void OnDestroy()
        {
            if (_session != null)
            {
                _session.Loadout.EquippedChanged -= EndHold;
            }
        }

        private void Update()
        {
            if (_session == null || input == null || look == null)
            {
                return;
            }

            if (_session.Paused || input.HasUiOwner)
            {
                EndHold();
                if (hud != null)
                {
                    hud.SetCrosshair(false, 0f);
                }

                return;
            }

            var collection = _session.Collection;
            var tool = _session.Loadout.Equipped;
            var view = look.ViewCamera.transform;
            var range = (float)collection.EffectiveRangeMeters;
            ZoneId? target = null;
            var distance = 0.0;
            Vector3 area;
            if (Physics.Raycast(view.position, view.forward, out var hit, RayLength, TargetingMask, QueryTriggerInteraction.Ignore))
            {
                var registry = root != null ? root.ZoneRegistry : null;
                if (registry != null && registry.TryGetZone(hit.collider, out var zone))
                {
                    target = zone;
                    distance = hit.distance;
                }
                else if (bossPiles != null && bossPiles.TryGetZone(hit.collider, out var pile))
                {
                    target = pile;
                    distance = hit.distance;
                }

                area = hit.distance <= range ? hit.point : view.position + (view.forward * range);
            }
            else
            {
                area = view.position + (view.forward * range);
            }

            var center = new Numerics.Vector3(area.x, area.y, area.z);
            if (hud != null)
            {
                hud.SetCrosshair(HasTarget(tool, target, distance, range, center), (float)collection.CooldownFraction);
            }

            if (tool.Activation == Activation.THROW)
            {
                EndHold();
                return;
            }

            var gameplay = input.Input.Gameplay;
            if (tool.Activation == Activation.CLICK)
            {
                if (gameplay.UsePrimary.WasPressedThisFrame())
                {
                    Send(new CollectionRequest(RequestKind.USE, 0, target, distance, center), true);
                }

                return;
            }

            if (gameplay.UsePrimary.IsPressed())
            {
                _firstFrameOfPress = !_holding;
                _holding = true;
                Send(new CollectionRequest(RequestKind.HOLD_FRAME, Time.deltaTime, target, distance, center), _firstFrameOfPress);
            }
            else
            {
                EndHold();
            }
        }

        private bool HasTarget(EquipmentDefinition tool, ZoneId? target, double distance, float range, Numerics.Vector3 center)
        {
            var hair = _session!.Hair;
            var boss = _session.BossHair;
            if (tool.Targeting == Targeting.TARGETED)
            {
                return target != null && distance <= range && Remaining(target.Value) > 0;
            }

            // The zone under the crosshair within range counts, as the area rule counts it.
            if (target != null && distance <= range && Remaining(target.Value) > 0)
            {
                return true;
            }

            var radius = _session.Collection.EffectiveRadiusMeters;
            hair.ZonesIntersecting(center, radius, _nearby);
            foreach (var zone in _nearby)
            {
                if (hair.Remaining(zone) > 0)
                {
                    return true;
                }
            }

            boss.PilesIntersecting(center, radius, _nearbyPiles);
            foreach (var pile in _nearbyPiles)
            {
                if (boss.Remaining(pile) > 0)
                {
                    return true;
                }
            }

            return false;
        }

        /// <summary>The hair left in a level zone or a boss pile.</summary>
        private double Remaining(ZoneId zone)
        {
            var boss = _session!.BossHair;
            return boss.Contains(zone) ? boss.Remaining(zone) : _session.Hair.Remaining(zone);
        }

        private void Send(in CollectionRequest request, bool mayReportFull)
        {
            LastResult = _session!.Collection.Collect(request);
            if (mayReportFull && LastResult.Outcome == CollectionOutcome.CONTAINER_FULL && hud != null && Time.time - _lastFullMessage >= FullMessageInterval)
            {
                _lastFullMessage = Time.time;
                hud.ShowMessage(GameText.ContainerFull);
            }
        }

        private void EndHold()
        {
            if (_holding)
            {
                _holding = false;
                _session?.Collection.EndHold();
            }
        }
    }
}
