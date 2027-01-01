using System.Collections.Generic;
using System.IO;
using Golden.Presentation.Equipment;
using UnityEditor;
using UnityEngine;

namespace Golden.Editor
{
    /// <summary>Writes <c>Assets/Art/Models/Tools/ToolModels.asset</c> from the tool models Blender has built (docs/specs/27-tool-art.md rule 3.1.1).</summary>
    [Unity.Scripting.LifecycleManagement.NoAutoStaticsCleanup]
    public static class ToolModelAssets
    {
        public const string Folder = "Assets/Art/Models/Tools";
        public const string AssetPath = Folder + "/ToolModels.asset";

        /// <summary>Each tool kind and the model that draws it, <c>Tools/&lt;Model&gt;/&lt;Model&gt;.fbx</c>.</summary>
        public static readonly (ToolModelKind Kind, string Model)[] Models =
        {
            (ToolModelKind.LINT_ROLLER, "LintRoller"),
            (ToolModelKind.MJOLNIR, "Mjolnir"),
            (ToolModelKind.BROOM, "Broom"),
            (ToolModelKind.HAND_VACUUM, "HandVacuum"),
            (ToolModelKind.SHOP_VACUUM, "ShopVacuum"),
            (ToolModelKind.EXPERIMENT_G1, "ExperimentG1"),
            (ToolModelKind.FURIMINATOR, "Furiminator"),
            (ToolModelKind.PARTICLE_OBLITERATOR, "ParticleObliterator"),
            (ToolModelKind.POCKET_BLACK_HOLES, "BlackHoleGauntlet"),
        };

        public static string ModelPath(string model) => $"{Folder}/{model}/{model}.fbx";

        public const string FxFolder = "Assets/Art/Materials/Fx";

        /// <summary>An effect material template (docs/specs/27-tool-art.md section 4.1), created when missing; the rigs tint runtime copies.</summary>
        private static Material Fx(string name, string shader, float shape)
        {
            Directory.CreateDirectory(FxFolder);
            var path = $"{FxFolder}/{name}.mat";
            var material = AssetDatabase.LoadAssetAtPath<Material>(path);
            if (material == null)
            {
                material = new Material(Shader.Find(shader));
                AssetDatabase.CreateAsset(material, path);
            }

            material.shader = Shader.Find(shader);
            if (material.HasProperty("_Shape"))
            {
                material.SetFloat("_Shape", shape);
            }

            EditorUtility.SetDirty(material);
            return material;
        }

        /// <summary>Menu Golden/Art/Write Tool Models: configures each built tool model's import and writes the set.</summary>
        [MenuItem("Golden/Art/Write Tool Models")]
        public static ToolModelSet Write()
        {
            Directory.CreateDirectory(Folder);
            var found = new List<(ToolModelKind, GameObject)>();
            foreach (var (kind, model) in Models)
            {
                var path = ModelPath(model);
                if (!(AssetImporter.GetAtPath(path) is ModelImporter importer))
                {
                    continue;
                }

                if (importer.GetExternalObjectMap().Count == 0)
                {
                    ArtModelImport.Configure(path);
                }

                found.Add((kind, AssetDatabase.LoadAssetAtPath<GameObject>(path)));
            }

            var set = AssetDatabase.LoadAssetAtPath<ToolModelSet>(AssetPath);
            if (set == null)
            {
                set = ScriptableObject.CreateInstance<ToolModelSet>();
                AssetDatabase.CreateAsset(set, AssetPath);
            }

            set.Configure(found);
            set.ConfigureFx(Fx("FxDot", "Golden/FxGlow", 0f), Fx("FxRing", "Golden/FxGlow", 1f), Fx("FxSparkle", "Golden/FxGlow", 2f), Fx("FxStreak", "Golden/FxGlow", 3f), Fx("FxVortex", "Golden/VortexSwirl", 0f));
            EditorUtility.SetDirty(set);
            AssetDatabase.SaveAssets();
            return set;
        }
    }
}
