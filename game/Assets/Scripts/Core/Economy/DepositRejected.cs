namespace Golden.Core.Economy
{
    /// <summary>A deposit was refused.</summary>
    public sealed record DepositRejected(DepositOutcome Reason);
}
