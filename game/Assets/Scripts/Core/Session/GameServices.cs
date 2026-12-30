using Golden.Core.Services;

namespace Golden.Core.Session
{
    /// <summary>The services a session uses.</summary>
    /// <param name="Clock">The wall clock.</param>
    /// <param name="Random">The random source.</param>
    /// <param name="Log">The game log.</param>
    public sealed record GameServices(IClock Clock, IRandom Random, IGameLog Log);
}
