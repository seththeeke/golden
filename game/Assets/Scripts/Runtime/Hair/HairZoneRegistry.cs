using System;
using System.Collections.Generic;
using Golden.Config;
using Golden.Core.Definitions;
using Golden.Core.Hair;
using Golden.Core.Ids;
using Golden.Core.Session;
using UnityEngine;

namespace Golden.Runtime.Hair
{
    /// <summary>Every zone in the scene: definitions for the root, collider lookup and blocker switching (docs/specs/04-hair-world.md rules 3.4.4, 3.6.3 to 3.6.6; docs/specs/14-furniture.md rules 3.2.3 and 3.2.4).</summary>
    public sealed class HairZoneRegistry : MonoBehaviour, IGameRootConsumer
    {
        /// <summary>The player's CharacterController radius; a blocker stays off while the player overlaps it.</summary>
        public const float PlayerRadius = 0.35f;

        [SerializeField] private HairZoneAuthoring[] zones = Array.Empty<HairZoneAuthoring>();
        [SerializeField] private Transform? player;

        private readonly Dictionary<Collider, ZoneId> _byCollider = new Dictionary<Collider, ZoneId>();
        private GameSession? _session;
        private bool _hidden;

        /// <summary>The authored zones.</summary>
        public IReadOnlyList<HairZoneAuthoring> Zones => zones;

        /// <summary>The message of the problem a <c>DRAPE</c> zone without a surface reports.</summary>
        public const string DrapeNeedsSurface = "a DRAPE zone needs a surface";

        /// <summary>The definition of every authored zone.</summary>
        /// <exception cref="ConfigException">A <c>DRAPE</c> zone has no surface; holds one problem per such zone, at the zone's id.</exception>
        public IReadOnlyList<HairZoneDefinition> CollectDefinitions()
        {
            var definitions = new List<HairZoneDefinition>(zones.Length);
            var problems = new List<ConfigProblem>();
            foreach (var zone in zones)
            {
                if (zone == null)
                {
                    continue;
                }

                var definition = zone.ToDefinition();
                if (definition.Shape == HairZoneShape.DRAPE && zone.Surface == null)
                {
                    problems.Add(new ConfigProblem(definition.Id.Value, DrapeNeedsSurface));
                }

                definitions.Add(definition);
            }

            if (problems.Count > 0)
            {
                throw new ConfigException(problems);
            }

            return definitions;
        }

        /// <summary>Maps a target collider to its zone; false for every collider once the zones are hidden.</summary>
        public bool TryGetZone(Collider collider, out ZoneId zone)
        {
            if (_hidden)
            {
                zone = default;
                return false;
            }

            BuildLookup();
            return _byCollider.TryGetValue(collider, out zone);
        }

        /// <summary>The authored zone with id <paramref name="zone"/>; false for an id no authored zone has (docs/specs/31-hair-finds.md rule 3.4.1).</summary>
        public bool TryGetAuthoring(ZoneId zone, out HairZoneAuthoring authoring)
        {
            foreach (var candidate in zones)
            {
                if (candidate != null && candidate.ZoneId == zone)
                {
                    authoring = candidate;
                    return true;
                }
            }

            authoring = null!;
            return false;
        }

        /// <summary>True after <see cref="HideZones"/>: the session holds none of the zones.</summary>
        public bool Hidden => _hidden;

        /// <summary>Deactivates every zone object, so no visual, target or blocker remains, and binds and updates none of them; for a session with hair off (docs/specs/04-hair-world.md rule 3.9.3).</summary>
        public void HideZones()
        {
            _hidden = true;
            foreach (var zone in zones)
            {
                if (zone != null)
                {
                    zone.gameObject.SetActive(false);
                }
            }
        }

        /// <inheritdoc/>
        public void Bind(GameSession session)
        {
            _session = session;
            if (_hidden)
            {
                return;
            }

            foreach (var zone in zones)
            {
                if (zone == null)
                {
                    continue;
                }

                foreach (var behaviour in zone.GetComponentsInChildren<MonoBehaviour>(true))
                {
                    if (behaviour is IGameRootConsumer consumer && !ReferenceEquals(behaviour, this))
                    {
                        consumer.Bind(session);
                    }
                }

                // Bound, the heap knows its height: its target reaches the hair the player sees.
                zone.FitTargetToHeap();
            }
        }

        /// <summary>Sets the zones and the player; Editor tooling only.</summary>
        public void SetZones(HairZoneAuthoring[] authored, Transform playerTransform)
        {
            zones = authored;
            player = playerTransform;
        }

        private void Awake() => BuildLookup();

        private void BuildLookup()
        {
            if (_byCollider.Count > 0)
            {
                return;
            }

            foreach (var zone in zones)
            {
                if (zone != null)
                {
                    _byCollider[zone.TargetCollider] = zone.ZoneId;
                }
            }
        }

        private void Update()
        {
            if (_session == null || _hidden)
            {
                return;
            }

            foreach (var zone in zones)
            {
                if (zone == null)
                {
                    continue;
                }

                var blocker = zone.BlockerCollider;
                if (blocker == null)
                {
                    continue;
                }

                var blocking = _session.Hair.IsBlocking(zone.ZoneId);
                if (blocking && !blocker.enabled && PlayerInside(zone))
                {
                    continue;
                }

                blocker.enabled = blocking;
            }
        }

        private bool PlayerInside(HairZoneAuthoring zone)
        {
            if (player == null)
            {
                return false;
            }

            var offset = player.position - zone.transform.position;
            offset.y = 0f;
            return offset.magnitude < zone.Radius + PlayerRadius;
        }
    }
}
