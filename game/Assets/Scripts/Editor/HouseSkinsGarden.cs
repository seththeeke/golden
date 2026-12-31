using System.Linq;
using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.SceneManagement;

namespace Golden.Editor
{
    /// <summary>The golden retriever, the lawn, the front walk, grass and bushes (docs/specs/26-house-art.md sections 4.10 and 4.11).</summary>
    public static partial class HouseSkins
    {
        public const string CharactersFolder = "Assets/Art/Characters";
        private const string DogModel = "Assets/Art/Characters/GoldenRetriever/GoldenRetriever.fbx";

        /// <summary>Grass patch centers: the front yard clear of the walk and the entry, and the yard outside the north windows.</summary>
        private static readonly float[] FrontX = { -12.3f, -8.3f, -4.3f, 4.3f, 8.3f, 12.3f };
        private static readonly float[] FrontZ = { -11.6f, -15.6f, -19.6f, -23.6f };
        private static readonly float[] NorthX = { -10f, -6f, -2f, 2f, 6f, 10f };
        private static readonly float[] NorthZ = { 7.8f, 11.8f };
        private static readonly float[] NorthBushX = { -9.4f, -7.0f, -4.6f, 4.6f, 7.0f, 9.4f };

        /// <summary>A bush's width scale: its leaves reach about 0.95 of its model width from its center, so 0.7 keeps a shrub 0.76 m from a wall clear of it.</summary>
        private const float BushWidthScale = 0.7f;

        private static void BuildDog(Scene scene, Transform parent)
        {
            var dog = Require(scene, "Decor/Dog");
            var skin = SkinAt(parent, "GoldenRetriever", dog.transform, RenderersUnder(dog));
            var model = AddModel(skin, DogModel, Vector3.zero, Quaternion.identity, Vector3.one * HouseHanging.DogScale);
            model.AddComponent<Golden.Presentation.Characters.DogIdle>().Configure(model.transform.Find("Tail"), model.transform.Find("Jaw"));
            var folder = $"{CharactersFolder}/GoldenRetriever/Materials";
            Fur($"{folder}/DogCoat.mat", 0xDDB06A, null, 0.3f, 0xFFE2A8, 0xA8774A);
            Fur($"{folder}/DogFeather.mat", 0xEDC487, "HairTuftCard", 0.9f, 0xFFE2A8, 0xA8774A);
        }

        /// <summary>Puts a model material on <c>Golden/CartoonFur</c> with the given colors, tuft texture and glow.</summary>
        private static void Fur(string path, int rgb, string? tuft, float translucency, int glow, int shade)
        {
            var material = AssetDatabase.LoadAssetAtPath<Material>(path);
            if (material == null)
            {
                return;
            }

            material.shader = Shader.Find("Golden/CartoonFur");
            Texture2D? map = null;
            if (tuft != null)
            {
                map = AssetDatabase.LoadAssetAtPath<Texture2D>($"Assets/Art/Textures/{tuft}.png");
                if (map == null)
                {
                    map = Texture(tuft);
                }
            }

            material.SetTexture("_BaseMap", map);
            material.SetColor("_BaseColor", PlaygroundBuilder.Hex(rgb));
            material.SetColor("_ShadeColor", PlaygroundBuilder.Hex(shade));
            material.SetColor("_TranslucencyColor", PlaygroundBuilder.Hex(glow));
            material.SetFloat("_Translucency", translucency);
            material.SetFloat("_TranslucencyPower", 6f);
            material.SetFloat("_Cutoff", ArtModelImport.TuftAlphaCutoff);
            material.enableInstancing = true;
            EditorUtility.SetDirty(material);
        }

        /// <summary>A plant stands at least this far outside every indoor room, so its leaves stay out of the walls.</summary>
        private const float PlantMargin = 1.0f;

