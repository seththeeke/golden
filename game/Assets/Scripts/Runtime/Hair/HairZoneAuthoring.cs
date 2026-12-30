using Golden.Core.Hair;
using Golden.Core.Ids;
using UnityEngine;
using Numerics = System.Numerics;

namespace Golden.Runtime.Hair
{
    /// <summary>A hair zone in a scene: its definition and its target and blocker colliders (docs/specs/04-hair-world.md rules 3.6.1, 3.6.2, 3.6.6, 3.6.7).</summary>
    public sealed class HairZoneAuthoring : MonoBehaviour
    {
        /// <summary>Layer of the targeting collider.</summary>
        public const int HairLayer = 8;

        /// <summary>Layer of the movement blocker.</summary>
        public const int HairBlockerLayer = 9;

        /// <summary>Height of every blocker, floor to ceiling.</summary>
        public const float BlockerHeight = 4.0f;

        private const int PrismSides = 16;
        private const float MinPileTargetHeight = 0.2f;
        private const float PileTargetHeightPerRadius = 0.6f;
        private const float CarpetTargetHeight = 0.2f;

        [SerializeField] private string zoneId = "";
        [SerializeField] private string roomId = "";
        [SerializeField] private float radius = 1f;
        [SerializeField] private float initialHair = 100f;
        [SerializeField] private HairZoneShape shape = HairZoneShape.PILE;

        private MeshCollider? _target;
        private MeshCollider? _blocker;

        /// <summary>The zone's id.</summary>
        public ZoneId ZoneId => new ZoneId(zoneId);

        /// <summary>The zone's radius.</summary>
        public float Radius => radius;

        /// <summary>The collider targeting rays hit, on layer Hair.</summary>
        public Collider TargetCollider
        {
            get
            {
                Build();
                return _target!;
            }
        }

        /// <summary>The collider that stops movement, on layer HairBlocker.</summary>
        public Collider BlockerCollider
        {
            get
            {
                Build();
                return _blocker!;
            }
        }

        /// <summary>The zone as a definition; its center is this object's position.</summary>
        public HairZoneDefinition ToDefinition()
        {
            var p = transform.position;
            return new HairZoneDefinition(new ZoneId(zoneId), new RoomId(roomId), new Numerics.Vector3(p.x, p.y, p.z), Exact(radius), Exact(initialHair), shape);
        }

        /// <summary>Sets every field; for tests and the playground builder.</summary>
        internal void Configure(string zone, string room, float zoneRadius, float hair, HairZoneShape zoneShape)
        {
            zoneId = zone;
            roomId = room;
            radius = zoneRadius;
            initialHair = hair;
            shape = zoneShape;
        }

        private static double Exact(float value) => (double)(decimal)value;

        private void Awake() => Build();

        private void Build()
        {
            if (_target != null)
            {
                return;
            }

            var targetHeight = shape == HairZoneShape.PILE ? Mathf.Max(MinPileTargetHeight, PileTargetHeightPerRadius * radius) : CarpetTargetHeight;
            _target = Child("Target", HairLayer, targetHeight, 0f);
            _blocker = Child("Blocker", HairBlockerLayer, BlockerHeight, -transform.position.y);
        }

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
