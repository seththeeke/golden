namespace Golden.Core.State
{
    /// <summary>Totals over the whole campaign. Only systems in Golden.Core change them.</summary>
    public sealed class LifetimeStats
    {
        /// <summary>Hair picked up by every tool.</summary>
        public double HairCollected { get; internal set; }

        /// <summary>Hair emptied into the collection station.</summary>
        public double HairDeposited { get; internal set; }

        /// <summary>Coins earned from deposits.</summary>
        public decimal CoinsEarned { get; internal set; }

        /// <summary>Coins spent on purchases.</summary>
        public decimal CoinsSpent { get; internal set; }

        /// <summary>Number of deposits.</summary>
        public int Deposits { get; internal set; }
    }
}
