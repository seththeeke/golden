using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using Golden.Core.Definitions;
using Golden.Core.Ids;

namespace Golden.Core.Persistence
{
    /// <summary>Checks a save document against the definition, and drops, adds and clamps what changed content no longer matches (docs/specs/09-persistence.md rule 3.3).</summary>
    public static class SaveValidator
    {
        /// <summary>Validates <paramref name="data"/> against <paramref name="definition"/>; never changes <paramref name="data"/>.</summary>
        public static SaveValidation Validate(SaveData data, GameDefinition definition)
        {
            var problems = Problems(data, definition);
            if (problems.Count > 0)
            {
                return new SaveValidation(false, problems, Array.Empty<string>(), data);
            }

            var log = new List<string>();
            var level = definition.Level;
            var owned = new List<string>();
            foreach (var id in data.Loadout.Owned.Distinct(StringComparer.Ordinal))
            {
                if (IdFormat.IsValid(id) && definition.Equipment.Contains(new EquipmentId(id)))
                {
                    owned.Add(id);
                }
                else
                {
                    log.Add($"Dropped unknown tool {id}");
                }
            }

            var offerLevels = new SortedDictionary<string, int>(StringComparer.Ordinal);
            foreach (var pair in data.OfferLevels)
            {
                if (IdFormat.IsValid(pair.Key) && definition.Market.Contains(new CatalogItemId(pair.Key)))
                {
                    offerLevels[pair.Key] = pair.Value;
                }
                else
                {
                    log.Add($"Dropped unknown offer {pair.Key}");
                }
            }

            var zones = new SortedDictionary<string, double>(StringComparer.Ordinal);
            foreach (var pair in data.Zones)
            {
                if (IdFormat.IsValid(pair.Key) && level.Zones.Contains(new ZoneId(pair.Key)))
                {
                    zones[pair.Key] = pair.Value;
                }
                else
                {
                    log.Add($"Dropped unknown zone {pair.Key}");
                }
            }

            var openDoors = new List<string>();
            foreach (var id in data.OpenDoors.Distinct(StringComparer.Ordinal))
            {
                if (IdFormat.IsValid(id) && level.Doors.Contains(new DoorId(id)))
                {
                    openDoors.Add(id);
                }
                else
                {
                    log.Add($"Dropped unknown door {id}");
                }
            }

            var containerId = data.Container.ContainerId;
            if (!IdFormat.IsValid(containerId) || !definition.Containers.Contains(new ContainerId(containerId)))
            {
                log.Add($"Replaced unknown container {containerId}");
                containerId = level.StartingContainerId.Value;
            }

            // An upgrade retires the tool it replaces (docs/specs/16-equipment-tiers.md rule 3.2), so a save may rightly lack the
            // starting tool; it is added back only when no owned tool survives.
            var starting = level.StartingEquipmentId.Value;
            if (owned.Count == 0)
            {
                owned.Add(starting);
                log.Add($"Added starting tool {starting}");
            }

            var equipped = data.Loadout.Equipped;
            if (!owned.Contains(equipped))
            {
                equipped = owned.Contains(starting) ? starting : owned[0];
                log.Add(equipped == starting ? $"Equipped starting tool {starting}" : $"Equipped owned tool {equipped}");
            }

            foreach (var zone in level.Zones.Items)
            {
                if (!zones.ContainsKey(zone.Id.Value))
                {
                    zones[zone.Id.Value] = zone.InitialHair;
                    log.Add($"Added zone {zone.Id}");
                }
            }

            foreach (var offer in definition.Market.Items)
            {
                if (!offerLevels.ContainsKey(offer.Common.Id.Value))
                {
                    offerLevels[offer.Common.Id.Value] = 0;
                    log.Add($"Added offer {offer.Common.Id}");
                }
            }

            foreach (var zone in level.Zones.Items)
            {
                var remaining = zones[zone.Id.Value];
                if (remaining > zone.InitialHair)
                {
                    zones[zone.Id.Value] = zone.InitialHair;
                    log.Add($"Clamped zone {zone.Id} from {Format(remaining)} to {Format(zone.InitialHair)}");
                }
            }

            var contents = data.Container.ContentsHair;
            var capacity = definition.Containers[new ContainerId(containerId)].CapacityHair;
            if (contents > capacity)
            {
                log.Add($"Clamped container {containerId} contents from {Format(contents)} to {Format(capacity)}");
                contents = capacity;
            }

            foreach (var offer in definition.Market.Items)
            {
                var id = offer.Common.Id.Value;
                var max = offer.Common.CostsCoins.Count;
                var levelValue = offerLevels[id];
                var clamped = Math.Max(0, Math.Min(max, levelValue));
                if (clamped != levelValue)
                {
                    offerLevels[id] = clamped;
                    log.Add($"Clamped offer {id} level from {levelValue} to {clamped}");
                }
            }

            // Schema 2's boss values are repaired, not rejected (docs/specs/27-final-boss.md rule 3.10.3).
            var attempts = data.Boss.Attempts;
            if (attempts is not int count)
            {
                log.Add("Replaced missing boss.attempts with 0");
                attempts = 0;
            }
            else if (count < 0)
            {
                log.Add($"Replaced negative boss.attempts {count} with 0");
                attempts = 0;
            }

            var bossHair = data.Lifetime.BossHairCollected;
            if (bossHair is not double hair)
            {
                log.Add("Replaced missing lifetime.bossHairCollected with 0");
                bossHair = 0;
            }
            else if (!(hair >= 0) || double.IsInfinity(hair))
            {
                log.Add($"Replaced {(hair < 0 ? "negative" : "invalid")} lifetime.bossHairCollected {Format(hair)} with 0");
                bossHair = 0;
            }

            var finds = RepairFinds(data.Finds, level, log);
            var coinsFound = data.Lifetime.CoinsFound;
            if (coinsFound < 0)
            {
                log.Add($"Replaced negative lifetime.coinsFound {coinsFound} with 0");
                coinsFound = 0;
            }

            var findsCollected = Math.Max(0, data.Lifetime.FindsCollected);
            if (findsCollected != data.Lifetime.FindsCollected)
            {
                log.Add($"Replaced negative lifetime.findsCollected {data.Lifetime.FindsCollected} with 0");
            }

            owned.Sort(string.CompareOrdinal);
            openDoors.Sort(string.CompareOrdinal);
            var fixedData = new SaveData
            {
                SchemaVersion = data.SchemaVersion,
                CampaignId = data.CampaignId,
                LevelId = data.LevelId,
                CreatedAtUtc = data.CreatedAtUtc,
                LastSavedAtUtc = data.LastSavedAtUtc,
                ActivePlaytimeSeconds = data.ActivePlaytimeSeconds,
                Wallet = new WalletSave { BalanceCoins = data.Wallet.BalanceCoins, CarryHair = data.Wallet.CarryHair },
                Loadout = new LoadoutSave { Owned = owned, Equipped = equipped },
                Container = new ContainerSave { ContainerId = containerId, ContentsHair = contents },
                OfferLevels = offerLevels,
                Zones = zones,
                OpenDoors = openDoors,
                Boss = new BossSave { Attempts = attempts, CampaignComplete = data.Boss.CampaignComplete },
                Lifetime = new LifetimeSave
                {
                    HairCollected = data.Lifetime.HairCollected,
                    HairDeposited = data.Lifetime.HairDeposited,
                    CoinsEarned = data.Lifetime.CoinsEarned,
                    CoinsSpent = data.Lifetime.CoinsSpent,
                    Deposits = data.Lifetime.Deposits,
                    BossHairCollected = bossHair,
                    CoinsFound = coinsFound,
                    FindsCollected = findsCollected,
                },
                Finds = finds,
            };
            return new SaveValidation(true, Array.Empty<string>(), log, fixedData);
        }

