namespace Golden.Core.Persistence
{
    /// <summary>A save was written.</summary>
    /// <param name="Slot">The slot written.</param>
    /// <param name="Trigger">Why it was written.</param>
    public sealed record GameSaved(string Slot, SaveTrigger Trigger);
}
