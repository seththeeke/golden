using System;
using UnityEngine;

namespace Golden.Runtime.Interaction
{
    /// <summary>Lightens a focused station's renderers through a property block (docs/specs/03-interaction.md rule 8).</summary>
    public sealed class InteractableHighlight : MonoBehaviour
    {
        /// <summary>How far the base color moves toward white while highlighted.</summary>
        private const float BlendTowardWhite = 0.35f;

        private static readonly int BaseColorId = Shader.PropertyToID("_BaseColor");

        [SerializeField] private Renderer[] renderers = Array.Empty<Renderer>();

        private MaterialPropertyBlock? _block;
        private bool _highlighted;

        /// <summary>True while highlighted.</summary>
        public bool IsHighlighted => _highlighted;

        /// <summary>Sets <c>_BaseColor</c> on each renderer to its shared material's base color blended toward white, or clears the property block.</summary>
        public void SetHighlighted(bool highlighted)
        {
            _highlighted = highlighted;
            foreach (var target in renderers)
            {
                if (target == null)
                {
                    continue;
                }

                if (!highlighted)
                {
                    target.SetPropertyBlock(null);
                    continue;
                }

                _block ??= new MaterialPropertyBlock();
                var material = target.sharedMaterial;
                var baseColor = material != null && material.HasProperty(BaseColorId) ? material.GetColor(BaseColorId) : Color.white;
                _block.Clear();
                _block.SetColor(BaseColorId, Color.Lerp(baseColor, Color.white, BlendTowardWhite));
                target.SetPropertyBlock(_block);
            }
        }

        /// <summary>Sets the renderers; for tests and prefab builders.</summary>
        internal void Configure(Renderer[] targets) => renderers = targets;
    }
}
