using System.Collections.Generic;
using Golden.Core.Definitions;
using Golden.Core.Ids;

namespace Golden.Config
{
    /// <summary>Converts configuration assets into a <see cref="GameDefinition"/>.</summary>
    public static class DefinitionBuilder
    {
        /// <summary>Converts <paramref name="level"/> and its balance profile; collects every problem, then throws one <see cref="ConfigException"/>.</summary>
        public static GameDefinition Build(LevelConfig level)
        {
            var problems = new List<ConfigProblem>();
            if (!IdFormat.IsValid(level.LevelId))
            {
                problems.Add(new ConfigProblem($"{level.name}.levelId", $"invalid id {level.LevelId}"));
            }

            var balance = level.BalanceProfile;
            PlayerConfig? player = null;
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
            }

            if (problems.Count > 0)
            {
                throw new ConfigException(problems);
            }

            var definition = new LevelDefinition(new LevelId(level.LevelId), level.DisplayName, level.SaveSlot);
            return new GameDefinition(definition, player!.ToDefinition());
        }
    }
}
