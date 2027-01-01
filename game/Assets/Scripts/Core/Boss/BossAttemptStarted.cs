namespace Golden.Core.Boss
{
    /// <summary>An attempt began (rule 3.4.1).</summary>
    /// <param name="Attempt">The attempt number, counting from 1.</param>
    public sealed record BossAttemptStarted(int Attempt);
}
