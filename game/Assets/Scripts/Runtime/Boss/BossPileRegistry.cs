using System;
using System.Collections.Generic;
using Golden.Core.Boss;
using Golden.Core.Ids;
using Golden.Core.Session;
using Golden.Runtime.Hair;
using UnityEngine;
using Numerics = System.Numerics;

namespace Golden.Runtime.Boss
{
    /// <summary>
    /// The scene side of boss hair (docs/specs/27-final-boss.md rules 3.3.2 and 3.3.3): a pile object per <see cref="BossPileAdded"/>
    /// with a target collider on layer Hair and, for a mound, a blocking cylinder that stands while the mound blocks; the objects go
    /// on <see cref="BossPileCleared"/> and <see cref="BossHairCleared"/>.
    /// </summary>
    public sealed class BossPileRegistry : MonoBehaviour, IGameRootConsumer
    {
        /// <summary>The height of a mound's blocking cylinder (rule 3.3.2).</summary>
        public const float MoundBlockerHeight = 3f;

        private const int PrismSides = 16;
        private const float MinTargetHeight = 0.2f;
        private const float TargetHeightPerRadius = 0.6f;

        [SerializeField] private Transform? player;

        private readonly List<IDisposable> _subscriptions = new List<IDisposable>();
        private readonly Dictionary<ZoneId, PileObject> _piles = new Dictionary<ZoneId, PileObject>();
        private readonly Dictionary<Collider, ZoneId> _byCollider = new Dictionary<Collider, ZoneId>();
        private readonly List<ZoneId> _removing = new List<ZoneId>();
        private GameSession? _session;

        /// <summary>The number of pile objects in the scene.</summary>
        public int Count => _piles.Count;

        /// <inheritdoc/>
        public void Bind(GameSession session)
        {
            DisposeSubscriptions();
            ClearObjects();
            _session = session;
            _subscriptions.Add(session.Events.Subscribe<BossPileAdded>(OnAdded));
            _subscriptions.Add(session.Events.Subscribe<BossPileCleared>(cleared => Remove(cleared.Pile)));
            _subscriptions.Add(session.Events.Subscribe<BossHairCleared>(_ => ClearObjects()));
            foreach (var pile in session.BossHair.Piles)
            {
                Create(pile.Id, pile.Kind, pile.Center, pile.RadiusMeters);
            }
        }

        /// <summary>Maps a target collider to its boss pile; false for any other collider.</summary>
        public bool TryGetZone(Collider collider, out ZoneId zone) => _byCollider.TryGetValue(collider, out zone);

        /// <summary>The pile object of <paramref name="zone"/>, or null.</summary>
        public GameObject? PileObjectOf(ZoneId zone) => _piles.TryGetValue(zone, out var pile) ? pile.Root : null;

        /// <summary>True while the pile's blocking cylinder stands; false for a pile without one.</summary>
        public bool IsBlocking(ZoneId zone) => _piles.TryGetValue(zone, out var pile) && pile.Blocker != null && pile.Blocker.enabled;

        /// <summary>Sets the player; for tests and the builders.</summary>
        internal void Configure(Transform? playerTransform) => player = playerTransform;

        private void OnAdded(BossPileAdded added) => Create(added.Pile, added.Kind, added.Center, added.RadiusMeters);

        private void Create(ZoneId id, BossPileKind kind, Numerics.Vector3 center, double radiusMeters)
        {
            if (_piles.ContainsKey(id))
            {
                return;
            }

            var radius = (float)radiusMeters;
            var root = new GameObject(id.Value) { layer = HairZoneAuthoring.HairLayer };
            root.transform.SetParent(transform, false);
            root.transform.position = new Vector3(center.X, center.Y, center.Z);
            var target = Prism(root.transform, "Target", HairZoneAuthoring.HairLayer, radius, Mathf.Max(MinTargetHeight, TargetHeightPerRadius * radius), out var targetMesh);
            MeshCollider? blocker = null;
            Mesh? blockerMesh = null;
            if (kind == BossPileKind.MOUND)
            {
                blocker = Prism(root.transform, "Blocker", HairZoneAuthoring.HairBlockerLayer, radius, MoundBlockerHeight, out blockerMesh);
                blocker.enabled = false;
            }

            var pile = new PileObject(root, target, targetMesh, blocker, blockerMesh, radius);
            _piles.Add(id, pile);
            _byCollider[target] = id;
            UpdateBlocker(id, pile);
        }

        private static MeshCollider Prism(Transform parent, string childName, int layer, float radius, float height, out Mesh mesh)
        {
            var child = new GameObject(childName) { layer = layer };
            child.transform.SetParent(parent, false);
            mesh = PrismMeshFactory.Create(radius, height, PrismSides);
            var collider = child.AddComponent<MeshCollider>();
            collider.sharedMesh = mesh;
            collider.convex = true;
            return collider;
        }

        private void Remove(ZoneId id)
        {
            if (!_piles.TryGetValue(id, out var pile))
            {
                return;
            }

            _piles.Remove(id);
            _byCollider.Remove(pile.Target);
            pile.Destroy();
        }

        private void ClearObjects()
        {
            _removing.Clear();
            _removing.AddRange(_piles.Keys);
            foreach (var id in _removing)
            {
                Remove(id);
            }

            _removing.Clear();
        }

        private void Update()
        {
            if (_session == null)
            {
                return;
            }

            foreach (var pair in _piles)
            {
                UpdateBlocker(pair.Key, pair.Value);
            }
        }

        /// <summary>Stands the cylinder while the mound blocks; a mound that starts blocking while the player overlaps it waits until the player steps off.</summary>
        private void UpdateBlocker(ZoneId id, PileObject pile)
        {
            if (pile.Blocker == null || _session == null)
            {
                return;
            }

            var blocking = BlockingInSession(id);
            if (blocking && !pile.Blocker.enabled && PlayerInside(pile))
            {
                return;
            }

            pile.Blocker.enabled = blocking;
        }

        private bool BlockingInSession(ZoneId id)
        {
            var piles = _session!.BossHair.Piles;
            for (var i = 0; i < piles.Count; i++)
            {
                if (piles[i].Id == id)
                {
                    return piles[i].IsBlocking;
                }
            }

            return false;
        }

        private bool PlayerInside(PileObject pile)
        {
            if (player == null)
            {
                return false;
            }

            var offset = player.position - pile.Root.transform.position;
            offset.y = 0f;
            return offset.magnitude < pile.Radius + HairZoneRegistry.PlayerRadius;
        }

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
            ClearObjects();
        }

        /// <summary>One pile's object, its colliders and the meshes they own.</summary>
        private sealed class PileObject
        {
            private readonly Mesh _targetMesh;
            private readonly Mesh? _blockerMesh;

            public PileObject(GameObject root, MeshCollider target, Mesh targetMesh, MeshCollider? blocker, Mesh? blockerMesh, float radius)
            {
                Root = root;
                Target = target;
                _targetMesh = targetMesh;
                Blocker = blocker;
                _blockerMesh = blockerMesh;
                Radius = radius;
            }

            public GameObject Root { get; }

            public MeshCollider Target { get; }

            public MeshCollider? Blocker { get; }

            public float Radius { get; }

            public void Destroy()
            {
                UnityEngine.Object.Destroy(Root);
                UnityEngine.Object.Destroy(_targetMesh);
                if (_blockerMesh != null)
                {
                    UnityEngine.Object.Destroy(_blockerMesh);
                }
            }
        }
    }
}
