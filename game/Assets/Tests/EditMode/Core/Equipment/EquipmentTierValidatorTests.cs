using System.Collections.Generic;
using System.Linq;
using Golden.Core.Definitions;
using Golden.Core.Equipment;
using Golden.Core.Testing;
using NUnit.Framework;

namespace Golden.Core.Tests.Equipment
{
    /// <summary>The validator rules of docs/specs/16-equipment-tiers.md section 4.1.</summary>
    public sealed class EquipmentTierValidatorTests
    {
        private static string[] Problems(params EquipmentDefinition[] tools)
        {
            var all = new List<EquipmentDefinition> { TestDefinitions.Tweezers() };
            all.AddRange(tools);
            var game = TestDefinitions.Game() with { Equipment = TestDefinitions.Equipment(all.ToArray()), Market = TestDefinitions.Market() };
            return ConfigValidator.Validate(game).Select(p => p.Path + ": " + p.Message).ToArray();
        }

        private static EquipmentDefinition Thrower() => TestDefinitions.PocketBlackHoles();

        [Test]
        public void TheNineUtensilsAndMjolnirAreValid()
        {
            var tools = new List<EquipmentDefinition>(TestDefinitions.Utensils()) { TestDefinitions.Mjolnir() };
            var game = TestDefinitions.Game() with { Equipment = TestDefinitions.Equipment(tools.ToArray()), Market = TestDefinitions.Market() };
            CollectionAssert.IsEmpty(ConfigValidator.Validate(game));
        }

        [TestCase(0)]
        [TestCase(11)]
        public void TierWithinOneAndTen(int tier)
        {
            CollectionAssert.AreEqual(new[] { "Equipment.broom.Tier: must be within 1 and 10" }, Problems(TestDefinitions.Broom() with { Tier = tier }));
        }

        [TestCase(1)]
        [TestCase(10)]
        public void TierOneAndTenAreValid(int tier)
        {
            CollectionAssert.IsEmpty(Problems(TestDefinitions.Broom() with { Tier = tier }));
        }

        [Test]
        public void AThrownToolNeedsArea()
        {
            CollectionAssert.AreEqual(
                new[] { "Equipment.pocket-black-holes.Targeting: needs AREA for a thrown tool" },
                Problems(Thrower() with { Targeting = Targeting.TARGETED }));
        }

        [Test]
        public void AThrownToolNeedsBanking()
        {
            CollectionAssert.AreEqual(
                new[] { "Equipment.pocket-black-holes.BanksHair: needs banking for a thrown tool" },
                Problems(Thrower() with { BanksHair = false }));
        }

        [Test]
        public void AThrownToolNeedsRateCooldownRangeAndRadius()
        {
            CollectionAssert.AreEqual(
                new[]
                {
                    "Equipment.pocket-black-holes.BaseRangeMeters: must be finite and above 0",
                    "Equipment.pocket-black-holes.BaseRatePerSecond: must be finite and above 0",
                    "Equipment.pocket-black-holes.CooldownSeconds: must be finite and above 0",
                    "Equipment.pocket-black-holes.BaseRadiusMeters: must be finite and above 0",
                },
                Problems(Thrower() with { BaseRangeMeters = 0, BaseRatePerSecond = 0, CooldownSeconds = 0, BaseRadiusMeters = 0 }));
        }

        [Test]
        public void AThrownToolNeedsALifetime()
        {
            CollectionAssert.AreEqual(
                new[] { "Equipment.pocket-black-holes.LifetimeSeconds: must be finite and above 0" },
                Problems(Thrower() with { LifetimeSeconds = 0 }));
        }

        [TestCase(0)]
        [TestCase(21)]
        public void MaxActiveWithinOneAndTwenty(int maxActive)
        {
            CollectionAssert.AreEqual(
                new[] { "Equipment.pocket-black-holes.MaxActive: must be within 1 and 20" },
                Problems(Thrower() with { MaxActive = maxActive }));
        }

        [TestCase(1)]
        [TestCase(20)]
        public void MaxActiveOneAndTwentyAreValid(int maxActive)
        {
            CollectionAssert.IsEmpty(Problems(Thrower() with { MaxActive = maxActive }));
        }

        [Test]
        public void AToolThatIsNotThrownHasNoBodies()
        {
            CollectionAssert.AreEqual(
                new[] { "Equipment.shop-vacuum.MaxActive: must be 0 for a tool that is not thrown", "Equipment.shop-vacuum.LifetimeSeconds: must be 0 for a tool that is not thrown" },
                Problems(TestDefinitions.ShopVacuum() with { MaxActive = 3, LifetimeSeconds = 2 }));
        }

        [Test]
        public void ABankingHoldToolIsValid()
        {
            CollectionAssert.IsEmpty(Problems(TestDefinitions.ParticleObliterator()));
            CollectionAssert.IsEmpty(Problems(TestDefinitions.Broom() with { BanksHair = true }));
        }

        [Test]
        public void AZoneClearingToolMayNotBank()
        {
            CollectionAssert.AreEqual(
                new[] { "Equipment.mjolnir.BanksHair: a zone-clearing tool may not bank" },
                Problems(TestDefinitions.Mjolnir() with { BanksHair = true }));
        }
    }
}
