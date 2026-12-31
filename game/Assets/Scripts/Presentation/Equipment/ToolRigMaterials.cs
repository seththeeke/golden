using UnityEngine;

namespace Golden.Presentation.Equipment
{
    /// <summary>The materials and layer a rig builds with (docs/specs/16-equipment-tiers.md rule 3.5.2).</summary>
    public sealed class ToolRigMaterials
    {
        /// <summary>Creates the set.</summary>
        public ToolRigMaterials(Material? tool, Material? hair, int layer)
        {
            Tool = tool;
            Hair = hair;
            Layer = layer;
        }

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
