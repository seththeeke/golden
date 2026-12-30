using UnityEngine;

namespace Golden.Presentation.Hair
{
    /// <summary>The displayed-fraction easing and hide threshold shared by the hair visuals (rules 3.8.1 and 3.8.5).</summary>
    internal static class HairEase
    {
        /// <summary>Below this displayed fraction every renderer of a hair visual is disabled.</summary>
        internal const float HiddenBelow = 0.001f;

        /// <summary>One frame of <c>displayed += (actual - displayed) x min(1, easeRate x dt)</c>.</summary>
        internal static float Step(float displayed, float actual, float easeRate, float deltaSeconds) =>
            displayed + ((actual - displayed) * Mathf.Min(1f, easeRate * deltaSeconds));
    }
}
