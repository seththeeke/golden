using Golden.Core.Definitions;
using UnityEngine;

namespace Golden.Config
{
    /// <summary>The player's movement, look and reach values (docs/specs/01-architecture-and-data-model.md section 5).</summary>
    [CreateAssetMenu(menuName = "Golden/Player Config")]
    public sealed class PlayerConfig : ScriptableObject
    {
        [SerializeField] private float walkSpeed;
        [SerializeField] private float sprintMultiplier;
        [SerializeField] private float jumpHeight;
        [SerializeField] private float gravity;
        [SerializeField] private float groundAcceleration;
        [SerializeField] private float airControl;
        [SerializeField] private float interactDistance;
        [SerializeField] private float lookSensitivity;
        [SerializeField] private float strideMeters;
        [SerializeField] private float coyoteTime;
        [SerializeField] private float keyLookDegreesPerSecond;

        /// <summary>The values as a definition.</summary>
        public PlayerDefinition ToDefinition() => new PlayerDefinition(
            WalkSpeedMetersPerSecond: Exact(walkSpeed),
            SprintMultiplier: Exact(sprintMultiplier),
            JumpHeightMeters: Exact(jumpHeight),
            GravityMetersPerSecond2: Exact(gravity),
            GroundAccelerationMetersPerSecond2: Exact(groundAcceleration),
            AirControl: Exact(airControl),
            InteractDistanceMeters: Exact(interactDistance),
            LookSensitivityDegreesPerCount: Exact(lookSensitivity),
            StrideMeters: Exact(strideMeters),
            CoyoteTimeSeconds: Exact(coyoteTime),
            KeyLookDegreesPerSecond: Exact(keyLookDegreesPerSecond));

        /// <summary>The float as the double it was typed as (7 significant digits), so 1.6f becomes 1.6, not 1.60000002.</summary>
        private static double Exact(float value) => (double)(decimal)value;

        /// <summary>Sets every field from <paramref name="values"/>; for tests and asset builders.</summary>
        internal void Configure(PlayerDefinition values)
        {
            walkSpeed = (float)values.WalkSpeedMetersPerSecond;
            sprintMultiplier = (float)values.SprintMultiplier;
            jumpHeight = (float)values.JumpHeightMeters;
            gravity = (float)values.GravityMetersPerSecond2;
            groundAcceleration = (float)values.GroundAccelerationMetersPerSecond2;
            airControl = (float)values.AirControl;
            interactDistance = (float)values.InteractDistanceMeters;
            lookSensitivity = (float)values.LookSensitivityDegreesPerCount;
            strideMeters = (float)values.StrideMeters;
            coyoteTime = (float)values.CoyoteTimeSeconds;
            keyLookDegreesPerSecond = (float)values.KeyLookDegreesPerSecond;
        }
    }
}
