using Golden.Core.Services;

namespace Golden.Core.Session
{
    /// <summary>The services a session uses.</summary>
    /// <param name="Clock">The wall clock.</param>
    /// <param name="Random">The random source.</param>
    /// <param name="Log">The game log.</param>
    /// <param name="SaveStorage">Where saves are stored (docs/specs/09-persistence.md rule 3.4).</param>
    public sealed record GameServices(IClock Clock, IRandom Random, IGameLog Log, ISaveStorage SaveStorage);
}