        /// <summary>
        /// Repairs the saved finds rather than rejecting the save, because a room's layout may drop the zone a find came from
        /// (docs/specs/32-hair-finds.md rule 3.3.5): progress that is negative or not finite becomes 0; a find with an unknown kind,
        /// an unknown zone, a coordinate that is not finite, an id below 1 or an id seen before is dropped; <c>nextId</c> rises above every id kept.
        /// </summary>
        private static FindsSave RepairFinds(FindsSave? saved, LevelDefinition level, List<string> log)
        {
            if (saved == null)
            {
                log.Add("Replaced missing finds with none");
                return new FindsSave();
            }

            var repaired = new FindsSave
            {
                ProgressHair = Progress(saved.ProgressHair, "finds.progressHair", log),
                FirstCoinProgressHair = Progress(saved.FirstCoinProgressHair, "finds.firstCoinProgressHair", log),
                FirstCoinGiven = saved.FirstCoinGiven,
            };
            var ids = new HashSet<int>();
            var nextId = 1;
            foreach (var find in saved.Pending ?? new List<FindSave>())
            {
                if (find == null)
                {
                    log.Add("Dropped an empty find");
                    continue;
                }

                var known = Enum.TryParse<Golden.Core.Finds.FindKind>(find.Kind, false, out var kind) && Enum.IsDefined(typeof(Golden.Core.Finds.FindKind), kind)
                    && !int.TryParse(find.Kind, out _);
                var zone = IdFormat.IsValid(find.Zone) && level.Zones.Contains(new ZoneId(find.Zone));
                var finite = Finite(find.X) && Finite(find.Y) && Finite(find.Z);
                if (!known || !zone || !finite || find.Id < 1 || !ids.Add(find.Id))
                {
                    log.Add($"Dropped find {find.Id}");
                    continue;
                }

                repaired.Pending.Add(new FindSave { Id = find.Id, Kind = kind.ToString(), Zone = find.Zone, X = find.X, Y = find.Y, Z = find.Z });
                nextId = Math.Max(nextId, find.Id + 1);
            }

            repaired.NextId = Math.Max(nextId, saved.NextId);
            if (repaired.NextId != saved.NextId)
            {
                log.Add($"Raised finds.nextId from {saved.NextId} to {repaired.NextId}");
            }

            return repaired;
        }

