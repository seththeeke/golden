using System.Collections.Generic;
using System.IO;
using System.Linq;
using Golden.Presentation.Skins;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.SceneManagement;

namespace Golden.Editor
{
    /// <summary>Draws the house's Blender models and surfaces over its graybox (docs/specs/26-house-art.md).</summary>
    /// <remarks>Runs last in <see cref="HouseBuilder.Rebuild"/>. Every skin is a child of the root <c>Skins</c> with no collider and a <see cref="ModelSkin"/> naming the graybox renderers it draws in place of; the graybox keeps its colliders, materials and bounds.</remarks>
    [Unity.Scripting.LifecycleManagement.NoAutoStaticsCleanup]
    public static partial class HouseSkins
    {
        public const string RootName = "Skins";
        public const string TexturesFolder = "Assets/Art/Textures/House";
        public const string MaterialsFolder = "Assets/Art/Materials/House";
        public const string MeshesFolder = "Assets/Art/Generated/HouseSkins";

        /// <summary>Real-world size in meters of one repeat of each surface texture (art-source/housesurfaces/build.py).</summary>
        private static readonly Dictionary<string, float> SurfaceMeters = new Dictionary<string, float>
        {
            { "OakFloor", 2.4f },
            { "Plaster", 2.0f },
            { "Ceiling", 1.5f },
            { "WhiteBrick", 0.8f },
            { "WhiteTile", 0.6f },
            { "Lawn", 4.0f },
        };

        /// <summary>Menu Golden/Art/Apply House Skins: rebuilds the skins of the open house scene and saves it.</summary>
        [MenuItem("Golden/Art/Apply House Skins")]
        public static void ApplyToHouse()
        {
            var scene = EditorSceneManager.OpenScene(HouseBuilder.ScenePath);
            Build(scene);
            EditorSceneManager.MarkSceneDirty(scene);
            EditorSceneManager.SaveScene(scene);
            AssetDatabase.SaveAssets();
        }

        /// <summary>Builds every skin of the house under a fresh root <c>Skins</c>.</summary>
        public static void Build(Scene scene)
        {
            foreach (var old in scene.GetRootGameObjects().Where(go => go.name == RootName))
            {
                Object.DestroyImmediate(old);
            }

            Directory.CreateDirectory(MeshesFolder);
            Directory.CreateDirectory(MaterialsFolder);
            ConfigureTextures();
            var root = new GameObject(RootName);
            SceneManager.MoveGameObjectToScene(root, scene);
            BuildSurfaces(scene, Group(root.transform, "SkinSurfaces"));
            BuildTrim(scene, Group(root.transform, "SkinTrim"));
            BuildFireplace(scene, Group(root.transform, "SkinFireplace"));
            BuildModels(scene, root.transform);
            BuildRoomSurfaces(scene, Group(root.transform, "SkinRoomSurfaces"));
            BuildRooms(scene, root.transform);
            BakeMirrorProbe(root.transform);
            AssetDatabase.SaveAssets();
        }

        // ------------------------------------------------------------------ helpers

        internal static Transform Group(Transform parent, string name)
        {
            var group = new GameObject(name).transform;
            group.SetParent(parent, false);
            return group;
        }

        /// <summary>A skin object at <paramref name="pose"/>'s world position and rotation, drawing in place of <paramref name="replaced"/>.</summary>
        internal static GameObject SkinAt(Transform parent, string name, Transform pose, params Renderer[] replaced)
        {
            var skin = new GameObject(name);
            skin.transform.SetParent(parent, false);
            skin.transform.SetPositionAndRotation(pose.position, pose.rotation);
            skin.AddComponent<ModelSkin>().Configure(replaced.Where(r => r != null).ToArray());
            return skin;
        }

        /// <summary>An instance of the model prefab at <paramref name="path"/> under <paramref name="skin"/>, with every collider removed.</summary>
        internal static GameObject AddModel(GameObject skin, string path, Vector3 localPosition, Quaternion localRotation, Vector3 localScale)
        {
            var prefab = AssetDatabase.LoadAssetAtPath<GameObject>(path);
            if (prefab == null)
            {
                throw new FileNotFoundException($"Build the model {path} first", path);
            }

            var instance = (GameObject)PrefabUtility.InstantiatePrefab(prefab, skin.transform);
            instance.transform.localPosition = localPosition;
            instance.transform.localRotation = localRotation;
            instance.transform.localScale = localScale;
            foreach (var collider in instance.GetComponentsInChildren<Collider>(true))
            {
                Object.DestroyImmediate(collider);
            }

            return instance;
        }

        internal static Renderer[] RenderersUnder(GameObject piece) => piece.GetComponentsInChildren<Renderer>(true);

        internal static GameObject? Find(Scene scene, string path)
        {
            var parts = path.Split('/');
            var root = scene.GetRootGameObjects().FirstOrDefault(go => go.name == parts[0]);
            if (root == null)
            {
                return null;
            }

            var t = parts.Length == 1 ? root.transform : root.transform.Find(string.Join("/", parts.Skip(1)));
            return t == null ? null : t.gameObject;
        }

