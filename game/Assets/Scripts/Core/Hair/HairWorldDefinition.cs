namespace Golden.Core.Hair
{
    /// <summary>The hair world's rules.</summary>
    /// <param name="BlockingThresholdFraction">A zone blocks movement while its remaining fraction is at or above this.</param>
    /// <param name="CleanEpsilonHair">Remaining hair below this after a removal becomes exactly 0.</param>
    public sealed record HairWorldDefinition(double BlockingThresholdFraction, double CleanEpsilonHair);
}
