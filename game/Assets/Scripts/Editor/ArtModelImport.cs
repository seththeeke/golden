using System.IO;
using System.Linq;
using UnityEditor;
using UnityEngine;

namespace Golden.Editor
{
    /// <summary>Import settings and material remaps for the Blender models in <c>Assets/Art/Models/</c> (docs/specs/22-art-pipeline.md section 3.3).</summary>
    public static class ArtModelImport
    {
        public const string ModelsFolder = "Assets/Art/Models";

        /// <summary>Menu Golden/Art/Configure Model Imports: configures every model under <see cref="ModelsFolder"/>.</summary>
        [MenuItem("Golden/Art/Configure Model Imports")]
        public static void ConfigureAll()
        {
            foreach (var guid in AssetDatabase.FindAssets("t:Model", new[] { ModelsFolder }))
            {
                Configure(AssetDatabase.GUIDToAssetPath(guid));
            }
        }

        /// <summary>Applies the model import settings to <paramref name="path"/> and remaps each of its materials by name to <c>Materials/&lt;name&gt;.mat</c> beside it, creating any that is missing from the imported one.</summary>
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

            var folder = Path.Combine(Path.GetDirectoryName(path) ?? ModelsFolder, "Materials").Replace('\\', '/');
            Directory.CreateDirectory(folder);
            var embedded = AssetDatabase.LoadAllAssetsAtPath(path).OfType<Material>().ToArray();
            foreach (var source in embedded)
            {
                var materialPath = $"{folder}/{source.name}.mat";
                var material = AssetDatabase.LoadAssetAtPath<Material>(materialPath);
                if (material == null)
                {
                    material = new Material(source) { name = source.name };
                    AssetDatabase.CreateAsset(material, materialPath);
                }

                importer.AddRemap(new AssetImporter.SourceAssetIdentifier(typeof(Material), source.name), material);
            }

            importer.SaveAndReimport();
        }
    }
}
