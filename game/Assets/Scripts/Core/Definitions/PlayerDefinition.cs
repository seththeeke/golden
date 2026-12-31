namespace Golden.Core.Definitions
{
    /// <summary>The player's movement, look and reach values.</summary>
    /// <param name="WalkSpeedMetersPerSecond">Ground speed before modifiers.</param>
    /// <param name="SprintMultiplier">Factor on the effective move speed while sprinting.</param>
    /// <param name="JumpHeightMeters">Apex height of a jump.</param>
    /// <param name="GravityMetersPerSecond2">Downward acceleration.</param>
    /// <param name="GroundAccelerationMetersPerSecond2">Rate the horizontal velocity moves toward its target on the ground.</param>
    /// <param name="AirControl">Fraction of the ground acceleration available in the air, 0 to 1.</param>
    /// <param name="InteractDistanceMeters">Reach for interacting with stations.</param>
    /// <param name="LookSensitivityDegreesPerCount">Degrees turned per mouse count.</param>
    /// <param name="StrideMeters">Distance between footstep sounds.</param>
    /// <param name="CoyoteTimeSeconds">Time after leaving the ground during which a jump still starts.</param>
    /// <param name="KeyLookDegreesPerSecond">Turn rate while an arrow key is held.</param>
    public sealed record PlayerDefinition(
        double WalkSpeedMetersPerSecond,
        double SprintMultiplier,
        double JumpHeightMeters,
        double GravityMetersPerSecond2,
        double GroundAccelerationMetersPerSecond2,
        double AirControl,
        double InteractDistanceMeters,
        double LookSensitivityDegreesPerCount,
        double StrideMeters,
        double CoyoteTimeSeconds,
        double KeyLookDegreesPerSecond);
}
