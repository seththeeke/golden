using System.Collections.Generic;
using UnityEditor;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace Golden.Editor
{
    /// <summary>The house's furniture, fixtures, doors, art, dog and garden models (docs/specs/26-house-art.md section 4).</summary>
    public static partial class HouseSkins
    {
        private const string ModelsFolder = "Assets/Art/Models";

        /// <summary>The model that draws each furniture prefab (docs/specs/26-house-art.md section 4.3).</summary>
        private static readonly Dictionary<string, string> FurnitureModels = new Dictionary<string, string>
        {
            { "LivingCouch", "LivingSofa" },
            { "EndTable", "EndTable" },
            { "Lamp", "TableLamp" },
            { "SquareCoffeeTable", "CoffeeTable" },
            { "LongTable", "ConsoleTable" },
            { "Stool", "BarStool" },
            { "DiningTable", "DiningTable" },
            { "DiningChair", "DiningChair" },
            { "Bench", "EntryBench" },
            { "Shoe", "Sneaker" },
            { "CoatRack", "CoatRack" },
        };

        internal static string ModelPath(string name) => $"{ModelsFolder}/{name}/{name}.fbx";

        private static void BuildModels(Scene scene, Transform root)
        {
            BuildFurniture(scene, Group(root, "SkinFurniture"));
            var decor = Group(root, "SkinDecor");
            ModelOver(decor, Require(scene, "Decor/FireplaceTools"), "FireplaceTools");
            BuildCarpets(scene, decor);
            BuildFixtures(scene, root);
            BuildDog(scene, Group(root, "SkinCharacters"));
            BuildGarden(scene, Group(root, "SkinExterior"));
        }

        /// <summary>Draws <paramref name="model"/> at <paramref name="piece"/>'s pose in place of every renderer under it.</summary>
        internal static GameObject ModelOver(Transform parent, GameObject piece, string model)
        {
            var skin = SkinAt(parent, piece.name, piece.transform, RenderersUnder(piece));
            AddModel(skin, ModelPath(model), Vector3.zero, Quaternion.identity, Vector3.one);
            return skin;
        }

        private static void BuildFurniture(Scene scene, Transform parent)
        {
            foreach (Transform piece in Require(scene, "Furniture").transform)
            {
                var source = PrefabUtility.GetCorrespondingObjectFromSource(piece.gameObject);
                if (source != null && FurnitureModels.TryGetValue(source.name, out var model))
                {
                    ModelOver(parent, piece.gameObject, model);
                }
            }
        }

        /// <summary>The mantel, the white tile surround on the base's face around the firebox, and the logs (docs/specs/26-house-art.md section 4.4).</summary>
        private static void BuildFireplaceModels(Scene scene, Transform parent, Transform fireplace, Material tile)
        {
            var mantel = fireplace.Find("Mantel").gameObject;
            ModelOver(parent, mantel, "Mantel");

            const float face = 4.8768f;
            const float opening = 0.9906f;
            const float openingTop = 1.0668f;
            const float band = 0.3f;
            const float depth = 0.012f;
            var z = face - (depth / 2f);
            SurfaceBox(parent, "TileSurroundWest", new Vector3(-(opening + (band / 2f)), (openingTop + band) / 2f, z), new Vector3(band, openingTop + band, depth), tile, SurfaceMeters["WhiteTile"]);
            SurfaceBox(parent, "TileSurroundEast", new Vector3(opening + (band / 2f), (openingTop + band) / 2f, z), new Vector3(band, openingTop + band, depth), tile, SurfaceMeters["WhiteTile"]);
            SurfaceBox(parent, "TileSurroundHead", new Vector3(0f, openingTop + (band / 2f), z), new Vector3(2f * opening, band, depth), tile, SurfaceMeters["WhiteTile"]);

            var logs = new GameObject("FireLogs");
            logs.transform.SetParent(parent, false);
            logs.transform.position = new Vector3(0f, 0.02f, 5.05f);
            logs.AddComponent<Golden.Presentation.Skins.ModelSkin>();
            AddModel(logs, ModelPath("FireLogs"), Vector3.zero, Quaternion.identity, Vector3.one);
        }

        /// <summary>A textured box with no graybox under it, its UVs in world meters over <paramref name="meters"/>.</summary>
        internal static Renderer SurfaceBox(Transform parent, string name, Vector3 center, Vector3 size, Material material, float meters)
        {
            var skin = new GameObject(name);
            skin.transform.SetParent(parent, false);
            skin.transform.position = center;
            skin.AddComponent<Golden.Presentation.Skins.ModelSkin>();
            skin.AddComponent<MeshFilter>().sharedMesh = WorldBoxMesh($"{parent.name}_{name}", center, size, meters);
            var renderer = skin.AddComponent<MeshRenderer>();
            renderer.sharedMaterial = material;
            return renderer;
        }

        /// <summary>The two rugs, each its whole design once over its own size (docs/specs/26-house-art.md section 4.5).</summary>
        private static void BuildCarpets(Scene scene, Transform parent)
        {
            foreach (var (piece, surface) in new[] { ("Carpet", "CarpetLiving"), ("DiningRug", "CarpetDining") })
            {
                var rug = Require(scene, "Decor/" + piece);
                var renderer = rug.GetComponentInChildren<Renderer>();
                var bounds = renderer.bounds;
                var material = LitMaterial(surface, 0xFFFFFF, 0.05f, 0f, surface, 0.6f);
                material.SetTextureScale("_BaseMap", new Vector2(1f / bounds.size.x, 1f / bounds.size.z));
                material.SetTextureOffset("_BaseMap", new Vector2(bounds.max.x / bounds.size.x, -bounds.min.z / bounds.size.z));
                EditorUtility.SetDirty(material);
                SurfaceCopy(parent, renderer, material, 1f).name = piece;
            }
        }
    }
}
