using System;
using System.Collections.Generic;
using Golden.Core.Hair;
using Golden.Core.Ids;
using Golden.Core.Session;
using UnityEngine;

namespace Golden.Runtime.Hair
{
    /// <summary>Every zone in the scene: definitions for the root, collider lookup and blocker switching (docs/specs/04-hair-world.md rules 3.4.4, 3.6.3 to 3.6.6).</summary>
    public sealed class HairZoneRegistry : MonoBehaviour, IGameRootConsumer
    {
        /// <summary>The player's CharacterController radius; a blocker stays off while the player overlaps it.</summary>
        public const float PlayerRadius = 0.35f;

        [SerializeField] private HairZoneAuthoring[] zones = Array.Empty<HairZoneAuthoring>();
        [SerializeField] private Transform? player;

        private readonly Dictionary<Collider, ZoneId> _byCollider = new Dictionary<Collider, ZoneId>();
        private GameSession? _session;

        /// <summary>The authored zones.</summary>
        public IReadOnlyList<HairZoneAuthoring> Zones => zones;

        /// <summary>The definition of every authored zone.</summary>
        public IReadOnlyList<HairZoneDefinition> CollectDefinitions()
        {
            var definitions = new List<HairZoneDefinition>(zones.Length);
            foreach (var zone in zones)
            {
                if (zone != null)
                {
                    definitions.Add(zone.ToDefinition());
                }
            }

            return definitions;
        }

        /// <summary>Maps a target collider to its zone.</summary>
        public bool TryGetZone(Collider collider, out ZoneId zone)
        {
            BuildLookup();
            return _byCollider.TryGetValue(collider, out zone);
        }

        /// <inheritdoc/>
        public void Bind(GameSession session)
        {
            _session = session;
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
            if (_session == null)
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
