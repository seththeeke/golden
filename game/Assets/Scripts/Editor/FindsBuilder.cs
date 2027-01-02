using System.IO;
using System.Linq;
using Golden.Core.Finds;
using Golden.Runtime.Finds;
using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.SceneManagement;

namespace Golden.Editor
{
    /// <summary>Builds the coin and bundle prefabs and the scene root <c>Finds</c> (docs/specs/32-hair-finds.md section 6).</summary>
    internal static class FindsBuilder
    {
        /// <summary>The scene root holding the spawner, the pickup and the amount text.</summary>
        public const string RootName = "Finds";

        public const string PrefabFolder = "Assets/Prefabs/Finds";

        public const string CoinPrefabPath = PrefabFolder + "/Coin.prefab";

        public const string BundlePrefabPath = PrefabFolder + "/CoinBundle.prefab";

        private const float CoinDiameter = 0.16f;
        private const float CoinThickness = 0.025f;
        private const float BundleHeight = 0.30f;
        private const float BundleWidth = 0.24f;

        /// <summary>Replaces the root <c>Finds</c> in <paramref name="scene"/> and wires it to the zones and the player.</summary>
        public static void Build(Scene scene)
        {
            foreach (var old in scene.GetRootGameObjects().Where(go => go.name == RootName))
            {
                Object.DestroyImmediate(old);
            }

            var coin = Prefab(FindKind.COIN, CoinPrefabPath);
            var bundle = Prefab(FindKind.BUNDLE, BundlePrefabPath);
            var roots = scene.GetRootGameObjects();
            var player = roots.FirstOrDefault(go => go.name == "Player");
            var registry = roots.Select(go => go.GetComponentInChildren<Golden.Runtime.Hair.HairZoneRegistry>(true)).FirstOrDefault(r => r != null);
            var root = new GameObject(RootName);
            SceneManager.MoveGameObjectToScene(root, scene);
            var spawner = root.AddComponent<FindSpawner>();
            PlaygroundBuilder.SetFields(spawner, ("zones", registry), ("player", player != null ? player.transform : null), ("coinPrefab", coin), ("bundlePrefab", bundle));
            var pickup = root.AddComponent<FindPickup>();
            PlaygroundBuilder.SetFields(pickup, ("spawner", spawner), ("input", player != null ? player.GetComponent<Golden.Runtime.Player.PlayerInputReader>() : null));
            root.AddComponent<Golden.Presentation.Finds.FindAmountText>();
        }

        /// <summary>A find prefab: <c>FindVisual</c> on the root at the resting point, a <c>Body</c> that spins and bobs, the fallback shape, and a coin's glint.</summary>
        private static FindVisual Prefab(FindKind kind, string path)
        {
            Directory.CreateDirectory(PrefabFolder);
            var root = new GameObject(kind == FindKind.COIN ? "Coin" : "CoinBundle");
            try
            {
                var body = new GameObject("Body").transform;
                body.SetParent(root.transform, false);
                Renderer? glint = null;
                if (kind == FindKind.COIN)
                {
                    // A coin stands on its edge: the cylinder's axis lies along z, its bottom edge at the origin.
                    Shape(body, PrimitiveType.Cylinder, new Vector3(0f, CoinDiameter / 2f, 0f), Quaternion.Euler(90f, 0f, 0f), new Vector3(CoinDiameter, CoinThickness / 2f, CoinDiameter), Gold());
                    var spark = Shape(body, PrimitiveType.Quad, new Vector3(0f, CoinDiameter, 0f), Quaternion.identity, Vector3.one * 0.08f, Glint());
                    spark.name = "Glint";
                    glint = spark.GetComponent<Renderer>();
                    glint.enabled = false;
                }
                else
                {
                    Shape(body, PrimitiveType.Sphere, new Vector3(0f, BundleHeight / 2f, 0f), Quaternion.identity, new Vector3(BundleWidth, BundleHeight, BundleWidth), Sack());
                }

                var visual = root.AddComponent<FindVisual>();
                visual.Configure(kind, body, glint);
                return PrefabUtility.SaveAsPrefabAsset(root, path).GetComponent<FindVisual>();
            }
            finally
            {
                Object.DestroyImmediate(root);
            }
        }

        private static GameObject Shape(Transform parent, PrimitiveType type, Vector3 position, Quaternion rotation, Vector3 scale, Material material)
        {
            var shape = GameObject.CreatePrimitive(type);
            Object.DestroyImmediate(shape.GetComponent<Collider>());
            shape.name = "Fallback";
            shape.transform.SetParent(parent, false);
            shape.transform.localPosition = position;
            shape.transform.localRotation = rotation;
            shape.transform.localScale = scale;
            var renderer = shape.GetComponent<Renderer>();
            renderer.sharedMaterial = material;
            renderer.shadowCastingMode = type == PrimitiveType.Quad ? ShadowCastingMode.Off : ShadowCastingMode.On;
            return shape;
        }

        private static Material Gold()
        {
            var material = PlaygroundBuilder.LitMaterial("FindGold", PlaygroundBuilder.Hex(0xE0B040));
            material.SetFloat("_Metallic", 1f);
            material.SetFloat("_Smoothness", 0.8f);
            return material;
        }

        private static Material Sack() => PlaygroundBuilder.LitMaterial("FindSack", PlaygroundBuilder.Hex(0xB08A5A));

        private static Material Glint()
        {
            var material = PlaygroundBuilder.TransparentMaterial("FindGlint", Color.white);
            material.SetColor("_EmissionColor", Color.white * 2f);
            material.EnableKeyword("_EMISSION");
            return material;
        }
    }
}
