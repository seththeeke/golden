using Golden.Core.State;

namespace Golden.Core.Persistence
{
    /// <summary>The result of <see cref="SaveLoader.Load"/>.</summary>
    /// <param name="Outcome">What was found.</param>
    /// <param name="State">The state to play.</param>
    public sealed record LoadResult(LoadOutcome Outcome, GameState State);
}
