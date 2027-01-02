using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using Golden.Config;
using Golden.Core.Ids;
using Golden.Core.Stats;
using Golden.Presentation.Equipment;
using Golden.Runtime.Pantry;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;
using UnityEngine.SceneManagement;
using Object = UnityEngine.Object;

namespace Golden.Editor
{
    /// <summary>
    /// Bakes the pantry's image of every offer (docs/specs/29-pantry-menu.md section 3.3): renderings of the utensil and bag models,
    /// and gold icons for the level upgrades, into <see cref="Folder"/>, and writes <see cref="CatalogPath"/>.
    /// </summary>
    public static class PantryArtBaker
    {
        /// <summary>Where the images and the catalog live.</summary>
        public const string Folder = "Assets/Art/Generated/Pantry";

        /// <summary>The catalog every pantry reads.</summary>
        public const string CatalogPath = Folder + "/PantryArt.asset";

        private const int Size = 512;
        private const int Supersample = 3;
        private const float FrameFill = 0.8f;
        private const float PitchDegrees = 30f;
        private const float YawDegrees = 35f;
        private const string ToolVisualsPath = "Assets/Art/Placeholder/ToolVisuals.asset";

        private static readonly string[] BalancePaths = { "Assets/Config/Playground/PlaygroundBalance.asset", HouseBuilder.BalancePath };
        private static readonly string[] EmptyParts = { "__Mound", "__CupFill", "Orb__Core", "Orb__Rim" };
        private static readonly Color Gold = new Color32(0xE8, 0xB0, 0x4A, 0xFF);

        /// <summary>Menu Golden/Art/Bake Pantry Images: writes every image and the catalog.</summary>
        [MenuItem("Golden/Art/Bake Pantry Images")]
        public static void Bake()
        {
            Directory.CreateDirectory(Folder);
            var offers = new Dictionary<string, MarketOfferConfig>(StringComparer.Ordinal);
            foreach (var path in BalancePaths)
            {
                var balance = AssetDatabase.LoadAssetAtPath<BalanceProfile>(path);
                if (balance == null)
                {
                    continue;
                }

                foreach (var offer in balance.Market)
                {
                    if (offer != null && !offers.ContainsKey(offer.OfferId))
                    {
                        offers[offer.OfferId] = offer;
                    }
                }
            }

            var written = new List<(string OfferId, string Path)>();
            foreach (var pair in offers.OrderBy(p => p.Key, StringComparer.Ordinal))
            {
                var pixels = Draw(pair.Value);
                if (pixels == null)
                {
                    continue;
                }

                var path = $"{Folder}/{pair.Key}.png";
                File.WriteAllBytes(path, pixels.EncodeToPNG());
                Object.DestroyImmediate(pixels);
                written.Add((pair.Key, path));
            }

            AssetDatabase.Refresh();
            var images = new List<(string OfferId, Texture2D Image)>();
            foreach (var (offerId, path) in written)
            {
                ConfigureImport(path);
                images.Add((offerId, AssetDatabase.LoadAssetAtPath<Texture2D>(path)));
            }

            var catalog = AssetDatabase.LoadAssetAtPath<PantryArtCatalog>(CatalogPath);
            if (catalog == null)
            {
                catalog = ScriptableObject.CreateInstance<PantryArtCatalog>();
                AssetDatabase.CreateAsset(catalog, CatalogPath);
            }

            catalog.Configure(images);
            EditorUtility.SetDirty(catalog);
            AssetDatabase.SaveAssets();
        }

        /// <summary>The committed catalog, for the builders; null before the first bake.</summary>
        public static PantryArtCatalog? Catalog() => AssetDatabase.LoadAssetAtPath<PantryArtCatalog>(CatalogPath);

        private static void ConfigureImport(string path)
        {
            AssetDatabase.ImportAsset(path, ImportAssetOptions.ForceSynchronousImport);
            if (AssetImporter.GetAtPath(path) is TextureImporter importer)
            {
                importer.textureType = TextureImporterType.Default;
                importer.alphaIsTransparency = true;
                importer.mipmapEnabled = false;
                importer.sRGBTexture = true;
                importer.npotScale = TextureImporterNPOTScale.None;
                importer.wrapMode = TextureWrapMode.Clamp;
                importer.textureCompression = TextureImporterCompression.Uncompressed;
                importer.SaveAndReimport();
            }
        }

        private static Texture2D? Draw(MarketOfferConfig offer)
        {
            var so = new SerializedObject(offer);
            switch (offer)
            {
                case EquipmentOfferConfig:
                    var equipment = so.FindProperty("equipment").objectReferenceValue as EquipmentConfig;
                    var model = equipment != null ? ToolModel(equipment.EquipmentId) : null;
                    return model != null ? Render(root => EmptyTool(Object.Instantiate(model, root))) : null;
                case ContainerOfferConfig:
                    var container = so.FindProperty("container").objectReferenceValue as ContainerConfig;
                    return container != null ? Render(root => PantryBagModels.Build(container.ContainerId, root)) : null;
                case StatUpgradeOfferConfig:
                    var modifiers = so.FindProperty("modifiers");
                    return modifiers.arraySize > 0 ? PantryIcons.Draw((StatId)modifiers.GetArrayElementAtIndex(0).FindPropertyRelative("stat").enumValueIndex, Size, Supersample, Gold) : null;
                default:
                    return null;
            }
        }

