using UnityEngine;

namespace Golden.Runtime.Furniture
{
    /// <summary>A fixed piece of furniture: its kind, its label and the top surface hair lies on (docs/specs/14-furniture.md rules 3.1 and 3.3.1).</summary>
    /// <remarks>The root also holds one <c>BoxCollider</c> on layer Environment and is static; the builder sets both.</remarks>
    public sealed class FurnitureAuthoring : MonoBehaviour
    {
        [SerializeField] private FurnitureKind kind;
        [SerializeField] private string label = "";
        [SerializeField] private Vector3 topCenterLocal;
        [SerializeField] private Vector2 topSize;

        /// <summary>The piece's kind.</summary>
        public FurnitureKind Kind => kind;

        /// <summary>The piece's label, the same text as its root object's name.</summary>
        public string Label => label;

        /// <summary>The top surface in world space: its center, its size (x by z, meters) and its rotation.</summary>
        public (Vector3 Center, Vector2 Size, Quaternion Rotation) Top
        {
            get
            {
                var scale = transform.lossyScale;
                return (transform.TransformPoint(topCenterLocal), new Vector2(topSize.x * scale.x, topSize.y * scale.z), transform.rotation);
            }
        }

        /// <summary>Sets every field; for tests and the playground builder.</summary>
        internal void Configure(FurnitureKind furnitureKind, string furnitureLabel, Vector3 topCenter, Vector2 size)
        {
            kind = furnitureKind;
            label = furnitureLabel;
            topCenterLocal = topCenter;
            topSize = size;
        }
    }
}
