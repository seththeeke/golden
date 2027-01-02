using System;
using System.Collections.Generic;
using System.Numerics;
using Golden.Core.Boss;
using Golden.Core.Equipment;
using Golden.Core.Hair;
using Golden.Core.Ids;
using Golden.Core.Market;

namespace Golden.Core.Definitions
{
    /// <summary>Checks a definition against the rules of every spec.</summary>
    public static class ConfigValidator
    {
        private const float MinZoneSpacingMeters = 0.1f;
        private const int MinTier = 1;
        private const int MaxTier = 10;
        private const int MaxThrownActive = 20;

        /// <summary>Every problem with <paramref name="definition"/>, in a stable order; empty for a valid one.</summary>
        public static IReadOnlyList<ConfigProblem> Validate(GameDefinition definition)
        {
            var problems = new List<ConfigProblem>();
            ValidatePlayer(definition.Player, problems);
            ValidateLevel(definition.Level, problems);
            ValidateHair(definition, problems);
            ValidateEquipment(definition, problems);
            ValidateContainers(definition, problems);
            ValidateEconomy(definition.Economy, problems);
            ValidateFinds(definition.Finds, problems);
            ValidateMarket(definition, problems);
            ValidateDoors(definition.Level, problems);
            if (definition.Level.Boss is BossDefinition boss)
            {
                ValidateBoss(definition.Level, boss, problems);
            }

            PositiveAt(problems, "Persistence.AutosaveIntervalSeconds", definition.Persistence.AutosaveIntervalSeconds);
            return problems;
        }

        private static void ValidatePlayer(PlayerDefinition player, List<ConfigProblem> problems)
        {
            Positive(problems, nameof(player.WalkSpeedMetersPerSecond), player.WalkSpeedMetersPerSecond);
            Positive(problems, nameof(player.SprintMultiplier), player.SprintMultiplier);
            Positive(problems, nameof(player.JumpHeightMeters), player.JumpHeightMeters);
            Positive(problems, nameof(player.GravityMetersPerSecond2), player.GravityMetersPerSecond2);
            Positive(problems, nameof(player.GroundAccelerationMetersPerSecond2), player.GroundAccelerationMetersPerSecond2);
            if (!(player.AirControl >= 0 && player.AirControl <= 1))
            {
                problems.Add(new ConfigProblem("Player." + nameof(player.AirControl), "must be within 0 and 1"));
            }

            Positive(problems, nameof(player.InteractDistanceMeters), player.InteractDistanceMeters);
            Positive(problems, nameof(player.LookSensitivityDegreesPerCount), player.LookSensitivityDegreesPerCount);
            Positive(problems, nameof(player.StrideMeters), player.StrideMeters);
            Positive(problems, nameof(player.CoyoteTimeSeconds), player.CoyoteTimeSeconds);
            Positive(problems, nameof(player.KeyLookDegreesPerSecond), player.KeyLookDegreesPerSecond);
        }

        private static void ValidateDoors(LevelDefinition level, List<ConfigProblem> problems)
        {
            foreach (var door in level.Doors.Items)
            {
                var path = $"Level.Doors[{door.Id}]";
                if (string.IsNullOrWhiteSpace(door.DisplayName))
                {
                    problems.Add(new ConfigProblem(path, "display name is empty"));
                }

                foreach (var room in new[] { door.FromRoom, door.ToRoom })
                {
                    if (!level.Rooms.TryGet(room, out _))
                    {
                        problems.Add(new ConfigProblem(path, $"unknown room {room}"));
                    }
                }

                if (door.FromRoom == door.ToRoom)
                {
                    problems.Add(new ConfigProblem(path, $"joins room {door.FromRoom} to itself"));
                }

                if (door.BlockedBy is ZoneId zone)
                {
                    if (!level.Zones.TryGet(zone, out var blocking))
                    {
                        problems.Add(new ConfigProblem(path, $"unknown zone {zone}"));
                    }
                    else if (blocking.RoomId != door.FromRoom)
                    {
                        problems.Add(new ConfigProblem(path, $"blocking zone {zone} is not in room {door.FromRoom}"));
                    }
                }
            }
        }

