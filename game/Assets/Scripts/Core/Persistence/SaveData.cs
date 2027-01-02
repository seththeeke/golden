using System;
using System.Collections.Generic;
using Newtonsoft.Json;

namespace Golden.Core.Persistence
{
    /// <summary>The save document of schema version 2 (docs/specs/09-persistence.md rule 3.1 and docs/specs/27-final-boss.md rule 3.10).</summary>
    public sealed class SaveData
    {
        /// <summary>The document's schema version.</summary>
        [JsonProperty("schemaVersion")] public int SchemaVersion { get; set; }

        /// <summary>The campaign's id, a GUID in "D" format.</summary>
        [JsonProperty("campaignId")] public string CampaignId { get; set; } = "";

        /// <summary>The level the save belongs to.</summary>
        [JsonProperty("levelId")] public string LevelId { get; set; } = "";

        /// <summary>When the campaign started.</summary>
        [JsonProperty("createdAtUtc")] public DateTimeOffset CreatedAtUtc { get; set; }

        /// <summary>When the document was written.</summary>
        [JsonProperty("lastSavedAtUtc")] public DateTimeOffset LastSavedAtUtc { get; set; }

        /// <summary>Seconds of unpaused play.</summary>
        [JsonProperty("activePlaytimeSeconds")] public double ActivePlaytimeSeconds { get; set; }

        /// <summary>Coins and carried hair.</summary>
        [JsonProperty("wallet")] public WalletSave Wallet { get; set; } = new();

        /// <summary>Owned and equipped tools.</summary>
        [JsonProperty("loadout")] public LoadoutSave Loadout { get; set; } = new();

        /// <summary>The carried container.</summary>
        [JsonProperty("container")] public ContainerSave Container { get; set; } = new();

        /// <summary>Each market offer's level, by id, in ordinal key order.</summary>
        [JsonProperty("offerLevels")] public SortedDictionary<string, int> OfferLevels { get; set; } = new(StringComparer.Ordinal);

        /// <summary>Each zone's remaining hair, by id, in ordinal key order.</summary>
        [JsonProperty("zones")] public SortedDictionary<string, double> Zones { get; set; } = new(StringComparer.Ordinal);

        /// <summary>The open doors (docs/specs/13-doors.md), in ordinal order.</summary>
        [JsonProperty("openDoors")] public List<string> OpenDoors { get; set; } = new();

        /// <summary>The final battle's attempts and the campaign's completion.</summary>
        [JsonProperty("boss")] public BossSave Boss { get; set; } = new();

        /// <summary>Campaign totals.</summary>
        [JsonProperty("lifetime")] public LifetimeSave Lifetime { get; set; } = new();

        /// <summary>The finds in the hair (docs/specs/32-hair-finds.md).</summary>
        [JsonProperty("finds")] public FindsSave Finds { get; set; } = new();
    }
}