        private static double Progress(double value, string path, List<string> log)
        {
            if (value >= 0 && !double.IsInfinity(value))
            {
                return value;
            }

            log.Add($"Replaced {path} {Format(value)} with 0");
            return 0;
        }

        private static bool Finite(double value) => !double.IsNaN(value) && !double.IsInfinity(value);

        private static List<string> Problems(SaveData data, GameDefinition definition)
        {
            var problems = new List<string>();
            if (!string.Equals(data.LevelId, definition.Level.Id.Value, StringComparison.Ordinal))
            {
                problems.Add($"levelId {data.LevelId} is not {definition.Level.Id}");
            }

            if (data.Wallet.BalanceCoins < 0)
            {
                problems.Add("wallet.balanceCoins is below 0");
            }

            if (!Guid.TryParseExact(data.CampaignId, "D", out _))
            {
                problems.Add($"campaignId {data.CampaignId} is not a GUID");
            }

            Amount(problems, "activePlaytimeSeconds", data.ActivePlaytimeSeconds);
            Amount(problems, "wallet.carryHair", data.Wallet.CarryHair);
            Amount(problems, "container.contentsHair", data.Container.ContentsHair);
            Amount(problems, "lifetime.hairCollected", data.Lifetime.HairCollected);
            Amount(problems, "lifetime.hairDeposited", data.Lifetime.HairDeposited);
            foreach (var pair in data.Zones)
            {
                Amount(problems, "zones." + pair.Key, pair.Value);
            }

            if (!data.Loadout.Owned.Contains(data.Loadout.Equipped, StringComparer.Ordinal))
            {
                problems.Add($"loadout.equipped {data.Loadout.Equipped} is not owned");
            }

            return problems;
        }

        private static void Amount(List<string> problems, string path, double value)
        {
            if (!(value >= 0) || double.IsInfinity(value))
            {
                problems.Add($"{path} {Format(value)} is negative, NaN or infinite");
            }
        }

        private static string Format(double value) => value.ToString("R", CultureInfo.InvariantCulture);
    }
}
