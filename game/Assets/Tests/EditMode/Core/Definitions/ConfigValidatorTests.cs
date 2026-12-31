using System;
using System.Linq;
using Golden.Core.Definitions;
using Golden.Core.Testing;
using NUnit.Framework;

namespace Golden.Core.Tests.Definitions
{
    public sealed class ConfigValidatorTests
    {
        private static readonly string[] _positive =
        {
            nameof(PlayerDefinition.WalkSpeedMetersPerSecond),
            nameof(PlayerDefinition.SprintMultiplier),
            nameof(PlayerDefinition.JumpHeightMeters),
            nameof(PlayerDefinition.GravityMetersPerSecond2),
            nameof(PlayerDefinition.GroundAccelerationMetersPerSecond2),
            nameof(PlayerDefinition.InteractDistanceMeters),
            nameof(PlayerDefinition.LookSensitivityDegreesPerCount),
            nameof(PlayerDefinition.StrideMeters),
            nameof(PlayerDefinition.CoyoteTimeSeconds),
            nameof(PlayerDefinition.KeyLookDegreesPerSecond),
        };

        private static PlayerDefinition With(string field, double value)
        {
            var p = TestDefinitions.Player();
            switch (field)
            {
                case nameof(PlayerDefinition.WalkSpeedMetersPerSecond): return p with { WalkSpeedMetersPerSecond = value };
                case nameof(PlayerDefinition.SprintMultiplier): return p with { SprintMultiplier = value };
                case nameof(PlayerDefinition.JumpHeightMeters): return p with { JumpHeightMeters = value };
                case nameof(PlayerDefinition.GravityMetersPerSecond2): return p with { GravityMetersPerSecond2 = value };
                case nameof(PlayerDefinition.GroundAccelerationMetersPerSecond2): return p with { GroundAccelerationMetersPerSecond2 = value };
                case nameof(PlayerDefinition.InteractDistanceMeters): return p with { InteractDistanceMeters = value };
                case nameof(PlayerDefinition.LookSensitivityDegreesPerCount): return p with { LookSensitivityDegreesPerCount = value };
                case nameof(PlayerDefinition.StrideMeters): return p with { StrideMeters = value };
                case nameof(PlayerDefinition.CoyoteTimeSeconds): return p with { CoyoteTimeSeconds = value };
                case nameof(PlayerDefinition.KeyLookDegreesPerSecond): return p with { KeyLookDegreesPerSecond = value };
                default: throw new ArgumentException(field);
            }
        }

        [Test]
        public void TestGameIsValid()
        {
            CollectionAssert.IsEmpty(ConfigValidator.Validate(TestDefinitions.Game()));
        }

        [Test]
        public void PlayerValuesMustBeFiniteAndPositive([ValueSource(nameof(_positive))] string field, [Values(0, -1, double.NaN, double.PositiveInfinity)] double value)
        {
            var problems = ConfigValidator.Validate(TestDefinitions.Game() with { Player = With(field, value) });
            Assert.AreEqual(1, problems.Count);
            Assert.AreEqual(new ConfigProblem("Player." + field, "must be finite and above 0"), problems[0]);
        }

        [Test]
        public void AirControlIsWithinZeroAndOne([Values(-0.1, 1.1, double.NaN)] double value)
        {
            var problems = ConfigValidator.Validate(TestDefinitions.Game() with { Player = TestDefinitions.Player() with { AirControl = value } });
            Assert.AreEqual(new[] { new ConfigProblem("Player.AirControl", "must be within 0 and 1") }, problems.ToArray());
        }

        [Test]
        public void AirControlAcceptsBounds([Values(0.0, 1.0)] double value)
        {
            CollectionAssert.IsEmpty(ConfigValidator.Validate(TestDefinitions.Game() with { Player = TestDefinitions.Player() with { AirControl = value } }));
        }

        [Test]
        public void LevelNeedsDisplayNameAndValidSaveSlot()
        {
            var level = TestDefinitions.Level() with { DisplayName = " ", SaveSlot = "Bad Slot" };
            var problems = ConfigValidator.Validate(TestDefinitions.Game() with { Level = level });
            Assert.AreEqual(new[]
            {
                new ConfigProblem("Level.DisplayName", "is empty"),
                new ConfigProblem("Level.SaveSlot", "invalid id Bad Slot"),
            }, problems.ToArray());
        }

        [Test]
        public void ProblemsAreReportedInStableOrder()
        {
            var game = TestDefinitions.Game() with
            {
                Player = TestDefinitions.Player() with { WalkSpeedMetersPerSecond = 0, CoyoteTimeSeconds = 0 },
                Level = TestDefinitions.Level() with { DisplayName = "" },
            };
            CollectionAssert.AreEqual(
                new[] { "Player.WalkSpeedMetersPerSecond", "Player.CoyoteTimeSeconds", "Level.DisplayName" },
                ConfigValidator.Validate(game).Select(p => p.Path).ToArray());
        }
    }
}
