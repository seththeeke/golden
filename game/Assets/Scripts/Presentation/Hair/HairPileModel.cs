using System;
using UnityEngine;

namespace Golden.Presentation.Hair
{
    /// <summary>One hair pile model and the most hair it shows (docs/specs/22-art-pipeline.md section 4.4).</summary>
    [Serializable]
    public sealed class HairPileModel
    {
        [SerializeField] private float maxHair;
        [SerializeField] private GameObject? model;

        /// <summary>An empty entry; for serialization.</summary>
        public HairPileModel()
        {
        }

        /// <summary>An entry showing <paramref name="model"/> for up to <paramref name="maxHair"/> hair.</summary>
        public HairPileModel(float maxHair, GameObject? model)
        {
            this.maxHair = maxHair;
            this.model = model;
        }

        /// <summary>The most hair this model shows; the last model also shows any amount above it.</summary>
        public float MaxHair => maxHair;

        /// <summary>The model, normalized to a footprint radius of 1 on y = 0.</summary>
        public GameObject? Model => model;
    }
}