        /// <summary>Hides the parts a rig shows only once hair is collected (the broom's mound, the hand vacuum's cup fill), so the tool shows empty as it is bought.</summary>
        private static GameObject EmptyTool(GameObject tool)
        {
            foreach (var renderer in tool.GetComponentsInChildren<Renderer>(true))
            {
                if (Array.Exists(EmptyParts, part => renderer.name.EndsWith(part, StringComparison.Ordinal)))
                {
                    renderer.enabled = false;
                }
            }

            return tool;
        }

        /// <summary>The Blender model of the tool with <paramref name="equipmentId"/>, through <c>ToolVisuals.asset</c>.</summary>
        private static GameObject? ToolModel(string equipmentId)
        {
            var visuals = AssetDatabase.LoadAssetAtPath<ToolVisualCatalog>(ToolVisualsPath);
            if (visuals == null || !visuals.TryGetKind(new EquipmentId(equipmentId), out var kind))
            {
                return null;
            }

            foreach (var (modelKind, model) in ToolModelAssets.Models)
            {
                if (modelKind == kind)
                {
                    return AssetDatabase.LoadAssetAtPath<GameObject>(ToolModelAssets.ModelPath(model));
                }
            }

            return null;
        }

        /// <summary>Renders what <paramref name="build"/> puts under a root in a preview scene, framed as rule 3.3.3 states, with a transparent background.</summary>
        private static Texture2D Render(Func<Transform, GameObject> build)
        {
            var scene = EditorSceneManager.NewPreviewScene();
            var target = new RenderTexture(Size * Supersample, Size * Supersample, 24, RenderTextureFormat.ARGB32) { antiAliasing = 1 };
            try
            {
                var root = new GameObject("Subject");
                SceneManager.MoveGameObjectToScene(root, scene);
                var subject = build(root.transform);
                foreach (var behaviour in subject.GetComponentsInChildren<MonoBehaviour>(true))
                {
                    behaviour.enabled = false;
                }

                var renderers = subject.GetComponentsInChildren<Renderer>(true).Where(r => r.enabled).ToArray();

                AddLight(scene, "Key", new Color(1f, 1f, 1f), 1.25f, Quaternion.Euler(40f, -30f, 0f));
                AddLight(scene, "Fill", new Color(1f, 0.86f, 0.68f), 0.55f, Quaternion.Euler(15f, 140f, 0f));
                AddLight(scene, "Rim", new Color(0.75f, 0.82f, 1f), 0.45f, Quaternion.Euler(-10f, 200f, 0f));

                var cameraObject = new GameObject("Camera");
                SceneManager.MoveGameObjectToScene(cameraObject, scene);
                var camera = cameraObject.AddComponent<Camera>();
                camera.scene = scene;
                camera.cameraType = CameraType.Preview;
                camera.clearFlags = CameraClearFlags.SolidColor;
                camera.backgroundColor = new Color(0f, 0f, 0f, 0f);
                camera.orthographic = true;
                camera.targetTexture = target;
                camera.rect = new Rect(0f, 0f, 1f, 1f);
                camera.pixelRect = new Rect(0f, 0f, target.width, target.height);
                camera.aspect = 1f;
                var data = cameraObject.AddComponent<UniversalAdditionalCameraData>();
                data.renderPostProcessing = false;
                data.renderShadows = false;
                data.antialiasing = AntialiasingMode.None;

                // Fit the camera to the model's outline: every renderer's box corners, seen along the view.
                var rotation = Quaternion.Euler(PitchDegrees, 180f - YawDegrees, 0f);
                var inverse = Quaternion.Inverse(rotation);
                var min = new Vector3(float.MaxValue, float.MaxValue, float.MaxValue);
                var max = new Vector3(float.MinValue, float.MinValue, float.MinValue);
                foreach (var renderer in renderers)
                {
                    foreach (var point in Outline(renderer))
                    {
                        var local = inverse * point;
                        min = Vector3.Min(min, local);
                        max = Vector3.Max(max, local);
                    }
                }

                var middle = rotation * ((min + max) / 2f);
                var depth = max.z - min.z;
                var distance = depth + 1f;
                camera.transform.SetPositionAndRotation(middle - (rotation * Vector3.forward * distance), rotation);
                camera.orthographicSize = Mathf.Max(max.x - min.x, max.y - min.y) / 2f / FrameFill;
                camera.nearClipPlane = 0.01f;
                camera.farClipPlane = distance + depth + 1f;
                // A model can hold parts that never draw, so frame a second time on the pixels the first render shows.
                var large = Capture(camera, target);
                if (VisibleArea(large, out var visible))
                {
                    var size = camera.orthographicSize;
                    var offset = (camera.transform.right * ((visible.center.x - 0.5f) * 2f * size)) + (camera.transform.up * ((visible.center.y - 0.5f) * 2f * size));
                    camera.transform.position += offset;
                    camera.orthographicSize = Mathf.Max(visible.width, visible.height) * size / FrameFill;
                    Object.DestroyImmediate(large);
                    large = Capture(camera, target);
                }

                var image = Downsample(large, Supersample);
                Object.DestroyImmediate(large);
                return image;
            }
            finally
            {
                target.Release();
                Object.DestroyImmediate(target);
                EditorSceneManager.ClosePreviewScene(scene);
            }
        }

