using System.IO;
using System.Linq;
using UnityEditor;
using UnityEngine;

namespace Golden.Editor
{
    /// <summary>Import settings and material remaps for the Blender models in <c>Assets/Art/Models/</c> (docs/specs/25-art-pipeline.md section 3.3).</summary>
    public static class ArtModelImport
    {
        public const string ModelsFolder = "Assets/Art/Models";
        public const string TexturesFolder = "Assets/Art/Textures";
        public const float TuftAlphaCutoff = 0.4f;

        /// <summary>The room kit models share one set of materials (docs/specs/26-house-art.md section 4.12).</summary>
        public const string RoomKitsFolder = "Assets/Art/Models/Rooms";
        public const string RoomKitMaterialsFolder = "Assets/Art/Materials/House/Kit";

        /// <summary>Menu Golden/Art/Configure Model Imports: configures every model under <see cref="ModelsFolder"/>.</summary>
        [MenuItem("Golden/Art/Configure Model Imports")]
        public static void ConfigureAll()
        {
            foreach (var guid in AssetDatabase.FindAssets("t:Texture2D", new[] { TexturesFolder }))
            {
                ConfigureTexture(AssetDatabase.GUIDToAssetPath(guid));
            }

            foreach (var guid in AssetDatabase.FindAssets("t:Model", new[] { ModelsFolder, "Assets/Art/Characters" }))
            {
                Configure(AssetDatabase.GUIDToAssetPath(guid));
            }
        }

        /// <summary>Applies the alpha-cut card settings to the texture at <paramref name="path"/>: alpha is transparency, clamped, and mipmaps keep the coverage of <see cref="TuftAlphaCutoff"/> so cards do not thin out with distance.</summary>
        public static void ConfigureTexture(string path)
        {
            var importer = (TextureImporter)AssetImporter.GetAtPath(path);
            importer.textureType = TextureImporterType.Default;
            importer.sRGBTexture = true;
            importer.alphaSource = TextureImporterAlphaSource.FromInput;
            importer.alphaIsTransparency = true;
            importer.wrapMode = TextureWrapMode.Clamp;
            importer.mipmapEnabled = true;
            // The wisp card thins out with distance instead of filling in solid: the shell fur carries the pile's body (docs/specs/28-hair-at-scale.md rule 3.2).
            importer.mipMapsPreserveCoverage = !path.EndsWith("HairWispCard.png", System.StringComparison.Ordinal);
            importer.alphaTestReferenceValue = TuftAlphaCutoff;
            importer.maxTextureSize = 1024;
            importer.SaveAndReimport();
        }

        /// <summary>Applies the model import settings to <paramref name="path"/> and remaps each material the file holds by name to <c>Materials/&lt;name&gt;.mat</c> beside it, creating any that is missing and removing remaps for materials the file no longer holds.</summary>
        public static void Configure(string path)
        {
            var importer = (ModelImporter)AssetImporter.GetAtPath(path);
            importer.globalScale = 1f;
            importer.useFileScale = true;
            importer.bakeAxisConversion = false;
            importer.importCameras = false;
            importer.importLights = false;
            importer.importVisibility = false;
            importer.importAnimation = false;
            importer.animationType = ModelImporterAnimationType.Generic;
            importer.avatarSetup = ModelImporterAvatarSetup.NoAvatar;
            importer.importBlendShapes = true;
            importer.importBlendShapeNormals = ModelImporterNormals.Calculate;
            importer.importNormals = ModelImporterNormals.Import;
            importer.importTangents = ModelImporterTangents.CalculateMikk;
            importer.meshCompression = ModelImporterMeshCompression.Off;
            importer.isReadable = false;
            importer.addCollider = false;
            importer.materialImportMode = ModelImporterMaterialImportMode.ImportStandard;
            importer.SaveAndReimport();

            var folder = path.StartsWith(RoomKitsFolder + "/", System.StringComparison.Ordinal)
                ? RoomKitMaterialsFolder
                : Path.Combine(Path.GetDirectoryName(path) ?? ModelsFolder, "Materials").Replace('\\', '/');
            Directory.CreateDirectory(folder);
            var model = AssetDatabase.LoadAssetAtPath<GameObject>(path);
            var names = model.GetComponentsInChildren<Renderer>(true)
                .SelectMany(r => r.sharedMaterials)
                .Where(m => m != null)
                .Select(m => m.name)
                .Distinct()
                .ToArray();
            foreach (var stale in importer.GetExternalObjectMap().Keys.Where(k => k.type == typeof(Material) && !names.Contains(k.name)).ToArray())
            {
                importer.RemoveRemap(stale);
            }

            var embedded = AssetDatabase.LoadAllAssetsAtPath(path).OfType<Material>().ToArray();
            foreach (var name in names)
            {
                var materialPath = $"{folder}/{name}.mat";
                var material = AssetDatabase.LoadAssetAtPath<Material>(materialPath);
                if (material == null)
                {
                    var source = embedded.FirstOrDefault(m => m.name == name);
                    material = source != null ? new Material(source) : new Material(Shader.Find("Universal Render Pipeline/Lit"));
                    material.name = name;
                    if (source != null && material.HasProperty("_BaseColor"))
                    {
                        var linear = material.GetColor("_BaseColor");
                        material.SetColor("_BaseColor", new Color(linear.r, linear.g, linear.b, linear.a).gamma);
                    }
                    AssetDatabase.CreateAsset(material, materialPath);
                }

                importer.AddRemap(new AssetImporter.SourceAssetIdentifier(typeof(Material), name), material);
            }

            importer.SaveAndReimport();
        }
    }
}
