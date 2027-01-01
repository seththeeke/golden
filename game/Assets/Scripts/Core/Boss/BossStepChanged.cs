namespace Golden.Core.Boss
{
    /// <summary>The encounter entered a step.</summary>
    /// <param name="Step">The new step.</param>
    public sealed record BossStepChanged(BossStep Step);
}
