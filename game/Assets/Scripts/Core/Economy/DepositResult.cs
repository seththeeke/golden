namespace Golden.Core.Economy
{
    /// <summary>The outcome of a deposit.</summary>
    public readonly struct DepositResult
    {
        /// <summary>Creates a result.</summary>
        public DepositResult(DepositOutcome outcome, double hairDeposited, decimal coinsEarned)
        {
            Outcome = outcome;
            HairDeposited = hairDeposited;
            CoinsEarned = coinsEarned;
        }

        /// <summary>What the deposit did.</summary>
        public DepositOutcome Outcome { get; }

        /// <summary>Hair emptied from the container.</summary>
        public double HairDeposited { get; }

        /// <summary>Coins paid.</summary>
        public decimal CoinsEarned { get; }
    }
}
