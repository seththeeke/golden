using UnityEngine;

namespace Golden.Presentation.Equipment
{
    /// <summary>The materials and layer a rig builds with (docs/specs/16-equipment-tiers.md rule 3.5.2).</summary>
    public sealed class ToolRigMaterials
    {
        /// <summary>Creates the set.</summary>
        public ToolRigMaterials(Material? tool, Material? hair, int layer, ToolModelSet? models = null)
        {
            Tool = tool;
            Hair = hair;
            Layer = layer;
            _models = models;
        }

        private readonly ToolModelSet? _models;

        /// <summary>The Blender model of <paramref name="kind"/>, or null when the view has none (docs/specs/27-tool-art.md rule 3.1.2).</summary>
        public GameObject? Model(ToolModelKind kind) => _models != null && _models.TryGet(kind, out var model) ? model : null;

        /// <summary>The effect material template of <paramref name="kind"/>, or null when the view has none (docs/specs/27-tool-art.md section 4.1).</summary>
        public Material? Fx(FxKind kind) => _models != null ? _models.Fx(kind) : null;

        /// <summary>The view's tool material, the base of every tinted copy.</summary>
        public Material? Tool { get; }

        /// <summary>The hair material for hair particles.</summary>
        public Material? Hair { get; }

        /// <summary>The layer every part goes on.</summary>
        public int Layer { get; }

        /// <summary>A runtime copy of the tool material with the given look; the caller destroys it. Falls back to the default URP Lit shader with no tool material.</summary>
        public Material Tinted(Color color, float metallic, float smoothness, Color? emission = null)
        {
            var material = Tool != null ? new Material(Tool) : new Material(Shader.Find("Universal Render Pipeline/Lit"));
            material.SetColor("_BaseColor", color);
            material.SetFloat("_Metallic", metallic);
            material.SetFloat("_Smoothness", smoothness);
            if (emission != null)
            {
                material.EnableKeyword("_EMISSION");
                material.SetColor("_EmissionColor", emission.Value);
            }

            return material;
        }
    }
}