        /// <summary>The boss rules of docs/specs/27-final-boss.md section 4 item 6.</summary>
        private static void ValidateBoss(LevelDefinition level, BossDefinition boss, List<ConfigProblem> problems)
        {
            const string path = "Level.Boss.";
            // A level checked without its scene has no doors; the door is checked once the scene's doors are in.
            if (level.Doors.Items.Count > 0 && !level.Doors.Contains(boss.Door))
            {
                problems.Add(new ConfigProblem(path + nameof(boss.Door), $"unknown door {boss.Door}"));
            }

            if (!(boss.RequiredCleanliness > 0 && boss.RequiredCleanliness <= 1))
            {
                problems.Add(new ConfigProblem(path + nameof(boss.RequiredCleanliness), "must be above 0 and at most 1"));
            }

            PositiveAt(problems, path + nameof(boss.BedReachMeters), boss.BedReachMeters);
            PositiveAt(problems, path + nameof(boss.CloudRadiusMeters), boss.CloudRadiusMeters);
            PositiveAt(problems, path + nameof(boss.ConcedeSeconds), boss.ConcedeSeconds);

            var intro = boss.Intro;
            var at = path + "Intro.";
            PositiveAt(problems, at + nameof(intro.StrollSeconds), intro.StrollSeconds);
            PositiveAt(problems, at + nameof(intro.LookSeconds), intro.LookSeconds);
            PositiveAt(problems, at + nameof(intro.BarkSeconds), intro.BarkSeconds);
            PositiveAt(problems, at + nameof(intro.GrowSeconds), intro.GrowSeconds);
            PositiveAt(problems, at + nameof(intro.RageSeconds), intro.RageSeconds);

            var run = boss.Run;
            at = path + "Run.";
            PositiveAt(problems, at + nameof(run.TimeLimitSeconds), run.TimeLimitSeconds);
            PositiveAt(problems, at + nameof(run.SpeedMetersPerSecond), run.SpeedMetersPerSecond);
            PositiveAt(problems, at + nameof(run.RouteChangeSeconds), run.RouteChangeSeconds);
            PositiveAt(problems, at + nameof(run.DropSeconds), run.DropSeconds);
            CountAt(problems, at + nameof(run.ClumpCount), run.ClumpCount);
            PositiveAt(problems, at + nameof(run.ClumpHair), run.ClumpHair);
            PositiveAt(problems, at + nameof(run.ClumpRadiusMeters), run.ClumpRadiusMeters);
            if (run.Routes.Count == 0)
            {
                problems.Add(new ConfigProblem(at + nameof(run.Routes), "has no route"));
            }

            for (var i = 0; i < run.Routes.Count; i++)
            {
                if (run.Routes[i].Count < 3)
                {
                    problems.Add(new ConfigProblem($"{at}{nameof(run.Routes)}[{i}]", "needs at least three points"));
                }
            }

            var dig = boss.Dig;
            at = path + "Dig.";
            PositiveAt(problems, at + nameof(dig.TimeLimitSeconds), dig.TimeLimitSeconds);
            PositiveAt(problems, at + nameof(dig.Scale), dig.Scale);
            PositiveAt(problems, at + nameof(dig.IntervalSeconds), dig.IntervalSeconds);
            CountAt(problems, at + nameof(dig.MaxActiveHoles), dig.MaxActiveHoles);
            CountAt(problems, at + nameof(dig.HoleCount), dig.HoleCount);
            PositiveAt(problems, at + nameof(dig.HoleRadiusMeters), dig.HoleRadiusMeters);
            PositiveAt(problems, at + nameof(dig.DigRadiusMeters), dig.DigRadiusMeters);
            PositiveAt(problems, at + nameof(dig.StartHair), dig.StartHair);
            PositiveAt(problems, at + nameof(dig.GrowthHairPerSecond), dig.GrowthHairPerSecond);
            PositiveAt(problems, at + nameof(dig.OverflowHair), dig.OverflowHair);
            PositiveAt(problems, at + nameof(dig.MoundHair), dig.MoundHair);
            PositiveAt(problems, at + nameof(dig.MoundRadiusMeters), dig.MoundRadiusMeters);

            var storm = boss.Storm;
            at = path + "Storm.";
            PositiveAt(problems, at + nameof(storm.TimeLimitSeconds), storm.TimeLimitSeconds);
            PositiveAt(problems, at + nameof(storm.Scale), storm.Scale);
            CountAt(problems, at + nameof(storm.WaveCount), storm.WaveCount);
            PositiveAt(problems, at + nameof(storm.WaveIntervalSeconds), storm.WaveIntervalSeconds);
            CountAt(problems, at + nameof(storm.HairballsPerWave), storm.HairballsPerWave);
            PositiveAt(problems, at + nameof(storm.LaunchSpreadSeconds), storm.LaunchSpreadSeconds);
            PositiveAt(problems, at + nameof(storm.FlightSeconds), storm.FlightSeconds);
            PositiveAt(problems, at + nameof(storm.LeadSeconds), storm.LeadSeconds);
            PositiveAt(problems, at + nameof(storm.AimJitterMeters), storm.AimJitterMeters);
            PositiveAt(problems, at + nameof(storm.StormRadiusMeters), storm.StormRadiusMeters);
            PositiveAt(problems, at + nameof(storm.MoundHair), storm.MoundHair);
            PositiveAt(problems, at + nameof(storm.MoundRadiusMeters), storm.MoundRadiusMeters);
            PositiveAt(problems, at + nameof(storm.HitRadiusMeters), storm.HitRadiusMeters);
            PositiveAt(problems, at + nameof(storm.SplatSeconds), storm.SplatSeconds);
            if (!(storm.AimedFraction >= 0 && storm.AimedFraction <= 1))
            {
                problems.Add(new ConfigProblem(at + nameof(storm.AimedFraction), "must be within 0 and 1"));
            }
        }

