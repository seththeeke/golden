using UnityEngine;

namespace Golden.Presentation.Hair
{
    /// <summary>Sizes and easing of the placeholder hair visuals (docs/specs/04-hair-world.md rule 3.8).</summary>
    [CreateAssetMenu(menuName = "Golden/Hair Visual Config")]
    public sealed class HairVisualConfig : ScriptableObject
    {
        [SerializeField] private float pileHeightPerRadius;
        [SerializeField] private int clumpCount;
        [SerializeField] private float easeRate;
        [SerializeField] private float carpetHeight;

        /// <summary>Mound height in meters per meter of zone radius at a full zone.</summary>
        public float PileHeightPerRadius => pileHeightPerRadius;

        /// <summary>Clumps scattered around each pile.</summary>
        public int ClumpCount => clumpCount;

        /// <summary>How fast the displayed fraction follows the actual one, per second.</summary>
        public float EaseRate => easeRate;

        /// <summary>Carpet height in meters at a full zone.</summary>
        public float CarpetHeight => carpetHeight;

        /// <summary>Sets every field; for tests and Editor tooling.</summary>
        internal void Configure(float pileHeightPerRadius, int clumpCount, float easeRate, float carpetHeight)
        {
            this.pileHeightPerRadius = pileHeightPerRadius;
            this.clumpCount = clumpCount;
            this.easeRate = easeRate;
            this.carpetHeight = carpetHeight;
        }
    }
}
