namespace Golden.Core.Hair
{
    /// <summary>A zone's changing state.</summary>
    public sealed class ZoneState
    {
        internal ZoneState(double remainingHair)
        {
            RemainingHair = remainingHair;
        }

        /// <summary>Hair left in the zone, within 0 and its initial amount.</summary>
        public double RemainingHair { get; internal set; }
    }
}
