namespace Golden.Core.Shell
{
    /// <summary>The player touched the ground after being airborne (docs/specs/12-audio-feedback.md rule 3.3.2).</summary>
    /// <param name="FallMeters">The airborne peak height minus the landing height.</param>
    public sealed record PlayerLanded(double FallMeters);
}
