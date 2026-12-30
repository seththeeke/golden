namespace Golden.Core.Economy
{
    /// <summary>The player's coins and the hair carried to the next deposit.</summary>
    public sealed class WalletState
    {
        internal WalletState(decimal balanceCoins, double carryHair)
        {
            BalanceCoins = balanceCoins;
            CarryHair = carryHair;
        }

        /// <summary>The balance, a multiple of 0.01.</summary>
        public decimal BalanceCoins { get; internal set; }

        /// <summary>Hair worth less than 0.01 coin, kept for the next deposit.</summary>
        public double CarryHair { get; internal set; }
    }
}
