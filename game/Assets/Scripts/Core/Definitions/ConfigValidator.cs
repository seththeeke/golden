using System.Collections.Generic;
using Golden.Core.Ids;

namespace Golden.Core.Definitions
{
    /// <summary>Checks a definition against the rules of every spec.</summary>
    public static class ConfigValidator
    {
        /// <summary>Every problem with <paramref name="definition"/>, in a stable order; empty for a valid one.</summary>
        public static IReadOnlyList<ConfigProblem> Validate(GameDefinition definition)
        {
            var problems = new List<ConfigProblem>();
            ValidatePlayer(definition.Player, problems);
            ValidateLevel(definition.Level, problems);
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

        private static void Positive(List<ConfigProblem> problems, string name, double value)
        {
            if (!(value > 0) || double.IsInfinity(value))
            {
                problems.Add(new ConfigProblem("Player." + name, "must be finite and above 0"));
            }
        }
    }
}
