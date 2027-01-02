using System;
using System.Collections.Generic;
using Golden.Core.Boss;
using Golden.Core.Containers;
using Golden.Core.Definitions;
using Golden.Core.Doors;
using Golden.Core.Economy;
using Golden.Core.Equipment;
using Golden.Core.Hair;
using Golden.Core.Ids;
using Golden.Core.Market;

namespace Golden.Config
{
    /// <summary>Converts configuration assets into a <see cref="GameDefinition"/>.</summary>
    public static class DefinitionBuilder
    {
        /// <summary>Converts <paramref name="level"/> and its balance profile with no zones and no doors.</summary>
        public static GameDefinition Build(LevelConfig level) => Build(level, new List<HairZoneDefinition>(), new List<DoorDefinition>());

        /// <summary>Converts <paramref name="level"/>, its balance profile and <paramref name="sceneZones"/> with no doors.</summary>
        public static GameDefinition Build(LevelConfig level, IReadOnlyList<HairZoneDefinition> sceneZones) =>
            Build(level, sceneZones, new List<DoorDefinition>());

        /// <summary>Converts <paramref name="level"/>, its balance profile, its boss, <paramref name="sceneZones"/> and <paramref name="sceneDoors"/>; collects every problem, then throws one <see cref="ConfigException"/>. The boss's door takes the boss's required cleanliness (docs/specs/27-final-boss.md rule 3.1.4).</summary>
        public static GameDefinition Build(LevelConfig level, IReadOnlyList<HairZoneDefinition> sceneZones, IReadOnlyList<DoorDefinition> sceneDoors)
        {
            var problems = new List<ConfigProblem>();
            if (!IdFormat.IsValid(level.LevelId))
            {
                problems.Add(new ConfigProblem($"{level.name}.levelId", $"invalid id {level.LevelId}"));
            }

            var rooms = new List<RoomDefinition>();
            var roomIds = new HashSet<string>();
            for (var i = 0; i < level.Rooms.Count; i++)
            {
                var entry = level.Rooms[i];
                var path = $"{level.name}.rooms[{i}]";
                if (entry == null)
                {
                    problems.Add(new ConfigProblem(path, "is not set"));
                }
                else if (!IdFormat.IsValid(entry.RoomId))
                {
                    problems.Add(new ConfigProblem(path, $"invalid id {entry.RoomId}"));
                }
                else if (!roomIds.Add(entry.RoomId))
                {
                    problems.Add(new ConfigProblem(path, $"duplicate id {entry.RoomId}"));
                }
                else
                {
                    rooms.Add(new RoomDefinition(new RoomId(entry.RoomId), entry.DisplayName));
                }
            }

            var zones = new List<HairZoneDefinition>();
            var zoneIds = new HashSet<ZoneId>();
            foreach (var zone in sceneZones)
            {
                if (zoneIds.Add(zone.Id))
                {
                    zones.Add(zone);
                }
                else
                {
                    problems.Add(new ConfigProblem($"{level.name}.zones", $"duplicate id {zone.Id}"));
                }
            }

            var doors = new List<DoorDefinition>();
            var doorIds = new HashSet<DoorId>();
            foreach (var door in sceneDoors)
            {
                if (doorIds.Add(door.Id))
                {
                    doors.Add(door);
                }
                else
                {
                    problems.Add(new ConfigProblem($"{level.name}.doors", $"duplicate door id {door.Id}"));
                }
            }

            BossDefinition? boss = null;
            if (level.Boss != null)
            {
                boss = level.Boss.ToDefinition(level.Boss.name, problems);
            }

            if (level.StartingEquipment == null)
            {
                problems.Add(new ConfigProblem($"{level.name}.startingEquipment", "is not set"));
            }

            if (level.StartingContainer == null)
            {
                problems.Add(new ConfigProblem($"{level.name}.startingContainer", "is not set"));
            }

            var balance = level.BalanceProfile;
            PlayerConfig? player = null;
            HairWorldConfig? hairWorld = null;
            var equipment = new List<EquipmentDefinition>();
            var containers = new List<ContainerDefinition>();
            var thresholds = new List<double>();
            EconomyConfig? economy = null;
            PersistenceConfig? persistence = null;
            FindsConfig? finds = null;
            var offers = new List<IMarketOffer>();
            if (balance == null)
            {
                problems.Add(new ConfigProblem($"{level.name}.balanceProfile", "is not set"));
            }
            else
            {
                player = balance.Player;
                if (player == null)
                {
                    problems.Add(new ConfigProblem($"{balance.name}.player", "is not set"));
                }

                hairWorld = balance.HairWorld;
                if (hairWorld == null)
                {
                    problems.Add(new ConfigProblem($"{balance.name}.hairWorld", "is not set"));
                }

                var toolIds = new HashSet<string>();
                for (var i = 0; i < balance.Equipment.Count; i++)
                {
                    var tool = balance.Equipment[i];
                    var path = $"{balance.name}.equipment[{i}]";
                    if (tool == null)
                    {
                        problems.Add(new ConfigProblem(path, "is not set"));
                    }
                    else if (!IdFormat.IsValid(tool.EquipmentId))
                    {
                        problems.Add(new ConfigProblem(path, $"invalid id {tool.EquipmentId}"));
                    }
                    else if (!toolIds.Add(tool.EquipmentId))
                    {
                        problems.Add(new ConfigProblem(path, $"duplicate id {tool.EquipmentId}"));
                    }
                    else
                    {
                        equipment.Add(tool.ToDefinition());
                    }
                }

                var containerIds = new HashSet<string>();
                for (var i = 0; i < balance.Containers.Count; i++)
                {
                    var container = balance.Containers[i];
                    var path = $"{balance.name}.containers[{i}]";
                    if (container == null)
                    {
                        problems.Add(new ConfigProblem(path, "is not set"));
                    }
                    else if (!IdFormat.IsValid(container.ContainerId))
                    {
                        problems.Add(new ConfigProblem(path, $"invalid id {container.ContainerId}"));
                    }
                    else if (!containerIds.Add(container.ContainerId))
                    {
                        problems.Add(new ConfigProblem(path, $"duplicate id {container.ContainerId}"));
                    }
                    else
                    {
                        containers.Add(container.ToDefinition());
                    }
                }

                economy = balance.Economy;
                if (economy == null)
                {
                    problems.Add(new ConfigProblem($"{balance.name}.economy", "is not set"));
                }

                persistence = balance.Persistence;
                if (persistence == null)
                {
                    problems.Add(new ConfigProblem($"{balance.name}.persistence", "is not set"));
                }

                finds = balance.Finds;
                if (finds == null)
                {
                    problems.Add(new ConfigProblem($"{balance.name}.finds", "is not set"));
                }

                foreach (var threshold in balance.ContainerWarningThresholds)
                {
                    thresholds.Add(Exact.Of(threshold));
                }

                var offerIds = new HashSet<string>();
                for (var i = 0; i < balance.Market.Count; i++)
                {
                    var config = balance.Market[i];
                    var path = $"{balance.name}.market[{i}]";
                    if (config == null)
                    {
                        problems.Add(new ConfigProblem(path, "is not set"));
                        continue;
                    }

                    var offer = config.ToOffer(path, problems);
                    if (offer == null)
                    {
                        continue;
                    }

                    if (offerIds.Add(config.OfferId))
                    {
                        offers.Add(offer);
                    }
                    else
                    {
                        problems.Add(new ConfigProblem(path, $"duplicate id {config.OfferId}"));
                    }
                }
            }

            var starting = level.StartingEquipment;
            if (starting != null && !IdFormat.IsValid(starting.EquipmentId))
            {
                problems.Add(new ConfigProblem($"{level.name}.startingEquipment", $"invalid id {starting.EquipmentId}"));
            }

            var startingContainer = level.StartingContainer;
            if (startingContainer != null && !IdFormat.IsValid(startingContainer.ContainerId))
            {
                problems.Add(new ConfigProblem($"{level.name}.startingContainer", $"invalid id {startingContainer.ContainerId}"));
            }

            if (problems.Count > 0)
            {
                throw new ConfigException(problems);
            }

            if (boss != null)
            {
                for (var i = 0; i < doors.Count; i++)
                {
                    if (doors[i].Id == boss.Door)
                    {
                        doors[i] = doors[i] with { RequiredCleanliness = boss.RequiredCleanliness };
                    }
                }
            }

            var definition = new LevelDefinition(
                new LevelId(level.LevelId), level.DisplayName, level.SaveSlot,
                new Catalog<RoomId, RoomDefinition>(rooms, room => room.Id),
                new Catalog<ZoneId, HairZoneDefinition>(zones, zone => zone.Id),
                new EquipmentId(starting!.EquipmentId),
                new ContainerId(startingContainer!.ContainerId),
                new Catalog<DoorId, DoorDefinition>(doors, door => door.Id),
                boss);
            return new GameDefinition(
                definition, player!.ToDefinition(), hairWorld!.ToDefinition(),
                new Catalog<EquipmentId, EquipmentDefinition>(equipment, tool => tool.Id),
                new Catalog<ContainerId, ContainerDefinition>(containers, container => container.Id),
                new ContainerRules(thresholds),
                new EconomyDefinition(economy!.HairPerCoin, Math.Floor((decimal)level.StartingCoins * 100) / 100, economy.CurrencyName),
                new Catalog<CatalogItemId, IMarketOffer>(offers, item => item.Common.Id),
                balance!.DevMarketPriceCoins,
                persistence!.ToDefinition(),
                finds!.ToDefinition());
        }
    }
}
