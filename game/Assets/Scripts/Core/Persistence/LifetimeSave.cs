using Newtonsoft.Json;

namespace Golden.Core.Persistence
{
    /// <summary>The saved campaign totals.</summary>
    public sealed class LifetimeSave
    {
        /// <summary>Level hair picked up by every tool.</summary>
        [JsonProperty("hairCollected")] public double HairCollected { get; set; }

        /// <summary>Hair emptied into the collection station.</summary>
        [JsonProperty("hairDeposited")] public double HairDeposited { get; set; }

        /// <summary>Coins earned from deposits.</summary>
        [JsonProperty("coinsEarned")] public decimal CoinsEarned { get; set; }

        /// <summary>Coins spent on purchases.</summary>
        [JsonProperty("coinsSpent")] public decimal CoinsSpent { get; set; }

        /// <summary>Number of deposits.</summary>
        [JsonProperty("deposits")] public int Deposits { get; set; }

        /// <summary>Boss hair taken from the final battle's piles; null when the document has none, which the validator repairs to 0.</summary>
        [JsonProperty("bossHairCollected")] public double? BossHairCollected { get; set; }

        /// <summary>Coins added by finds picked up.</summary>
        [JsonProperty("coinsFound")] public decimal CoinsFound { get; set; }

        /// <summary>Finds picked up.</summary>
        [JsonProperty("findsCollected")] public int FindsCollected { get; set; }
    }
}
