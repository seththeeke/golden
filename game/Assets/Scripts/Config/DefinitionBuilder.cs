using System.Collections.Generic;
using Golden.Core.Definitions;
using Golden.Core.Equipment;
using Golden.Core.Hair;
using Golden.Core.Ids;

namespace Golden.Config
{
    /// <summary>Converts configuration assets into a <see cref="GameDefinition"/>.</summary>
    public static class DefinitionBuilder
    {
        /// <summary>Converts <paramref name="level"/> and its balance profile with no zones.</summary>
        public static GameDefinition Build(LevelConfig level) => Build(level, new List<HairZoneDefinition>());

        /// <summary>Converts <paramref name="level"/>, its balance profile and <paramref name="sceneZones"/>; collects every problem, then throws one <see cref="ConfigException"/>.</summary>
        public static GameDefinition Build(LevelConfig level, IReadOnlyList<HairZoneDefinition> sceneZones)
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

            if (level.StartingEquipment == null)
            {
                problems.Add(new ConfigProblem($"{level.name}.startingEquipment", "is not set"));
            }

            var balance = level.BalanceProfile;
            PlayerConfig? player = null;
            HairWorldConfig? hairWorld = null;
            var equipment = new List<EquipmentDefinition>();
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
            }

            var starting = level.StartingEquipment;
            if (starting != null && !IdFormat.IsValid(starting.EquipmentId))
            {
                problems.Add(new ConfigProblem($"{level.name}.startingEquipment", $"invalid id {starting.EquipmentId}"));
            }

            if (problems.Count > 0)
            {
                throw new ConfigException(problems);
            }

            var definition = new LevelDefinition(
                new LevelId(level.LevelId), level.DisplayName, level.SaveSlot,
                new Catalog<RoomId, RoomDefinition>(rooms, room => room.Id),
                new Catalog<ZoneId, HairZoneDefinition>(zones, zone => zone.Id),
                new EquipmentId(starting!.EquipmentId));
            return new GameDefinition(
                definition, player!.ToDefinition(), hairWorld!.ToDefinition(),
                new Catalog<EquipmentId, EquipmentDefinition>(equipment, tool => tool.Id));
        }
    }
}
