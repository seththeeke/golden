using System.Linq;
using Golden.Presentation.Boss;
using Golden.Presentation.Hair;
using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering;

namespace Golden.Editor
{
    /// <summary>
    /// Puts the Blender Goldie of art-source/goldenretriever/goldie.py under the arena's <see cref="GoldieView"/> (docs/specs/31-goldie-art.md
    /// section 3.3): her materials from the house dog's coat, shell fur grown on every coat part, her bandana, the small bed she sleeps in,
    /// the hair she sheds and her effects' materials.
    /// </summary>
    internal static class GoldieSkin
    {
        public const string ModelPath = "Assets/Art/Characters/Goldie/Goldie.fbx";
        public const int FurLayers = 8;
        private const string MaterialsFolder = "Assets/Art/Characters/Goldie/Materials";
        private const string HouseDogMaterials = "Assets/Art/Characters/GoldenRetriever/Materials";

        /// <summary>Dresses <paramref name="view"/>; leaves the dog of boxes when the model has not been built.</summary>
        internal static void Apply(GoldieView view, HairVisualConfig? hair)
        {
            var asset = AssetDatabase.LoadAssetAtPath<GameObject>(ModelPath);
            if (asset == null)
            {
                return;
            }

            var dog = Dress(view.transform)!;
            ConfigureSleepBedAndFx(view, dog, hair);
        }

        /// <summary>The Blender Goldie under <paramref name="parent"/>, her materials set and her coat grown with shell fur, or null when the model has not been built.</summary>
        internal static GameObject? Dress(Transform parent)
        {
            var asset = AssetDatabase.LoadAssetAtPath<GameObject>(ModelPath);
            if (asset == null)
            {
                return null;
            }

            ConfigureMaterials();
            var dog = (GameObject)PrefabUtility.InstantiatePrefab(asset, parent);
            dog.name = "GoldieModel";
            var fur = FurStack.Layers(MaterialsFolder, "GoldieFur", FurLayers, m =>
            {
                m.SetColor("_RootColor", PlaygroundBuilder.Hex(0x9C6426));
                m.SetColor("_TipColor", PlaygroundBuilder.Hex(0xF6CF86));
                m.SetColor("_ShadeColor", PlaygroundBuilder.Hex(0xA8692C));
                m.SetColor("_TranslucencyColor", PlaygroundBuilder.Hex(0xFFD98F));
                m.SetFloat("_ShellHeight", 0.016f);
                m.SetFloat("_Density", 420f);
                m.SetFloat("_Droop", 0.006f);
                m.SetFloat("_Curl", 0.5f);
                m.SetFloat("_WindStrength", 0.003f);
                m.SetFloat("_UseVertexOcclusion", 1f);
                m.SetFloat("_UseVertexMask", 1f);
            });
            foreach (var renderer in dog.GetComponentsInChildren<Renderer>(true))
            {
                renderer.shadowCastingMode = ShadowCastingMode.On;
                var last = renderer.sharedMaterials.LastOrDefault();
                if (last != null && last.name == "DogCoat" && !renderer.name.Contains("Lid"))
                {
                    FurStack.Append(renderer, fur);
                }
            }

            return dog;
        }

        private static void ConfigureSleepBedAndFx(GoldieView view, GameObject dog, HairVisualConfig? hair)
        {
            // Her bed for the last shot: the arena's dog bed at her size.
            var bedAsset = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Art/Models/DogBed/DogBed.fbx");
            var bed = bedAsset == null ? null : (GameObject)PrefabUtility.InstantiatePrefab(bedAsset, view.transform);
            Renderer[] bedRenderers = System.Array.Empty<Renderer>();
            if (bed != null)
            {
                bed.name = "SleepBed";
                bed.transform.localPosition = Vector3.zero;
                bed.transform.localScale = Vector3.one * 0.2f;
                bedRenderers = bed.GetComponentsInChildren<Renderer>(true);
                foreach (var renderer in bedRenderers)
                {
                    if (renderer.name == "Bolster")
                    {
                        FurStack.Append(renderer, BossArenaSkins.FleeceLayers());
                    }
                }
            }

            view.ConfigureModel(dog.transform, bedRenderers, hair,
                AssetDatabase.LoadAssetAtPath<Material>("Assets/Art/Materials/Fx/FxDot.mat"),
                AssetDatabase.LoadAssetAtPath<Material>("Assets/Art/Materials/Fx/FxRing.mat"),
                AssetDatabase.LoadAssetAtPath<Material>("Assets/Art/Materials/Fx/FxSparkle.mat"));
        }

        /// <summary>The hairballs' fur: long shaggy layers on the ball, independent of vertex colors (docs/specs/31-goldie-art.md rule 3.4.2).</summary>
        internal static Material[] HairballFur() => FurStack.Layers(MaterialsFolder, "HairballFur", 6, m =>
        {
            m.SetColor("_RootColor", PlaygroundBuilder.Hex(0x8F5A22));
            m.SetColor("_TipColor", PlaygroundBuilder.Hex(0xF3CB7E));
            m.SetColor("_ShadeColor", PlaygroundBuilder.Hex(0x9A5A26));
            m.SetColor("_TranslucencyColor", PlaygroundBuilder.Hex(0xFFD58A));
            m.SetFloat("_ShellHeight", 0.12f);
            m.SetFloat("_Density", 45f);
            m.SetFloat("_Droop", 0.02f);
            m.SetFloat("_Curl", 1.2f);
            m.SetFloat("_WindStrength", 0.01f);
            m.SetFloat("_UseVertexOcclusion", 0f);
            m.SetFloat("_UseVertexMask", 0f);
        });

        /// <summary>The coat and feathers as the house dog's, her eyes glossy, her bandana printed.</summary>
        private static void ConfigureMaterials()
        {
            foreach (var guid in AssetDatabase.FindAssets("t:Material", new[] { MaterialsFolder }))
            {
                var path = AssetDatabase.GUIDToAssetPath(guid);
                var material = AssetDatabase.LoadAssetAtPath<Material>(path);
                var houseDog = AssetDatabase.LoadAssetAtPath<Material>($"{HouseDogMaterials}/{material.name}.mat");
                if (material.name.StartsWith("GoldieFur", System.StringComparison.Ordinal))
                {
                    continue;
                }

                if (houseDog != null)
                {
                    material.shader = houseDog.shader;
                    material.CopyPropertiesFromMaterial(houseDog);
                    if (material.name == "DogCoat")
                    {
                        material.SetColor("_BaseColor", PlaygroundBuilder.Hex(0xD9A049));
                    }
                }

                switch (material.name)
                {
                    case "GoldieEyeWhite":
                    case "GoldieIris":
                        material.SetFloat("_Smoothness", 0.85f);
                        break;
                    case "GoldieBrow":
                        material.SetFloat("_Smoothness", 0.05f);
                        break;
                    case "GoldieBandana":
                        material.SetTexture("_BaseMap", AssetDatabase.LoadAssetAtPath<Texture2D>("Assets/Art/Textures/Goldie/Bandana_Albedo.png"));
                        material.SetFloat("_Smoothness", 0.1f);
                        material.SetFloat("_Cull", 0f);
                        break;
                }

                EditorUtility.SetDirty(material);
            }
        }
    }
}
