using UnityEngine;
using UnityEngine.Rendering;

namespace Golden.Presentation
{
    /// <summary>Creates the placeholder primitives every presentation component builds: no collider, the parent's layer.</summary>
    internal static class PrimitiveFactory
    {
        /// <summary>A primitive child of <paramref name="parent"/> with its collider removed at once, so it never blocks a ray or the player.</summary>
        internal static MeshRenderer Create(PrimitiveType type, string name, Transform parent, Material? material, bool castShadows)
        {
            var primitive = GameObject.CreatePrimitive(type);
            var collider = primitive.GetComponent<Collider>();
            if (collider != null)
            {
                Object.DestroyImmediate(collider);
            }

            primitive.name = name;
            primitive.layer = parent.gameObject.layer;
            primitive.transform.SetParent(parent, false);
            var renderer = primitive.GetComponent<MeshRenderer>();
            if (material != null)
            {
                renderer.sharedMaterial = material;
            }

            renderer.shadowCastingMode = castShadows ? ShadowCastingMode.On : ShadowCastingMode.Off;
            return renderer;
        }

        /// <summary>An empty child of <paramref name="parent"/> on its layer.</summary>
        internal static Transform Empty(string name, Transform parent, Vector3 localPosition)
        {
            var child = new GameObject(name);
            child.layer = parent.gameObject.layer;
            child.transform.SetParent(parent, false);
            child.transform.localPosition = localPosition;
            return child.transform;
        }
    }
}
