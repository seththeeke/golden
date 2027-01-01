using Newtonsoft.Json;

namespace Golden.Core.Persistence
{
    /// <summary>The saved part of the final battle (docs/specs/27-final-boss.md rule 3.10).</summary>
    public sealed class BossSave
    {
        /// <summary>The number of attempts begun; null when the document has none, which the validator repairs to 0.</summary>
        [JsonProperty("attempts")] public int? Attempts { get; set; }

        /// <summary>True once Goldie conceded.</summary>
        [JsonProperty("campaignComplete")] public bool CampaignComplete { get; set; }
    }
}