        private static void CountAt(List<ConfigProblem> problems, string path, int value)
        {
            if (value < 1)
            {
                problems.Add(new ConfigProblem(path, "must be above 0"));
            }
        }

        private static void ValidateLevel(LevelDefinition level, List<ConfigProblem> problems)
        {
            if (string.IsNullOrWhiteSpace(level.DisplayName))
            {
                problems.Add(new ConfigProblem("Level." + nameof(level.DisplayName), "is empty"));
            }

            if (!IdFormat.IsValid(level.SaveSlot))
            {
                problems.Add(new ConfigProblem("Level." + nameof(level.SaveSlot), $"invalid id {level.SaveSlot}"));
            }
        }

        private static void ValidateHair(GameDefinition definition, List<ConfigProblem> problems)
        {
            var level = definition.Level;
            if (level.Rooms.Count == 0)
            {
                problems.Add(new ConfigProblem("Level.Rooms", "has no room"));
            }

            foreach (var room in level.Rooms.Items)
            {
                if (string.IsNullOrWhiteSpace(room.DisplayName))
                {
                    problems.Add(new ConfigProblem($"Room.{room.Id}.DisplayName", "is empty"));
                }
            }

            var zones = level.Zones.Items;
            for (var i = 0; i < zones.Count; i++)
            {
                var zone = zones[i];
                if (!(zone.RadiusMeters > 0) || double.IsInfinity(zone.RadiusMeters))
                {
                    problems.Add(new ConfigProblem($"Zone.{zone.Id}.RadiusMeters", "must be finite and above 0"));
                }

                if (!(zone.InitialHair > 0) || double.IsInfinity(zone.InitialHair))
                {
                    problems.Add(new ConfigProblem($"Zone.{zone.Id}.InitialHair", "must be finite and above 0"));
                }

                if (!level.Rooms.Contains(zone.RoomId))
                {
                    problems.Add(new ConfigProblem($"Zone.{zone.Id}.RoomId", $"unknown room {zone.RoomId}"));
                }

                for (var j = i + 1; j < zones.Count; j++)
                {
                    if (Vector3.Distance(zone.Center, zones[j].Center) < MinZoneSpacingMeters)
                    {
                        problems.Add(new ConfigProblem($"Zone.{zones[j].Id}.Center", $"closer than 0.1 m to {zone.Id}"));
                    }
                }
            }

            var rules = definition.HairWorld;
            if (!(rules.BlockingThresholdFraction > 0 && rules.BlockingThresholdFraction < 1))
            {
                problems.Add(new ConfigProblem("HairWorld.BlockingThresholdFraction", "must be within 0 and 1, exclusive"));
            }

            if (!(rules.CleanEpsilonHair > 0) || double.IsInfinity(rules.CleanEpsilonHair))
            {
                problems.Add(new ConfigProblem("HairWorld.CleanEpsilonHair", "must be finite and above 0"));
            }
        }

