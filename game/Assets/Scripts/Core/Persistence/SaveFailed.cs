namespace Golden.Core.Persistence
{
    /// <summary>A save could not be written; play continues and the next trigger retries.</summary>
    /// <param name="Slot">The slot that was being written.</param>
    /// <param name="Detail">Why the write failed.</param>
    public sealed record SaveFailed(string Slot, string Detail);
}
