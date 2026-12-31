using Newtonsoft.Json;

namespace Golden.Core.Persistence
{
    /// <summary>The saved wallet.</summary>
    public sealed class WalletSave
    {
        /// <summary>The coin balance.</summary>
        [JsonProperty("balanceCoins")] public decimal BalanceCoins { get; set; }

        /// <summary>Hair kept for the next deposit.</summary>
        [JsonProperty("carryHair")] public double CarryHair { get; set; }
    }
}
