namespace Golden.Core.Boss
{
    /// <summary>A phase timer ran out: the attempt is lost (rule 3.4.5).</summary>
    /// <param name="Phase">The phase lost, 1 to 3.</param>
    public sealed record BossAttemptLost(int Phase);
}
