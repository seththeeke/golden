using System.Collections.Generic;
using Newtonsoft.Json;

namespace Golden.Core.Persistence
{
    /// <summary>The saved finds of a game (docs/specs/32-hair-finds.md rule 3.3.5).</summary>
    public sealed class FindsSave
    {
        /// <summary>Level hair collected toward the next roll.</summary>
        [JsonProperty("progressHair")] public double ProgressHair { get; set; }

        /// <summary>Level hair collected toward the first coin.</summary>
        [JsonProperty("firstCoinProgressHair")] public double FirstCoinProgressHair { get; set; }

        /// <summary>True once the first coin has popped out.</summary>
        [JsonProperty("firstCoinGiven")] public bool FirstCoinGiven { get; set; }

        /// <summary>The id the next find takes.</summary>
        [JsonProperty("nextId")] public int NextId { get; set; } = 1;

        /// <summary>The finds waiting on the floor, oldest first.</summary>
        [JsonProperty("pending")] public List<FindSave> Pending { get; set; } = new();
    }
}
