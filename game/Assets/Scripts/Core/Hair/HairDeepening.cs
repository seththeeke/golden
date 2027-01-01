namespace Golden.Core.Hair
{
    /// <summary>A part of the room whose generated heaps hold more hair (docs/specs/23-house-graybox.md rule 3.21.2): along <c>(DirX, DirZ)</c> a heap's depth is multiplied by 1 before <paramref name="From"/>, easing to <paramref name="Scale"/> at <paramref name="To"/> and past it.</summary>
    /// <param name="DirX">The x part of the unit direction the deeper part lies in.</param>
    /// <param name="DirZ">The z part of the unit direction the deeper part lies in.</param>
    /// <param name="From">Where the deepening starts, in meters along the direction.</param>
    /// <param name="To">Where it is full, in meters along the direction.</param>
    /// <param name="Scale">The depth's multiple where it is full.</param>
    public sealed record HairDeepening(double DirX, double DirZ, double From, double To, double Scale);
}
