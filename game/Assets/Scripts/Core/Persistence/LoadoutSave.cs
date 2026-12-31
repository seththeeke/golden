using System.Collections.Generic;
using Newtonsoft.Json;

namespace Golden.Core.Persistence
{
    /// <summary>The saved loadout.</summary>
    public sealed class LoadoutSave
    {
        /// <summary>Every owned tool id, in ordinal order.</summary>
        [JsonProperty("owned")] public List<string> Owned { get; set; } = new();

        /// <summary>The equipped tool id.</summary>
        [JsonProperty("equipped")] public string Equipped { get; set; } = "";
    }
}
