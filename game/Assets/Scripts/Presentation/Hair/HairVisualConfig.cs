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
        [SerializeField] private ComputeShader? strandCompute;
        [SerializeField] private Material? strandMaterial;
        [SerializeField] private float strandLength = 0.12f;
        [SerializeField] private float pluckGrip = 0.25f;
        [SerializeField] private float heapReferenceDensity = 24f;
        [SerializeField] private float heapDensityExponent = 0.75f;
        [SerializeField] private float maxHeapMeters = 5.6f;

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

        /// <summary>The simulation of the near piles' strands (docs/specs/28-hair-at-scale.md rule 3.3), or null for none.</summary>
        public ComputeShader? StrandCompute => strandCompute;

        /// <summary>The material the strands draw with, or null for none.</summary>
        public Material? StrandMaterial => strandMaterial;

        /// <summary>A strand's mean length in meters.</summary>
        public float StrandLength => strandLength;

        /// <summary>How eaten the heap must be under a strand, at least, before the strand is plucked free; each clump holds on a little harder.</summary>
        public float PluckGrip => pluckGrip;

        /// <summary>The hair per square meter of footprint at which a heap stands at its models' height (docs/specs/28-hair-at-scale.md rule 3.2.2).</summary>
        public float HeapReferenceDensity => heapReferenceDensity;

        /// <summary>How a denser pile stands taller: its height scales by its density over the reference, to this power.</summary>
        public float HeapDensityExponent => heapDensityExponent;

        /// <summary>No heap's peak stands higher than this above its floor, in meters.</summary>
        public float MaxHeapMeters => maxHeapMeters;

        /// <summary>Sets how density raises heaps; for tests and Editor tooling.</summary>
        internal void ConfigureHeaps(float referenceDensity, float densityExponent, float maxMeters)
        {
            heapReferenceDensity = referenceDensity;
            heapDensityExponent = densityExponent;
            maxHeapMeters = maxMeters;
        }

        /// <summary>Sets the strands' simulation and look; for tests and Editor tooling.</summary>
        internal void ConfigureStrands(ComputeShader? compute, Material? material, float length, float grip)
        {
            strandCompute = compute;
            strandMaterial = material;
            strandLength = length;
            pluckGrip = grip;
        }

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
