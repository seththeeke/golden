using UnityEngine;

namespace Golden.Editor
{
    /// <summary>The primitive bag models the pantry baker renders until the Blender bags of docs/specs/28-pantry-menu.md leg SHOP-4 (rule 3.3.5).</summary>
    internal static class PantryBagModels
    {
        /// <summary>Builds the bag with <paramref name="containerId"/> under <paramref name="parent"/>; an unknown id builds a plain box.</summary>
        public static GameObject Build(string containerId, Transform parent)
        {
            var root = new GameObject(containerId);
            root.transform.SetParent(parent, false);
            switch (containerId)
            {
                case "small-bag":
                    PhannyPack(root.transform);
                    break;
                case "laundry-sack":
                    Backpack(root.transform);
                    break;
                case "portable-bin":
                    PortableBin(root.transform);
                    break;
                case "wheelie-bin":
                    WheelieBin(root.transform);
                    break;
                case "pocket-dimension":
                    PocketDimension(root.transform);
                    break;
                default:
                    Part(root.transform, PrimitiveType.Cube, Vector3.zero, Vector3.one * 0.3f, Vector3.zero, Lit(new Color(0.5f, 0.5f, 0.5f), 0.3f));
                    break;
            }

            return root;
        }

        private static void PhannyPack(Transform root)
        {
            var fabric = Lit(new Color(0.16f, 0.55f, 0.58f), 0.25f);
            var belt = Lit(new Color(0.12f, 0.12f, 0.14f), 0.2f);
            var metal = Lit(new Color(0.85f, 0.85f, 0.88f), 0.7f, 0.9f);
            Part(root, PrimitiveType.Capsule, Vector3.zero, new Vector3(0.16f, 0.2f, 0.09f), new Vector3(0f, 0f, 90f), fabric);
            Part(root, PrimitiveType.Cube, new Vector3(0f, 0.035f, -0.045f), new Vector3(0.3f, 0.008f, 0.01f), Vector3.zero, metal);
            Part(root, PrimitiveType.Cube, new Vector3(-0.36f, 0.0f, 0.02f), new Vector3(0.34f, 0.045f, 0.012f), new Vector3(0f, 18f, 0f), belt);
            Part(root, PrimitiveType.Cube, new Vector3(0.36f, 0.0f, 0.02f), new Vector3(0.34f, 0.045f, 0.012f), new Vector3(0f, -18f, 0f), belt);
            Part(root, PrimitiveType.Cube, new Vector3(0.53f, 0.0f, 0.075f), new Vector3(0.05f, 0.06f, 0.025f), new Vector3(0f, -18f, 0f), metal);
        }

        private static void Backpack(Transform root)
        {
            var fabric = Lit(new Color(0.72f, 0.2f, 0.18f), 0.25f);
            var dark = Lit(new Color(0.2f, 0.08f, 0.08f), 0.2f);
            Part(root, PrimitiveType.Cube, new Vector3(0f, 0.2f, 0f), new Vector3(0.32f, 0.36f, 0.18f), Vector3.zero, fabric);
            Part(root, PrimitiveType.Capsule, new Vector3(0f, 0.38f, 0f), new Vector3(0.18f, 0.16f, 0.18f), new Vector3(0f, 0f, 90f), fabric);
            Part(root, PrimitiveType.Cube, new Vector3(0f, 0.12f, 0.11f), new Vector3(0.24f, 0.16f, 0.06f), Vector3.zero, dark);
            Part(root, PrimitiveType.Cube, new Vector3(-0.09f, 0.24f, -0.1f), new Vector3(0.05f, 0.4f, 0.02f), new Vector3(-8f, 0f, 0f), dark);
            Part(root, PrimitiveType.Cube, new Vector3(0.09f, 0.24f, -0.1f), new Vector3(0.05f, 0.4f, 0.02f), new Vector3(-8f, 0f, 0f), dark);
            Part(root, PrimitiveType.Cube, new Vector3(0f, 0.49f, 0f), new Vector3(0.1f, 0.03f, 0.03f), Vector3.zero, dark);
        }

        private static void PortableBin(Transform root)
        {
            var plastic = Lit(new Color(0.3f, 0.45f, 0.68f), 0.45f);
            var rim = Lit(new Color(0.22f, 0.32f, 0.5f), 0.45f);
            Part(root, PrimitiveType.Cylinder, new Vector3(0f, 0.17f, 0f), new Vector3(0.34f, 0.17f, 0.34f), Vector3.zero, plastic);
            Part(root, PrimitiveType.Cylinder, new Vector3(0f, 0.345f, 0f), new Vector3(0.37f, 0.012f, 0.37f), Vector3.zero, rim);
            Part(root, PrimitiveType.Cube, new Vector3(-0.19f, 0.28f, 0f), new Vector3(0.04f, 0.03f, 0.12f), Vector3.zero, rim);
            Part(root, PrimitiveType.Cube, new Vector3(0.19f, 0.28f, 0f), new Vector3(0.04f, 0.03f, 0.12f), Vector3.zero, rim);
        }

