using Golden.Core.Ids;

namespace Golden.Core.Boss
{
    /// <summary>Overall cleanliness first reached a closed gated door's required fraction (docs/specs/27-final-boss.md rule 3.1.3).</summary>
    /// <param name="Door">The door.</param>
    public sealed record DoorGateReached(DoorId Door);
}
