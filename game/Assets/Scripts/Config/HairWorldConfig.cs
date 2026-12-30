using Golden.Core.Hair;
using UnityEngine;

namespace Golden.Config
{
    /// <summary>The hair world's rules (docs/specs/04-hair-world.md section 5).</summary>
    [CreateAssetMenu(menuName = "Golden/Hair World Config")]
    public sealed class HairWorldConfig : ScriptableObject
    {
        [SerializeField] private float blockingThresholdFraction;
        [SerializeField] private float cleanEpsilonHair;

        /// <summary>The values as a definition.</summary>
        public HairWorldDefinition ToDefinition() => new HairWorldDefinition(Exact.Of(blockingThresholdFraction), Exact.Of(cleanEpsilonHair));

        /// <summary>Sets every field; for tests and asset builders.</summary>
        internal void Configure(float blockingThreshold, float cleanEpsilon)
        {
            blockingThresholdFraction = blockingThreshold;
            cleanEpsilonHair = cleanEpsilon;
        }
    }
}
