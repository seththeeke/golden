using System;
using System.Collections.Generic;
using UnityEngine;

namespace Golden.Presentation.Hair
{
    /// <summary>The hair pile models and the easing and carpet values of the hair visuals (docs/specs/04-hair-world.md rule 3.8, docs/specs/25-art-pipeline.md section 4.4).</summary>
    [CreateAssetMenu(menuName = "Golden/Hair Visual Config")]
    public sealed class HairVisualConfig : ScriptableObject
    {
        [SerializeField] private HairPileModel[] pileModels = Array.Empty<HairPileModel>();
        [SerializeField] private float easeRate;
        [SerializeField] private float carpetHeight;
        [SerializeField] private Material? shellMaterial;
        [SerializeField] private Material? chunkMaterial;

        /// <summary>The pile models in rising <see cref="HairPileModel.MaxHair"/> order.</summary>
        public IReadOnlyList<HairPileModel> PileModels => pileModels;

        /// <summary>How fast the displayed fraction follows the actual one, per second.</summary>
        public float EaseRate => easeRate;

        /// <summary>Carpet height in meters at a full zone.</summary>
        public float CarpetHeight => carpetHeight;

        /// <summary>The shell fur drawn over each pile's envelope (docs/specs/28-hair-at-scale.md rule 3.2), or null for none.</summary>
        public Material? ShellMaterial => shellMaterial;

        /// <summary>The fur chunks torn from the piles (docs/specs/28-hair-at-scale.md rule 3.4), or null for none.</summary>
        public Material? ChunkMaterial => chunkMaterial;

        /// <summary>Sets the hair field's materials; for tests and Editor tooling.</summary>
        internal void ConfigureField(Material? shell, Material? chunk)
        {
            shellMaterial = shell;
            chunkMaterial = chunk;
        }

        /// <summary>Sets every field; for tests and Editor tooling.</summary>
        internal void Configure(HairPileModel[] pileModels, float easeRate, float carpetHeight)
        {
            this.pileModels = pileModels;
            this.easeRate = easeRate;
            this.carpetHeight = carpetHeight;
        }
    }
}