        internal static GameObject Require(Scene scene, string path)
        {
            var found = Find(scene, path);
            if (found == null)
            {
                throw new System.InvalidOperationException($"The house has no {path}; rebuild it first");
            }

            return found;
        }

        // ---------------------------------------------------------------- materials

        private static void ConfigureTextures()
        {
            foreach (var guid in AssetDatabase.FindAssets("t:Texture2D", new[] { TexturesFolder }))
            {
                var path = AssetDatabase.GUIDToAssetPath(guid);
                var importer = (TextureImporter)AssetImporter.GetAtPath(path);
                var normal = path.EndsWith("_Normal.png", System.StringComparison.Ordinal);
                var card = path.Contains("Card_") || path.Contains("Art_") || path.Contains("Board_");
                var changed = false;
                void Set<T>(T current, T wanted, System.Action<T> apply)
                {
                    if (!EqualityComparer<T>.Default.Equals(current, wanted))
                    {
                        apply(wanted);
                        changed = true;
                    }
                }

                Set(importer.textureType, normal ? TextureImporterType.NormalMap : TextureImporterType.Default, v => importer.textureType = v);
                Set(importer.wrapMode, card ? TextureWrapMode.Clamp : TextureWrapMode.Repeat, v => importer.wrapMode = v);
                Set(importer.anisoLevel, 8, v => importer.anisoLevel = v);
                Set(importer.maxTextureSize, 2048, v => importer.maxTextureSize = v);
                Set(importer.alphaIsTransparency, card, v => importer.alphaIsTransparency = v);
                Set(importer.mipMapsPreserveCoverage, card, v => importer.mipMapsPreserveCoverage = v);
                if (card)
                {
                    Set(importer.alphaTestReferenceValue, 0.4f, v => importer.alphaTestReferenceValue = v);
                }

                if (changed)
                {
                    importer.SaveAndReimport();
                }
            }
        }

        internal static Texture2D? Texture(string name) => AssetDatabase.LoadAssetAtPath<Texture2D>($"{TexturesFolder}/{name}.png");

        /// <summary>A URP Lit material in <see cref="MaterialsFolder"/>, created when missing and set to the given look every build.</summary>
        internal static Material LitMaterial(string name, int rgb, float smoothness, float metallic = 0f, string? surface = null, float bumpScale = 1f)
        {
            var path = $"{MaterialsFolder}/{name}.mat";
            var material = AssetDatabase.LoadAssetAtPath<Material>(path);
            if (material == null)
            {
                material = new Material(Shader.Find("Universal Render Pipeline/Lit"));
                AssetDatabase.CreateAsset(material, path);
            }

            material.SetColor("_BaseColor", PlaygroundBuilder.Hex(rgb));
            material.SetFloat("_Smoothness", smoothness);
            material.SetFloat("_Metallic", metallic);
            if (surface != null)
            {
                var albedo = Texture(surface + "_Albedo");
                var normal = Texture(surface + "_Normal");
                material.SetTexture("_BaseMap", albedo);
                material.SetTexture("_BumpMap", normal);
                material.SetFloat("_BumpScale", bumpScale);
                if (normal != null)
                {
                    material.EnableKeyword("_NORMALMAP");
                }
            }

            material.enableInstancing = true;
            EditorUtility.SetDirty(material);
            return material;
        }

        internal static Material Emissive(string name, int rgb, float intensity)
        {
            var material = LitMaterial(name, rgb, 0.5f);
            material.SetColor("_EmissionColor", PlaygroundBuilder.Hex(rgb) * Mathf.Pow(2f, intensity));
            material.EnableKeyword("_EMISSION");
            material.globalIlluminationFlags = MaterialGlobalIlluminationFlags.RealtimeDirectEmission;
            EditorUtility.SetDirty(material);
            return material;
        }

        // ----------------------------------------------------------------- surfaces

        /// <summary>A copy of the axis-aligned box <paramref name="box"/> whose UVs are world meters over <paramref name="meters"/>, so the texture keeps its real size and runs on across neighboring boxes.</summary>
        internal static Renderer SurfaceCopy(Transform parent, Renderer box, Material material, float meters, bool castShadows = true)
        {
            var skin = SkinAt(parent, box.name, box.transform, box);
            var size = box.transform.lossyScale;
            var owner = box.transform.parent == null ? "Root" : box.transform.parent.name;
            var key = $"{owner}_{box.name}_{material.name}";
            var siblings = box.transform.parent;
            if (siblings != null && siblings.Cast<Transform>().Count(t => t.name == box.name) > 1)
            {
                // Siblings sharing a name (the pool room's six floors) each keep their own mesh.
                key += "_" + box.transform.GetSiblingIndex();
            }
            var mesh = WorldBoxMesh(key, box.transform.position, size, meters);
            skin.AddComponent<MeshFilter>().sharedMesh = mesh;
            var renderer = skin.AddComponent<MeshRenderer>();
            renderer.sharedMaterial = material;
            renderer.shadowCastingMode = castShadows ? ShadowCastingMode.On : ShadowCastingMode.Off;
            skin.layer = box.gameObject.layer;
            return renderer;
        }

