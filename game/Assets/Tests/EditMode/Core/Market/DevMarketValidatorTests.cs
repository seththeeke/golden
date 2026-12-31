using System.Linq;
using Golden.Core.Definitions;
using Golden.Core.Equipment;
using Golden.Core.Market;
using Golden.Core.Testing;
using NUnit.Framework;
using static Golden.Core.Tests.Market.MarketFixture;

namespace Golden.Core.Tests.Market
{
    /// <summary>The validator rules of docs/specs/08-pantry-and-upgrades.md rule 3.4.4 and docs/specs/05-collection-and-equipment.md rule 3.7.3.</summary>
    public sealed class DevMarketValidatorTests
    {
        private static string[] Problems(GameDefinition game) =>
            ConfigValidator.Validate(game).Select(p => p.Path + ": " + p.Message).ToArray();

        private static string[] Problems(params IMarketOffer[] offers) =>
            Problems(TestDefinitions.DevGame() with { Market = TestDefinitions.Market(offers) });

        private static ProbeOffer DevProbe(string id, decimal[] costs, params Prerequisite[] prerequisites) =>
            new ProbeOffer(CommonOf(id, 0, costs, prerequisites) with { DevOnly = true });

        [Test]
        public void TheDevGameWithAFreeMjolnirIsValid()
        {
            CollectionAssert.IsEmpty(Problems(TestDefinitions.DevGame()));
            CollectionAssert.IsEmpty(Problems(TestDefinitions.DevGame() with { DevMarketPriceCoins = 0m }));
        }

        [Test]
        public void ADevOnlyCostIsAWholeNumberOfZeroOrMore()
        {
            CollectionAssert.AreEqual(
                new[]
                {
                    "Market[dev]: cost 0 must be a whole number of 0 or more",
                    "Market[dev]: cost 1 must be a whole number of 0 or more",
                },
                Problems(DevProbe("dev", Costs(-1, 0.5m, 0, 3))));
        }

        [Test]
        public void AnOfferThatIsNotDevOnlyMayNotRequireADevOnlyOne()
        {
            var probe = new ProbeOffer(CommonOf("probe", 0, Costs(1), Needs("dev")));
            var devChild = DevProbe("dev-child", Costs(0), Needs("dev"));
            CollectionAssert.AreEqual(new[] { "Market[probe]: prerequisite 0 names dev-only offer dev" }, Problems(probe, devChild, DevProbe("dev", Costs(0))));
        }

        [TestCase(-1)]
        [TestCase(1.5)]
        public void TheDevPriceIsAWholeNumberOfZeroOrMore(double price)
        {
            CollectionAssert.AreEqual(
                new[] { "Market.DevMarketPriceCoins: must be a whole number of 0 or more" },
                Problems(TestDefinitions.DevGame() with { DevMarketPriceCoins = (decimal)price }));
        }

        [Test]
        public void AZoneClearingToolMustBeAClickTool()
        {
            var hold = TestDefinitions.Mjolnir() with { Activation = Activation.HOLD };
            var game = TestDefinitions.DevGame() with
            {
                Equipment = TestDefinitions.Equipment(TestDefinitions.Tweezers(), TestDefinitions.LintRoller(), hold),
                Market = TestDefinitions.Market(),
            };
            CollectionAssert.AreEqual(new[] { "Equipment.mjolnir.ClearsZone: needs a CLICK tool" }, Problems(game));
        }

        [Test]
        public void AZoneClearingToolStillNeedsReach()
        {
            var game = TestDefinitions.DevGame() with
            {
                Equipment = TestDefinitions.Equipment(TestDefinitions.Tweezers(), TestDefinitions.Mjolnir() with { BaseRangeMeters = 0 }),
                Market = TestDefinitions.Market(),
            };
            CollectionAssert.AreEqual(new[] { "Equipment.mjolnir.BaseRangeMeters: must be finite and above 0" }, Problems(game));
        }
    }
}
