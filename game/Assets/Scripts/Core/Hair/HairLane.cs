namespace Golden.Core.Hair
{
    /// <summary>A walkway the generated heaps keep clear (docs/specs/23-house-graybox.md rule 3.21.2): the segment from (<paramref name="AX"/>, <paramref name="AZ"/>) to (<paramref name="BX"/>, <paramref name="BZ"/>) widened by <paramref name="HalfWidth"/> on each side.</summary>
    /// <param name="AX">The start's x.</param>
    /// <param name="AZ">The start's z.</param>
    /// <param name="BX">The end's x.</param>
    /// <param name="BZ">The end's z.</param>
    /// <param name="HalfWidth">How far the lane reaches either side of the segment, in meters.</param>
    public sealed record HairLane(double AX, double AZ, double BX, double BZ, double HalfWidth);
}
