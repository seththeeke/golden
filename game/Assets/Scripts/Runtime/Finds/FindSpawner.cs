using System;
using System.Collections.Generic;
using Golden.Core.Finds;
using Golden.Core.Hair;
using Golden.Core.Session;
using Golden.Runtime.Hair;
using UnityEngine;

namespace Golden.Runtime.Finds
{
    /// <summary>
    /// Lands every find that pops out of the hair between its heap and the player, tells the simulation where it rests, and shows it:
    /// popping for a new find, settled for one loaded from the save (docs/specs/31-hair-finds.md rule 3.4).
    /// </summary>
    public sealed class FindSpawner : MonoBehaviour, IGameRootConsumer
    {
        /// <summary>The largest turn, either way, of the landing direction away from the player.</summary>
        public const float LandingSpreadDegrees = 30f;

        /// <summary>How far past the zone's radius a find lands.</summary>
        public const float LandingMarginMeters = 0.6f;

        /// <summary>The layers a landing stops at and rests on: Environment and Station.</summary>
        public const int LandingMask = (1 << 6) | (1 << 7);

        private const float LaunchHeightWithoutHeap = 0.3f;
        private const float CastHeight = 0.4f;
        private const float CastRadius = 0.1f;
        private const float WallGap = 0.2f;
        private const float DropHeight = 2f;
        private const float ClearStepMeters = 0.1f;
        private const float ClearRadiusMeters = 0.35f;
        private const float ClearHeightMeters = 3f;

        [Unity.Scripting.LifecycleManagement.NoAutoStaticsCleanup]
        private static readonly Collider[] Overlaps = new Collider[32];

        [SerializeField] private HairZoneRegistry? zones;
        [SerializeField] private Transform? player;
        [SerializeField] private FindVisual? coinPrefab;
        [SerializeField] private FindVisual? bundlePrefab;

        private readonly Dictionary<int, FindVisual> _visuals = new Dictionary<int, FindVisual>();
        private readonly List<IDisposable> _subscriptions = new List<IDisposable>();
        private GameSession? _session;
        private System.Random _spread = new System.Random(0);

        /// <summary>The find shown for each pending find, by id.</summary>
        public IReadOnlyDictionary<int, FindVisual> Visuals => _visuals;

        /// <summary>The player whose feet finds land toward and fly to.</summary>
        public Transform? Player => player;

        /// <inheritdoc/>
        public void Bind(GameSession session)
        {
            Unbind();
            _session = session;
            _spread = new System.Random(session.State.Finds.NextId);
            _subscriptions.Add(session.Events.Subscribe<FindSpawned>(OnSpawned));
            _subscriptions.Add(session.Events.Subscribe<FindCollected>(OnCollected));
            foreach (var find in session.Finds.Pending)
            {
                var visual = Create(find.Kind);
                if (visual != null)
                {
                    visual.Rest(find.Id, ToUnity(find.Position));
                    _visuals[find.Id] = visual;
                }
            }
        }

        /// <summary>Sets every reference; for the scene builders and tests.</summary>
        internal void Configure(HairZoneRegistry? registry, Transform? playerTransform, FindVisual? coin, FindVisual? bundle)
        {
            zones = registry;
            player = playerTransform;
            coinPrefab = coin;
            bundlePrefab = bundle;
        }

        /// <summary>Where a find from a zone centered at <paramref name="center"/> with <paramref name="radius"/> lands, before walls and the floor (rules 3.4.2 and 3.4.3).</summary>
        internal static Vector3 LandingPoint(Vector3 center, float radius, Vector3 playerFeet, float turnDegrees)
        {
            var toPlayer = playerFeet - center;
            toPlayer.y = 0f;
            var distance = toPlayer.magnitude;
            var direction = distance > 1e-4f ? toPlayer / distance : Vector3.forward;
            direction = Quaternion.AngleAxis(turnDegrees, Vector3.up) * direction;
            var reach = radius + LandingMarginMeters;
            if (distance < reach && distance >= radius)
            {
                reach = distance;
            }

            return center + (direction * reach);
        }

        private void OnSpawned(FindSpawned spawned)
        {
            var find = spawned.Find;
            var center = ToUnity(find.Position);
            var radius = 0.5f;
            var launch = center + (Vector3.up * LaunchHeightWithoutHeap);
            if (zones != null && zones.TryGetAuthoring(find.ZoneId, out var authoring))
            {
                center = authoring.transform.position;
                radius = authoring.Radius;
                launch = center + (Vector3.up * LaunchHeightWithoutHeap);
                if (authoring.TryGetComponent<IHairHeapTop>(out var heap) && heap.TopMeters > center.y)
                {
                    launch = new Vector3(center.x, heap.TopMeters, center.z);
                }
            }

            var feet = player != null ? player.position : center;
            var turn = (float)((_spread.NextDouble() * 2) - 1) * LandingSpreadDegrees;
            var landing = Clear(_session!, find.ZoneId, Stop(center, LandingPoint(center, radius, feet, turn)), feet);
            var rest = Floor(center, landing);
            _session!.Finds.Land(find.Id, ToNumerics(rest));
            var visual = Create(find.Kind);
            if (visual != null)
            {
                visual.Pop(find.Id, launch, rest, (float)_session.Definition.Finds.PopSeconds);
                _visuals[find.Id] = visual;
            }
        }

