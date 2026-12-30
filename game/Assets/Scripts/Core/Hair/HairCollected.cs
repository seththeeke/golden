using Golden.Core.Ids;

namespace Golden.Core.Hair
{
    /// <summary>Hair was removed from a zone.</summary>
    public sealed record HairCollected(ZoneId ZoneId, double AmountHair, double RemainingFraction);
}