        /// <summary>The thrown-tool and banking rules of docs/specs/16-equipment-tiers.md section 4.1.</summary>
        private static void ValidateThrown(EquipmentDefinition tool, string path, List<ConfigProblem> problems)
        {
            if (tool.ClearsZone && tool.BanksHair)
            {
                problems.Add(new ConfigProblem(path + nameof(tool.BanksHair), "a zone-clearing tool may not bank"));
            }

            if (tool.Activation != Activation.THROW)
            {
                if (tool.MaxActive != 0)
                {
                    problems.Add(new ConfigProblem(path + nameof(tool.MaxActive), "must be 0 for a tool that is not thrown"));
                }

                if (tool.LifetimeSeconds != 0)
                {
                    problems.Add(new ConfigProblem(path + nameof(tool.LifetimeSeconds), "must be 0 for a tool that is not thrown"));
                }

                return;
            }

            if (tool.Targeting != Targeting.AREA)
            {
                problems.Add(new ConfigProblem(path + nameof(tool.Targeting), "needs AREA for a thrown tool"));
            }

            if (!tool.BanksHair)
            {
                problems.Add(new ConfigProblem(path + nameof(tool.BanksHair), "needs banking for a thrown tool"));
            }

            PositiveAt(problems, path + nameof(tool.CooldownSeconds), tool.CooldownSeconds);
            PositiveAt(problems, path + nameof(tool.LifetimeSeconds), tool.LifetimeSeconds);
            if (tool.MaxActive < 1 || tool.MaxActive > MaxThrownActive)
            {
                problems.Add(new ConfigProblem(path + nameof(tool.MaxActive), "must be within 1 and 20"));
            }
        }

        private static void ValidateEquipment(GameDefinition definition, List<ConfigProblem> problems)
        {
            foreach (var tool in definition.Equipment.Items)
            {
                var path = $"Equipment.{tool.Id}.";
                if (tool.Tier < MinTier || tool.Tier > MaxTier)
                {
                    problems.Add(new ConfigProblem(path + nameof(tool.Tier), "must be within 1 and 10"));
                }

                if (string.IsNullOrWhiteSpace(tool.DisplayName))
                {
                    problems.Add(new ConfigProblem(path + nameof(tool.DisplayName), "is empty"));
                }

                PositiveAt(problems, path + nameof(tool.BaseRangeMeters), tool.BaseRangeMeters);
                if (tool.ClearsZone)
                {
                    // A zone-clearing tool takes no amount and starts no cooldown (docs/specs/05-collection-and-equipment.md rule 3.7).
                    if (tool.Activation != Activation.CLICK)
                    {
                        problems.Add(new ConfigProblem(path + nameof(tool.ClearsZone), "needs a CLICK tool"));
                    }
                }
                else if (tool.Activation == Activation.CLICK)
                {
                    PositiveAt(problems, path + nameof(tool.BaseAmountPerUse), tool.BaseAmountPerUse);
                    PositiveAt(problems, path + nameof(tool.CooldownSeconds), tool.CooldownSeconds);
                }
                else
                {
                    PositiveAt(problems, path + nameof(tool.BaseRatePerSecond), tool.BaseRatePerSecond);
                }

                ValidateThrown(tool, path, problems);

                if (tool.Targeting == Targeting.AREA)
                {
                    PositiveAt(problems, path + nameof(tool.BaseRadiusMeters), tool.BaseRadiusMeters);
                }
            }

            var starting = definition.Level.StartingEquipmentId;
            if (!definition.Equipment.Contains(starting))
            {
                problems.Add(new ConfigProblem("Level.StartingEquipmentId", $"unknown equipment {starting}"));
            }
        }