        private static readonly Vector3[] FaceNormals = { Vector3.right, Vector3.left, Vector3.up, Vector3.down, Vector3.forward, Vector3.back };

        private static Mesh WorldBoxMesh(string key, Vector3 center, Vector3 size, float meters)
        {
            var path = $"{MeshesFolder}/{key}.asset";
            var mesh = AssetDatabase.LoadAssetAtPath<Mesh>(path);
            if (mesh == null)
            {
                mesh = new Mesh();
                AssetDatabase.CreateAsset(mesh, path);
            }

            mesh.Clear();
            var verts = new List<Vector3>();
            var uvs = new List<Vector2>();
            var tris = new List<int>();
            var half = size * 0.5f;
            foreach (var n in FaceNormals)
            {
                var u = Mathf.Abs(n.y) > 0.5f ? Vector3.right : (Mathf.Abs(n.x) > 0.5f ? Vector3.forward : Vector3.right);
                var v = Mathf.Abs(n.y) > 0.5f ? Vector3.forward : Vector3.up;
                if (Vector3.Dot(Vector3.Cross(u, v), n) < 0f)
                {
                    u = -u;
                }

                var start = verts.Count;
                for (var i = 0; i < 4; i++)
                {
                    var su = (i == 1 || i == 2) ? 1f : -1f;
                    var sv = i >= 2 ? 1f : -1f;
                    var local = Vector3.Scale(n + (u * su) + (v * sv), half);
                    verts.Add(local);
                    var world = center + local;
                    uvs.Add(new Vector2(Vector3.Dot(world, u), Vector3.Dot(world, v)) / meters);
                }

                foreach (var (a, b, c) in new[] { (0, 1, 2), (0, 2, 3) })
                {
                    var facing = Vector3.Dot(Vector3.Cross(verts[start + b] - verts[start + a], verts[start + c] - verts[start + a]), n) > 0f;
                    tris.AddRange(facing ? new[] { start + a, start + b, start + c } : new[] { start + a, start + c, start + b });
                }
            }

            mesh.SetVertices(verts);
            mesh.SetUVs(0, uvs);
            mesh.SetTriangles(tris, 0);
            mesh.RecalculateNormals();
            mesh.RecalculateTangents();
            mesh.RecalculateBounds();
            EditorUtility.SetDirty(mesh);
            return mesh;
        }

        private static void BuildSurfaces(Scene scene, Transform parent)
        {
            var oak = LitMaterial("OakFloor", 0xFFFFFF, 0.42f, 0f, "OakFloor", 0.6f);
            var plaster = LitMaterial("Plaster", 0xFFFFFF, 0.12f, 0f, "Plaster", 0.35f);
            var ceiling = LitMaterial("Ceiling", 0xFFFFFF, 0.08f, 0f, "Ceiling", 0.5f);
            var trim = LitMaterial("TrimWhite", 0xF4F2EC, 0.55f);
            foreach (var roomName in new[] { "GreatRoom", "Entry" })
            {
                var room = Require(scene, "House/" + roomName).transform;
                foreach (Transform child in room)
                {
                    var renderer = child.GetComponent<Renderer>();
                    if (renderer == null)
                    {
                        continue;
                    }

                    if (child.name == "Floor")
                    {
                        SurfaceCopy(parent, renderer, oak, SurfaceMeters["OakFloor"]);
                    }
                    else if (child.name == "Ceiling")
                    {
                        SurfaceCopy(parent, renderer, ceiling, SurfaceMeters["Ceiling"]);
                    }
                    else if (child.name.StartsWith("Wall", System.StringComparison.Ordinal) || child.name.StartsWith("FrontWall", System.StringComparison.Ordinal))
                    {
                        SurfaceCopy(parent, renderer, plaster, SurfaceMeters["Plaster"]);
                    }
                }

                foreach (Transform window in room)
                {
                    if (!window.name.Contains("Window"))
                    {
                        continue;
                    }

                    foreach (Transform bar in window)
                    {
                        var renderer = bar.GetComponent<Renderer>();
                        if (renderer != null && bar.name != "Glass")
                        {
                            SurfaceCopy(parent, renderer, trim, 1f).name = window.name + bar.name;
                        }
                    }
                }
            }
        }

        private static void BuildFireplace(Scene scene, Transform parent)
        {
            var brick = LitMaterial("WhiteBrick", 0xFFFFFF, 0.1f, 0f, "WhiteBrick", 1f);
            var tile = LitMaterial("WhiteTile", 0xFFFFFF, 0.78f, 0f, "WhiteTile", 0.8f);
            var fireplace = Require(scene, "House/GreatRoom/Fireplace").transform;
            foreach (var name in new[] { "BaseWest", "BaseEast", "BaseLintel", "Chimney" })
            {
                SurfaceCopy(parent, fireplace.Find(name).GetComponent<Renderer>(), brick, SurfaceMeters["WhiteBrick"]);
            }

            SurfaceCopy(parent, fireplace.Find("Hearth").GetComponent<Renderer>(), tile, SurfaceMeters["WhiteTile"]);
            BuildFireplaceModels(scene, parent, fireplace, tile);
        }
    }
}
