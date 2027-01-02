using Golden.Core.Hair;
using Golden.Core.Ids;
using Golden.Runtime.Furniture;
using UnityEngine;
using Numerics = System.Numerics;

namespace Golden.Runtime.Hair
{
    /// <summary>A hair zone in a scene: its definition and its target and blocker colliders (docs/specs/04-hair-world.md rules 3.6.1, 3.6.2, 3.6.6, 3.6.7; docs/specs/14-furniture.md rules 3.2 and 3.3.2).</summary>
    public sealed class HairZoneAuthoring : MonoBehaviour
    {
        /// <summary>Layer of the targeting collider.</summary>
        public const int HairLayer = 8;

        /// <summary>Layer of the movement blocker.</summary>
        public const int HairBlockerLayer = 9;

        /// <summary>Height of every blocker, floor to ceiling.</summary>
        public const float BlockerHeight = 4.0f;

        /// <summary>How far the drape's slab, and its target, reach past the surface on every side.</summary>
        public const float DrapeMargin = 0.03f;

        /// <summary>The gap between the surface and the bottom of a drape's target.</summary>
        public const float DrapeTargetLift = 0.01f;

        /// <summary>The thickness of a drape's target above whatever is highest over the surface.</summary>
        public const float DrapeTargetThickness = 0.05f;

        private const int PrismSides = 16;
        private const float MinPileTargetHeight = 0.2f;
        private const float PileTargetHeightPerRadius = 0.6f;
        private const float CarpetTargetHeight = 0.2f;

        [SerializeField] private string zoneId = "";
        [SerializeField] private string roomId = "";
        [SerializeField] private float radius = 1f;
        [SerializeField] private float initialHair = 100f;
        [SerializeField] private HairZoneShape shape = HairZoneShape.PILE;
        [SerializeField] private FurnitureAuthoring? surface;

        private Collider? _target;
        private Collider? _blocker;
        private bool _built;

        /// <summary>The zone's id.</summary>
        public ZoneId ZoneId => new ZoneId(zoneId);

        /// <summary>The zone's radius.</summary>
        public float Radius => radius;

        /// <summary>How the zone's hair is laid out.</summary>
        public HairZoneShape Shape => shape;

        /// <summary>The furniture a <c>DRAPE</c> zone's hair lies on, or null.</summary>
        public FurnitureAuthoring? Surface => surface;

        /// <summary>The collider targeting rays hit, on layer Hair.</summary>
        public Collider TargetCollider
        {
            get
            {
                Build();
                return _target!;
            }
        }

        /// <summary>The collider that stops movement, on layer HairBlocker; null for a <c>DRAPE</c> zone, which has none.</summary>
        public Collider? BlockerCollider
        {
            get
            {
                Build();
                return _blocker;
            }
        }

        /// <summary>The zone as a definition; its center is this object's position.</summary>
        public HairZoneDefinition ToDefinition()
        {
            var p = transform.position;
            return new HairZoneDefinition(new ZoneId(zoneId), new RoomId(roomId), new Numerics.Vector3(p.x, p.y, p.z), Exact(radius), Exact(initialHair), shape);
        }

        /// <summary>Sets every field but the surface, which it clears; for tests and the playground builder.</summary>
        internal void Configure(string zone, string room, float zoneRadius, float hair, HairZoneShape zoneShape) =>
            Configure(zone, room, zoneRadius, hair, zoneShape, null);

        /// <summary>Sets every field; for tests and the playground builder.</summary>
        internal void Configure(string zone, string room, float zoneRadius, float hair, HairZoneShape zoneShape, FurnitureAuthoring? zoneSurface)
        {
            zoneId = zone;
            roomId = room;
            radius = zoneRadius;
            initialHair = hair;
            shape = zoneShape;
            surface = zoneSurface;
        }

        private static double Exact(float value) => (double)(decimal)value;

        private void Awake() => Build();

        private void Build()
        {
            if (_built)
            {
                return;
            }

            _built = true;
            if (shape == HairZoneShape.DRAPE)
            {
                _target = DrapeTarget();
                return;
            }

            var targetHeight = shape == HairZoneShape.PILE ? Mathf.Max(MinPileTargetHeight, PileTargetHeightPerRadius * radius) : CarpetTargetHeight;
            _target = Child("Target", HairLayer, targetHeight, 0f);
            TargetHeight = targetHeight;
            _blocker = Child("Blocker", HairBlockerLayer, BlockerHeight, -transform.position.y);
        }

        /// <summary>
        /// Raises a <c>PILE</c> zone's target to the peak of the heap drawn for it, when its <see cref="IHairHeapTop"/> stands higher
        /// than the target; the target keeps its prism and its collider, and never shrinks (docs/specs/04-hair-world.md rule 3.6.2.1).
        /// </summary>
        internal void FitTargetToHeap()
        {
            Build();
            if (shape != HairZoneShape.PILE || _target is not MeshCollider target || !TryGetComponent<IHairHeapTop>(out var heap))
            {
                return;
            }

            var height = heap.TopMeters - transform.position.y;
            if (!(height > TargetHeight))
            {
                return;
            }

            TargetHeight = height;
            target.sharedMesh = PrismMeshFactory.Create(radius, height, PrismSides);
        }

        /// <summary>The target's height above the zone's center, in meters.</summary>
        internal float TargetHeight { get; private set; }

        private MeshCollider Child(string childName, int layer, float height, float localY)
        {
            var child = new GameObject(childName) { layer = layer };
            child.transform.SetParent(transform, false);
            child.transform.localPosition = new Vector3(0f, localY, 0f);
            var collider = child.AddComponent<MeshCollider>();
            collider.sharedMesh = PrismMeshFactory.Create(radius, height, PrismSides);
            collider.convex = true;
            return collider;
        }

        /// <summary>A box over the drape's slab, from 0.01 m above the surface to 0.05 m above whatever is highest over it, so rays reach it past the furniture's own collider.</summary>
        private BoxCollider DrapeTarget()
        {
            var child = new GameObject("Target") { layer = HairLayer };
            child.transform.SetParent(transform, false);
            var box = child.AddComponent<BoxCollider>();
            if (surface == null)
            {
                box.size = new Vector3(2f * radius, DrapeTargetThickness, 2f * radius);
                box.center = new Vector3(0f, DrapeTargetLift + (DrapeTargetThickness / 2f), 0f);
                return box;
            }

            var top = surface.Top;
            var bottom = top.Center.y + DrapeTargetLift;
            var height = Mathf.Max(top.Center.y, SurfaceColliderTop(surface, top.Center.y)) + DrapeTargetLift + DrapeTargetThickness - bottom;
            child.transform.SetPositionAndRotation(new Vector3(top.Center.x, bottom, top.Center.z), top.Rotation);
            box.size = new Vector3(top.Size.x + (2f * DrapeMargin), height, top.Size.y + (2f * DrapeMargin));
            box.center = new Vector3(0f, height / 2f, 0f);
            return box;
        }

        private static float SurfaceColliderTop(FurnitureAuthoring piece, float fallback)
        {
            var collider = piece.GetComponent<BoxCollider>();
            if (collider == null)
            {
                return fallback;
            }

            return piece.transform.TransformPoint(collider.center + (Vector3.up * (collider.size.y / 2f))).y;
        }

        private void OnDrawGizmos()
        {
            Gizmos.color = Color.yellow;
            Gizmos.DrawWireSphere(transform.position, radius);
#if UNITY_EDITOR
            UnityEditor.Handles.Label(transform.position + (Vector3.up * radius), zoneId);
#endif
        }
    }
}
