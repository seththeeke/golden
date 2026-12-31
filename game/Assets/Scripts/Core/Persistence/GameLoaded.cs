namespace Golden.Core.Persistence
{
    /// <summary>The session's state came from <see cref="SaveLoader.Load"/>.</summary>
    /// <param name="Slot">The slot read.</param>
    /// <param name="Outcome">What was found.</param>
    public sealed record GameLoaded(string Slot, LoadOutcome Outcome);
}