        private static Texture2D Capture(Camera camera, RenderTexture target)
        {
            camera.Render();
            var previous = RenderTexture.active;
            RenderTexture.active = target;
            var image = new Texture2D(target.width, target.height, TextureFormat.RGBA32, false, false);
            image.ReadPixels(new Rect(0, 0, target.width, target.height), 0, 0);
            image.Apply();
            RenderTexture.active = previous;
            return image;
        }

        /// <summary>The part of <paramref name="image"/> with any coverage, in 0 to 1 coordinates from the lower left; false when nothing drew.</summary>
        private static bool VisibleArea(Texture2D image, out Rect area)
        {
            var pixels = image.GetPixels32();
            int minX = image.width, minY = image.height, maxX = -1, maxY = -1;
            for (var y = 0; y < image.height; y++)
            {
                for (var x = 0; x < image.width; x++)
                {
                    if (pixels[(y * image.width) + x].a > 8)
                    {
                        minX = Mathf.Min(minX, x);
                        maxX = Mathf.Max(maxX, x);
                        minY = Mathf.Min(minY, y);
                        maxY = Mathf.Max(maxY, y);
                    }
                }
            }

            area = maxX < 0 ? default : Rect.MinMaxRect((float)minX / image.width, (float)minY / image.height, (float)(maxX + 1) / image.width, (float)(maxY + 1) / image.height);
            return maxX >= 0;
        }

        /// <summary>The world positions of a renderer's mesh vertices, or its box corners when it has no readable mesh.</summary>
        private static IEnumerable<Vector3> Outline(Renderer renderer)
        {
            var filter = renderer.GetComponent<MeshFilter>();
            var mesh = filter != null ? filter.sharedMesh : (renderer as SkinnedMeshRenderer)?.sharedMesh;
            if (mesh != null && mesh.isReadable)
            {
                var matrix = renderer.transform.localToWorldMatrix;
                foreach (var vertex in mesh.vertices)
                {
                    yield return matrix.MultiplyPoint3x4(vertex);
                }

                yield break;
            }

            var bounds = renderer.bounds;
            for (var i = 0; i < 8; i++)
            {
                yield return bounds.center + Vector3.Scale(bounds.extents, new Vector3((i & 1) == 0 ? -1 : 1, (i & 2) == 0 ? -1 : 1, (i & 4) == 0 ? -1 : 1));
            }
        }

        private static void AddLight(Scene scene, string name, Color color, float intensity, Quaternion rotation)
        {
            var go = new GameObject(name);
            SceneManager.MoveGameObjectToScene(go, scene);
            go.transform.rotation = rotation;
            var light = go.AddComponent<Light>();
            light.type = LightType.Directional;
            light.color = color;
            light.intensity = intensity;
            light.shadows = LightShadows.None;
        }

        /// <summary>Averages each <paramref name="factor"/> square of pixels, with colors weighted by alpha so edges stay clean.</summary>
        internal static Texture2D Downsample(Texture2D source, int factor)
        {
            var width = source.width / factor;
            var height = source.height / factor;
            var input = source.GetPixels();
            var output = new Color[width * height];
            for (var y = 0; y < height; y++)
            {
                for (var x = 0; x < width; x++)
                {
                    float r = 0f, g = 0f, b = 0f, a = 0f;
                    for (var dy = 0; dy < factor; dy++)
                    {
                        for (var dx = 0; dx < factor; dx++)
                        {
                            var c = input[(((y * factor) + dy) * source.width) + (x * factor) + dx];
                            r += c.r * c.a;
                            g += c.g * c.a;
                            b += c.b * c.a;
                            a += c.a;
                        }
                    }

                    output[(y * width) + x] = a > 0f ? new Color(r / a, g / a, b / a, a / (factor * factor)) : new Color(0f, 0f, 0f, 0f);
                }
            }

            var image = new Texture2D(width, height, TextureFormat.RGBA32, false, false);
            image.SetPixels(output);
            image.Apply();
            return image;
        }
    }
}