        private static void ValidateContainers(GameDefinition definition, List<ConfigProblem> problems)
        {
            foreach (var container in definition.Containers.Items)
            {
                var path = $"Container.{container.Id}.";
                PositiveAt(problems, path + nameof(container.CapacityHair), container.CapacityHair);
                if (container.Tier < MinTier)
                {
                    problems.Add(new ConfigProblem(path + nameof(container.Tier), "must be 1 or more"));
                }

                if (string.IsNullOrWhiteSpace(container.DisplayName))
                {
                    problems.Add(new ConfigProblem(path + nameof(container.DisplayName), "is empty"));
                }
            }

            var thresholds = definition.ContainerRules.WarningThresholds;
            for (var i = 0; i < thresholds.Count; i++)
            {
                if (!(thresholds[i] > 0 && thresholds[i] <= 1) || (i > 0 && !(thresholds[i] > thresholds[i - 1])))
                {
                    problems.Add(new ConfigProblem($"ContainerRules.WarningThresholds[{i}]", "must be within 0 (exclusive) and 1 and above the previous"));
                }
            }

            var starting = definition.Level.StartingContainerId;
            if (!definition.Containers.Contains(starting))
            {
                problems.Add(new ConfigProblem("Level.StartingContainerId", $"unknown container {starting}"));
            }
        }

        private static void ValidateEconomy(Golden.Core.Economy.EconomyDefinition economy, List<ConfigProblem> problems)
        {
            PositiveAt(problems, "Economy.HairPerCoin", economy.HairPerCoin);
            if (economy.StartingCoins < 0 || decimal.Floor(economy.StartingCoins * 100) != economy.StartingCoins * 100)
            {
                problems.Add(new ConfigProblem("Economy.StartingCoins", "must be at least 0 and a multiple of 0.01"));
            }

            if (string.IsNullOrWhiteSpace(economy.CurrencyName))
            {
                problems.Add(new ConfigProblem("Economy.CurrencyName", "is empty"));
            }
        }

        /// <summary>docs/specs/31-hair-finds.md section 4.1.</summary>
        private static void ValidateFinds(Golden.Core.Finds.FindsDefinition finds, List<ConfigProblem> problems)
        {
            PositiveAt(problems, "Finds.HairPerRoll", finds.HairPerRoll);
            PositiveAt(problems, "Finds.FirstCoinHair", finds.FirstCoinHair);
            PositiveAt(problems, "Finds.PopSeconds", finds.PopSeconds);
            PositiveAt(problems, "Finds.MagnetMeters", finds.MagnetMeters);
            Chance(problems, "Finds.CoinChance", finds.CoinChance);
            Chance(problems, "Finds.BundleChance", finds.BundleChance);
            if (finds.CoinChance + finds.BundleChance > 1)
            {
                problems.Add(new ConfigProblem("Finds", "CoinChance and BundleChance must sum to at most 1"));
            }

            FindValue(problems, "Finds.CoinValue", finds.CoinValue);
            FindValue(problems, "Finds.BundleValue", finds.BundleValue);
        }

        private static void Chance(List<ConfigProblem> problems, string path, double chance)
        {
            if (!(chance >= 0 && chance <= 1))
            {
                problems.Add(new ConfigProblem(path, "must be from 0 to 1"));
            }
        }

        private static void FindValue(List<ConfigProblem> problems, string path, decimal value)
        {
            if (value <= 0 || decimal.Floor(value * 100) != value * 100)
            {
                problems.Add(new ConfigProblem(path, "must be above 0 and a multiple of 0.01"));
            }
        }

