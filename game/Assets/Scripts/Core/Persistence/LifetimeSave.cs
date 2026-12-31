using Newtonsoft.Json;

namespace Golden.Core.Persistence
{
    /// <summary>The saved campaign totals.</summary>
    public sealed class LifetimeSave
    {
        /// <summary>Hair picked up by every tool.</summary>
        [JsonProperty("hairCollected")] public double HairCollected { get; set; }

        /// <summary>Hair emptied into the collection station.</summary>
        [JsonProperty("hairDeposited")] public double HairDeposited { get; set; }

        /// <summary>Coins earned from deposits.</summary>
        [JsonProperty("coinsEarned")] public decimal CoinsEarned { get; set; }

        /// <summary>Coins spent on purchases.</summary>
        [JsonProperty("coinsSpent")] public decimal CoinsSpent { get; set; }

        /// <summary>Number of deposits.</summary>
        [JsonProperty("deposits")] public int Deposits { get; set; }
    }
}