        private static void WheelieBin(Transform root)
        {
            var body = Lit(new Color(0.2f, 0.52f, 0.28f), 0.4f);
            var lid = Lit(new Color(0.16f, 0.42f, 0.22f), 0.45f);
            var rubber = Lit(new Color(0.08f, 0.08f, 0.09f), 0.2f);
            Part(root, PrimitiveType.Cube, new Vector3(0f, 0.3f, 0f), new Vector3(0.4f, 0.56f, 0.44f), Vector3.zero, body);
            Part(root, PrimitiveType.Cube, new Vector3(0f, 0.6f, -0.01f), new Vector3(0.44f, 0.04f, 0.5f), new Vector3(-4f, 0f, 0f), lid);
            Part(root, PrimitiveType.Cylinder, new Vector3(0f, 0.6f, 0.24f), new Vector3(0.03f, 0.22f, 0.03f), new Vector3(0f, 0f, 90f), rubber);
            Part(root, PrimitiveType.Cylinder, new Vector3(-0.22f, 0.06f, 0.2f), new Vector3(0.12f, 0.02f, 0.12f), new Vector3(0f, 0f, 90f), rubber);
            Part(root, PrimitiveType.Cylinder, new Vector3(0.22f, 0.06f, 0.2f), new Vector3(0.12f, 0.02f, 0.12f), new Vector3(0f, 0f, 90f), rubber);
            Part(root, PrimitiveType.Cube, new Vector3(0f, 0.5f, 0.235f), new Vector3(0.3f, 0.03f, 0.03f), Vector3.zero, lid);
        }

        private static void PocketDimension(Transform root)
        {
            var core = Lit(new Color(0.05f, 0.01f, 0.09f), 0.95f);
            core.EnableKeyword("_EMISSION");
            core.SetColor("_EmissionColor", new Color(0.12f, 0.02f, 0.22f));
            var ring = Lit(new Color(0.62f, 0.38f, 1f), 0.9f);
            ring.EnableKeyword("_EMISSION");
            ring.SetColor("_EmissionColor", new Color(0.55f, 0.3f, 0.95f) * 1.4f);
            var spark = Lit(new Color(0.9f, 0.8f, 1f), 0.9f);
            spark.EnableKeyword("_EMISSION");
            spark.SetColor("_EmissionColor", new Color(0.9f, 0.75f, 1f) * 1.6f);
            var center = new Vector3(0f, 0.25f, 0f);
            Part(root, PrimitiveType.Sphere, center, Vector3.one * 0.3f, Vector3.zero, core);
            const int Segments = 28;
            for (var i = 0; i < Segments; i++)
            {
                var angle = i * 360f / Segments;
                var direction = Quaternion.Euler(0f, 0f, 24f) * Quaternion.Euler(0f, angle, 0f) * Vector3.forward;
                var tilt = Quaternion.Euler(64f, 0f, 0f);
                Part(root, PrimitiveType.Cube, center + (tilt * direction * 0.27f), new Vector3(0.062f, 0.018f, 0.03f), (tilt * Quaternion.Euler(0f, 0f, 24f) * Quaternion.Euler(0f, angle + 90f, 0f)).eulerAngles, ring);
            }

            Part(root, PrimitiveType.Sphere, center + new Vector3(0.06f, 0.07f, 0.12f), Vector3.one * 0.03f, Vector3.zero, spark);
            Part(root, PrimitiveType.Sphere, center + new Vector3(-0.2f, 0.16f, 0.02f), Vector3.one * 0.02f, Vector3.zero, spark);
        }

        private static void Part(Transform parent, PrimitiveType type, Vector3 position, Vector3 scale, Vector3 euler, Material material)
        {
            var go = GameObject.CreatePrimitive(type);
            Object.DestroyImmediate(go.GetComponent<Collider>());
            go.transform.SetParent(parent, false);
            go.transform.localPosition = position;
            go.transform.localRotation = Quaternion.Euler(euler);
            go.transform.localScale = scale;
            go.GetComponent<Renderer>().sharedMaterial = material;
        }

        private static Material Lit(Color color, float smoothness, float metallic = 0f)
        {
            var material = new Material(Shader.Find("Universal Render Pipeline/Lit"));
            material.SetColor("_BaseColor", color);
            material.SetFloat("_Smoothness", smoothness);
            material.SetFloat("_Metallic", metallic);
            return material;
        }
    }
}