        private static void BuildGarden(Scene scene, Transform parent)
        {
            var lawn = LitMaterial("Lawn", 0xFFFFFF, 0.05f, 0f, "Lawn", 0.5f);
            var concrete = LitMaterial("Concrete", 0xFFFFFF, 0.2f, 0f, "Concrete", 0.5f);
            foreach (var piece in Require(scene, "Exterior/Ground").GetComponentsInChildren<Renderer>())
            {
                SurfaceCopy(parent, piece, lawn, SurfaceMeters["Lawn"]).name = piece.name;
            }

            SurfaceCopy(parent, Require(scene, "Exterior/FrontWalk").GetComponentInChildren<Renderer>(), concrete, 2.4f).name = "FrontWalk";

            var exterior = Require(scene, "Exterior").transform;
            var index = 0;
            foreach (Transform piece in exterior)
            {
                if (!piece.name.StartsWith("Shrub", System.StringComparison.Ordinal))
                {
                    continue;
                }

                var renderers = RenderersUnder(piece.gameObject);
                var bounds = renderers[0].bounds;
                foreach (var r in renderers.Skip(1))
                {
                    bounds.Encapsulate(r.bounds);
                }

                var skin = SkinAt(parent, piece.name, piece, renderers);
                skin.transform.position = new Vector3(bounds.center.x, 0f, bounds.center.z);
                var size = Mathf.Max(bounds.size.y, 0.9f);
                AddModel(skin, ModelPath("Bush" + "ABC"[index % 3]), Vector3.zero, Quaternion.Euler(0f, index * 47f, 0f), new Vector3(BushWidthScale, size * 0.95f, BushWidthScale));
                index++;
            }

            // Rule 3.23: the rooms behind the house cover ground the first back-lawn planting used; no plant grows indoors.
            foreach (var x in NorthBushX.Where(x => !HouseRooms.Indoors(x, 7.2f, PlantMargin)))
            {
                var skin = new GameObject($"ShrubNorth{index}");
                skin.transform.SetParent(parent, false);
                skin.transform.position = new Vector3(x, 0f, 7.2f);
                skin.AddComponent<Golden.Presentation.Skins.ModelSkin>();
                AddModel(skin, ModelPath("Bush" + "ABC"[index % 3]), Vector3.zero, Quaternion.Euler(0f, index * 61f, 0f), new Vector3(1.0f, 1.15f, 1.0f));
                index++;
            }

            var grass = Group(parent, "SkinGrass");
            var patch = 0;
            foreach (var (xs, zs) in new[] { (FrontX, FrontZ), (NorthX, NorthZ) })
            {
                foreach (var z in zs)
                {
                    foreach (var x in xs)
                    {
                        if (HouseRooms.Indoors(x, z, PlantMargin))
                        {
                            continue;
                        }

                        var skin = new GameObject($"GrassPatch{patch:00}");
                        skin.transform.SetParent(grass, false);
                        skin.transform.position = new Vector3(x, -0.02f, z);
                        skin.AddComponent<Golden.Presentation.Skins.ModelSkin>();
                        var model = AddModel(skin, ModelPath("GrassPatch" + "ABCD"[patch % 4]), Vector3.zero, Quaternion.Euler(0f, 90f * (patch % 4), 0f), Vector3.one);
                        foreach (var r in model.GetComponentsInChildren<Renderer>())
                        {
                            r.shadowCastingMode = ShadowCastingMode.Off;
                        }

                        patch++;
                    }
                }
            }

            foreach (var letter in "ABCD")
            {
                Fur($"{ModelsFolder}/GrassPatch{letter}/Materials/GrassBlades.mat", 0x7FA651, "GrassCard_Albedo", 1.1f, 0xCFE38A, 0x3C5A2A);
            }

            foreach (var letter in "ABC")
            {
                Fur($"{ModelsFolder}/Bush{letter}/Materials/BushBody.mat", 0x2F4A26, null, 0.2f, 0xB6D877, 0x1E3318);
                Fur($"{ModelsFolder}/Bush{letter}/Materials/BushLeaves.mat", 0x5E8E45, "LeafCard_Albedo", 1.0f, 0xB6D877, 0x2A4222);
            }
        }
    }
}
