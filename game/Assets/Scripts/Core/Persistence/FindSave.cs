using Newtonsoft.Json;

namespace Golden.Core.Persistence
{
    /// <summary>One saved find waiting on the floor.</summary>
    public sealed class FindSave
    {
        /// <summary>The find's id.</summary>
        [JsonProperty("id")] public int Id { get; set; }

        /// <summary>The find's kind: <c>COIN</c> or <c>BUNDLE</c>.</summary>
        [JsonProperty("kind")] public string Kind { get; set; } = "";

        /// <summary>The zone it came out of.</summary>
        [JsonProperty("zone")] public string Zone { get; set; } = "";

        /// <summary>Where it rests, x.</summary>
        [JsonProperty("x")] public double X { get; set; }

        /// <summary>Where it rests, y.</summary>
        [JsonProperty("y")] public double Y { get; set; }

        /// <summary>Where it rests, z.</summary>
        [JsonProperty("z")] public double Z { get; set; }
    }
}
