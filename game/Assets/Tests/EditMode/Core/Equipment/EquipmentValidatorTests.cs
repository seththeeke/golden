using System.Linq;
using Golden.Core.Definitions;
using Golden.Core.Equipment;
using Golden.Core.Ids;
using Golden.Core.Testing;
using NUnit.Framework;

namespace Golden.Core.Tests.Equipment
{
    public sealed class EquipmentValidatorTests
    {
        private static string[] Problems(params EquipmentDefinition[] tools)
        {
            var game = TestDefinitions.Game() with { Equipment = TestDefinitions.Equipment(tools), Market = TestDefinitions.Market() };
            return ConfigValidator.Validate(game).Select(p => p.Path + ": " + p.Message).ToArray();
        }

        [Test]
        public void TheFourToolsAreValid()
        {
            CollectionAssert.IsEmpty(Problems(TestDefinitions.Tweezers(), TestDefinitions.LintRoller(), TestDefinitions.HandheldVacuum(), TestDefinitions.BackpackVacuum()));
        }

        [TestCase(0)]
        [TestCase(9)]
        public void TierWithinOneAndEight(int tier)
        {
            CollectionAssert.AreEqual(new[] { "Equipment.tweezers.Tier: must be within 1 and 8" }, Problems(TestDefinitions.Tweezers() with { Tier = tier }));
        }

        [Test]
        public void DisplayNameNotEmpty()
        {
            CollectionAssert.AreEqual(new[] { "Equipment.tweezers.DisplayName: is empty" }, Problems(TestDefinitions.Tweezers() with { DisplayName = "" }));
        }

        [Test]
        public void RangeAboveZero()
        {
            CollectionAssert.AreEqual(new[] { "Equipment.tweezers.BaseRangeMeters: must be finite and above 0" }, Problems(TestDefinitions.Tweezers() with { BaseRangeMeters = 0 }));
        }

        [Test]
        public void ClickNeedsAmountAndCooldown()
        {
            CollectionAssert.AreEqual(
                new[] { "Equipment.tweezers.BaseAmountPerUse: must be finite and above 0", "Equipment.tweezers.CooldownSeconds: must be finite and above 0" },
                Problems(TestDefinitions.Tweezers() with { BaseAmountPerUse = 0, CooldownSeconds = 0 }));
        }

        [Test]
        public void HoldNeedsRate()
        {
            CollectionAssert.AreEqual(
                new[] { "Equipment.handheld-vacuum.BaseRatePerSecond: must be finite and above 0" },
                Problems(TestDefinitions.Tweezers(), TestDefinitions.HandheldVacuum() with { BaseRatePerSecond = 0 }));
        }

        [Test]
        public void AreaNeedsRadius()
        {
            CollectionAssert.AreEqual(
                new[] { "Equipment.lint-roller.BaseRadiusMeters: must be finite and above 0" },
                Problems(TestDefinitions.Tweezers(), TestDefinitions.LintRoller() with { BaseRadiusMeters = 0 }));
        }

        [Test]
        public void StartingToolMustBeInTheCatalog()
        {
            var game = TestDefinitions.Game();
            var level = game.Level with { StartingEquipmentId = new EquipmentId("rake") };
            var problems = ConfigValidator.Validate(game with { Level = level }).Select(p => p.Path + ": " + p.Message);
            CollectionAssert.AreEqual(new[] { "Level.StartingEquipmentId: unknown equipment rake" }, problems);
        }
    }
}
