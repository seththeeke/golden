using System.Linq;
using Golden.Core.Definitions;
using Golden.Core.Market;
using Golden.Core.Testing;
using NUnit.Framework;
using static Golden.Core.Tests.Market.MarketFixture;

namespace Golden.Core.Tests.Market
{
    public sealed class MarketValidatorTests
    {
        private static string[] Problems(params IMarketOffer[] offers)
        {
            var game = TestDefinitions.Game() with { Market = TestDefinitions.Market(offers) };
            return ConfigValidator.Validate(game).Select(p => p.Path + ": " + p.Message).ToArray();
        }

        [Test]
        public void ThePlaygroundOffersAndBiggerTweezersAreValid()
        {
            CollectionAssert.IsEmpty(ConfigValidator.Validate(TestDefinitions.Game()));
            CollectionAssert.IsEmpty(Problems(
                TestDefinitions.BuyLintRoller(), TestDefinitions.BuyLaundrySack(), TestDefinitions.ComfySlippers(),
                TestDefinitions.LongReach(), TestDefinitions.WideSweep(), TestDefinitions.BiggerTweezers()));
        }

        [Test]
        public void DisplayNameAndCategoryNotEmpty()
        {
            var probe = new ProbeOffer(CommonOf("probe", 0, Costs(1)) with { DisplayName = "", Category = " " });
            CollectionAssert.AreEqual(new[] { "Market[probe]: display name is empty", "Market[probe]: category is empty" }, Problems(probe));
        }

        [Test]
        public void AtLeastOneCost()
        {
            CollectionAssert.AreEqual(new[] { "Market[probe]: has no cost" }, Problems(Probe("probe")));
        }

        [Test]
        public void EachCostIsAWholeNumberAboveZero()
        {
            CollectionAssert.AreEqual(
                new[]
                {
                    "Market[probe]: cost 0 must be a whole number above 0",
                    "Market[probe]: cost 1 must be a whole number above 0",
                    "Market[probe]: cost 2 must be a whole number above 0",
                },
                Problems(Probe("probe", 0, 1.5m, -1, 2)));
        }

        [Test]
        public void PrerequisitesNameOtherExistingOffersWithinTheirLevels()
        {
            var probe = new ProbeOffer(CommonOf("probe", 0, Costs(1), Needs("probe"), Needs("ghost"), Needs("other", 0), Needs("other", 3), Needs("other", 2)));
            CollectionAssert.AreEqual(
                new[]
                {
                    "Market[probe]: prerequisite 0 names the offer itself",
                    "Market[probe]: prerequisite 1 names unknown offer ghost",
                    "Market[probe]: prerequisite 2 level must be within 1 and 2",
                    "Market[probe]: prerequisite 3 level must be within 1 and 2",
                },
                Problems(probe, Probe("other", 1, 1)));
        }

        [Test]
        public void ATwoOfferCycleIsReportedOnce()
        {
            var a = new ProbeOffer(CommonOf("a", 0, Costs(1), Needs("b")));
            var b = new ProbeOffer(CommonOf("b", 0, Costs(1), Needs("a")));
            var c = new ProbeOffer(CommonOf("c", 0, Costs(1), Needs("a")));
            CollectionAssert.AreEqual(new[] { "Market: prerequisite cycle through a" }, Problems(a, b, c));
        }

        [Test]
        public void AChainWithoutACycleIsValid()
        {
            var a = new ProbeOffer(CommonOf("a", 0, Costs(1), Needs("b"), Needs("c")));
            var b = new ProbeOffer(CommonOf("b", 0, Costs(1), Needs("c")));
            CollectionAssert.IsEmpty(Problems(a, b, Probe("c", 1)));
        }

        [Test]
        public void APlugInProblemIsReportedAtItsPathAfterTheCommonRules()
        {
            var probe = new ProbeOffer(CommonOf("probe", 0, Costs(1)) with { DisplayName = "" });
            probe.Problem = "is broken";
            CollectionAssert.AreEqual(new[] { "Market[probe]: display name is empty", "Market[probe]: is broken" }, Problems(probe));
        }
    }
}
