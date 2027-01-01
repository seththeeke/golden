namespace Golden.Core.Boss
{
    /// <summary>The lengths of the steps with no timer (docs/specs/27-final-boss.md rule 3.4.2).</summary>
    /// <param name="StrollSeconds">Goldie walks in from the dog flap.</param>
    /// <param name="LookSeconds">She stops and faces the player.</param>
    /// <param name="BarkSeconds">She barks.</param>
    /// <param name="GrowSeconds">The step between Phase 1 and Phase 2.</param>
    /// <param name="RageSeconds">The step between Phase 2 and Phase 3.</param>
    public sealed record BossIntroDefinition(double StrollSeconds, double LookSeconds, double BarkSeconds, double GrowSeconds, double RageSeconds);
}