        /// <summary>
        /// Steps a landing toward the player's feet, 0.1 m at a time, until it lies outside every other zone that still holds hair, so a find
        /// never lands hidden in a neighbouring heap or under a drape (rule 3.4.5); it stops at the player's feet.
        /// </summary>
        internal static Vector3 Clear(GameSession session, Golden.Core.Ids.ZoneId from, Vector3 landing, Vector3 feet)
        {
            var toFeet = feet - landing;
            toFeet.y = 0f;
            var steps = Mathf.CeilToInt(toFeet.magnitude / ClearStepMeters);
            for (var i = 0; i <= steps; i++)
            {
                var point = i >= steps ? new Vector3(feet.x, landing.y, feet.z) : landing + (toFeet.normalized * (ClearStepMeters * i));
                if (!InOtherHair(session, from, point))
                {
                    return point;
                }
            }

            return new Vector3(feet.x, landing.y, feet.z);
        }

        private static bool InOtherHair(GameSession session, Golden.Core.Ids.ZoneId from, Vector3 point)
        {
            // A heap's target reaches its drawn peak and a drape's covers its slab, so a capsule clear of every target is clear of the hair the player sees.
            var count = Physics.OverlapCapsuleNonAlloc(
                point + (Vector3.up * ClearRadiusMeters), point + (Vector3.up * ClearHeightMeters), ClearRadiusMeters, Overlaps, 1 << HairZoneAuthoring.HairLayer, QueryTriggerInteraction.Collide);
            for (var i = 0; i < count; i++)
            {
                var authoring = Overlaps[i].GetComponentInParent<HairZoneAuthoring>();
                if (authoring != null && authoring.ZoneId != from && session.Hair.Remaining(authoring.ZoneId) > 0)
                {
                    return true;
                }
            }

            return false;
        }

        /// <summary>Stops the landing 0.2 m before a wall or furniture between the heap and it (rule 3.4.4).</summary>
        internal static Vector3 Stop(Vector3 center, Vector3 landing)
        {
            var from = center + (Vector3.up * CastHeight);
            var to = new Vector3(landing.x, center.y + CastHeight, landing.z);
            var path = to - from;
            var length = path.magnitude;
            if (length > 1e-4f && Physics.SphereCast(from, CastRadius, path / length, out var wall, length, LandingMask, QueryTriggerInteraction.Ignore))
            {
                var stop = Mathf.Max(0f, wall.distance - WallGap);
                landing = center + ((path / length) * stop);
                landing.y = center.y;
            }

            return landing;
        }

        /// <summary>Rests the landing on what lies below it, or at the zone center's height over nothing (rule 3.4.6).</summary>
        internal static Vector3 Floor(Vector3 center, Vector3 landing)
        {
            var top = new Vector3(landing.x, center.y + DropHeight, landing.z);
            return Physics.Raycast(top, Vector3.down, out var floor, DropHeight * 2f, LandingMask, QueryTriggerInteraction.Ignore)
                ? floor.point
                : new Vector3(landing.x, center.y, landing.z);
        }

        private void OnCollected(FindCollected collected)
        {
            if (_visuals.TryGetValue(collected.Id, out var visual))
            {
                _visuals.Remove(collected.Id);
                if (visual != null)
                {
                    Destroy(visual.gameObject);
                }
            }
        }

        private FindVisual? Create(FindKind kind)
        {
            var prefab = kind == FindKind.BUNDLE ? bundlePrefab : coinPrefab;
            if (prefab == null)
            {
                return null;
            }

            var visual = Instantiate(prefab, transform);
            visual.name = kind == FindKind.BUNDLE ? "CoinBundle" : "Coin";
            return visual;
        }

        private void Unbind()
        {
            foreach (var subscription in _subscriptions)
            {
                subscription.Dispose();
            }

            _subscriptions.Clear();
            foreach (var visual in _visuals.Values)
            {
                if (visual != null)
                {
                    Destroy(visual.gameObject);
                }
            }

            _visuals.Clear();
        }

        private void OnDestroy() => Unbind();

        private static Vector3 ToUnity(System.Numerics.Vector3 v) => new Vector3(v.X, v.Y, v.Z);

        private static System.Numerics.Vector3 ToNumerics(Vector3 v) => new System.Numerics.Vector3(v.x, v.y, v.z);
    }
}
