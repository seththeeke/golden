namespace Golden.Core.Boss
{
    /// <summary>A phase was won (rule 3.4.4).</summary>
    /// <param name="Phase">The phase, 1 to 3.</param>
    public sealed record BossPhaseWon(int Phase);
}