        private static void ValidateMarket(GameDefinition definition, List<ConfigProblem> problems)
        {
            var offers = definition.Market;
            foreach (var offer in offers.Items)
            {
                var common = offer.Common;
                var path = $"Market[{common.Id}]";
                if (string.IsNullOrWhiteSpace(common.DisplayName))
                {
                    problems.Add(new ConfigProblem(path, "display name is empty"));
                }

                if (string.IsNullOrWhiteSpace(common.Category))
                {
                    problems.Add(new ConfigProblem(path, "category is empty"));
                }

                if (common.CostsCoins.Count == 0)
                {
                    problems.Add(new ConfigProblem(path, "has no cost"));
                }

                for (var i = 0; i < common.CostsCoins.Count; i++)
                {
                    var cost = common.CostsCoins[i];
                    if (common.DevOnly)
                    {
                        // A dev-only offer may be free (docs/specs/08-pantry-and-upgrades.md rule 3.4.4).
                        if (!IsWholeAndNotNegative(cost))
                        {
                            problems.Add(new ConfigProblem(path, $"cost {i} must be a whole number of 0 or more"));
                        }
                    }
                    else if (!(cost > 0) || decimal.Truncate(cost) != cost)
                    {
                        problems.Add(new ConfigProblem(path, $"cost {i} must be a whole number above 0"));
                    }
                }

                for (var i = 0; i < common.Prerequisites.Count; i++)
                {
                    var prerequisite = common.Prerequisites[i];
                    if (prerequisite.OfferId == common.Id)
                    {
                        problems.Add(new ConfigProblem(path, $"prerequisite {i} names the offer itself"));
                    }
                    else if (!offers.TryGet(prerequisite.OfferId, out var required))
                    {
                        problems.Add(new ConfigProblem(path, $"prerequisite {i} names unknown offer {prerequisite.OfferId}"));
                    }
                    else if (required.Common.DevOnly && !common.DevOnly)
                    {
                        problems.Add(new ConfigProblem(path, $"prerequisite {i} names dev-only offer {prerequisite.OfferId}"));
                    }
                    else if (prerequisite.MinLevel < 1 || prerequisite.MinLevel > required.Common.CostsCoins.Count)
                    {
                        problems.Add(new ConfigProblem(path, $"prerequisite {i} level must be within 1 and {required.Common.CostsCoins.Count}"));
                    }
                }
            }

            if (!IsWholeAndNotNegative(definition.DevMarketPriceCoins))
            {
                problems.Add(new ConfigProblem("Market.DevMarketPriceCoins", "must be a whole number of 0 or more"));
            }

            var visiting = new HashSet<CatalogItemId>();
            var done = new HashSet<CatalogItemId>();
            var reported = new HashSet<CatalogItemId>();
            foreach (var offer in offers.Items)
            {
                FindCycles(offers, offer.Common.Id, visiting, done, reported, problems);
            }

            foreach (var offer in offers.Items)
            {
                offer.Validate(definition, $"Market[{offer.Common.Id}]", problems);
            }
        }

        private static void FindCycles(
            Catalog<CatalogItemId, IMarketOffer> offers, CatalogItemId id,
            HashSet<CatalogItemId> visiting, HashSet<CatalogItemId> done, HashSet<CatalogItemId> reported, List<ConfigProblem> problems)
        {
            if (done.Contains(id))
            {
                return;
            }

            visiting.Add(id);
            foreach (var prerequisite in offers[id].Common.Prerequisites)
            {
                var next = prerequisite.OfferId;
                if (next == id || !offers.Contains(next))
                {
                    continue;
                }

                if (visiting.Contains(next))
                {
                    if (reported.Add(next))
                    {
                        problems.Add(new ConfigProblem("Market", $"prerequisite cycle through {next}"));
                    }
                }
                else
                {
                    FindCycles(offers, next, visiting, done, reported, problems);
                }
            }

            visiting.Remove(id);
            done.Add(id);
        }

        private static bool IsWholeAndNotNegative(decimal coins) => coins >= 0 && decimal.Truncate(coins) == coins;

        private static void PositiveAt(List<ConfigProblem> problems, string path, double value)
        {
            if (!(value > 0) || double.IsInfinity(value))
            {
                problems.Add(new ConfigProblem(path, "must be finite and above 0"));
            }
        }

        private static void Positive(List<ConfigProblem> problems, string name, double value)
        {
            if (!(value > 0) || double.IsInfinity(value))
            {
                problems.Add(new ConfigProblem("Player." + name, "must be finite and above 0"));
            }
        }
    }
}
