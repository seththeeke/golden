namespace Golden.Core.State
{
    /// <summary>Totals over the whole campaign. Only systems in Golden.Core change them.</summary>
    public sealed class LifetimeStats
    {
        /// <summary>Level hair picked up by every tool.</summary>
        public double HairCollected { get; internal set; }

        /// <summary>Boss hair taken from the final battle's piles (docs/specs/27-final-boss.md rule 3.3.4).</summary>
        public double BossHairCollected { get; internal set; }

        /// <summary>Hair emptied into the collection station.</summary>
        public double HairDeposited { get; internal set; }

        /// <summary>Coins earned from deposits.</summary>
        public decimal CoinsEarned { get; internal set; }

        /// <summary>Coins spent on purchases.</summary>
        public decimal CoinsSpent { get; internal set; }

        /// <summary>Number of deposits.</summary>
        public int Deposits { get; internal set; }

        /// <summary>Coins added by finds picked up (docs/specs/32-hair-finds.md rule 3.3.4).</summary>
        public decimal CoinsFound { get; internal set; }

        /// <summary>Finds picked up.</summary>
        public int FindsCollected { get; internal set; }
    }
}
