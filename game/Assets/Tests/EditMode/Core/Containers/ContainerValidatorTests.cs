using System.Linq;
using Golden.Core.Containers;
using Golden.Core.Definitions;
using Golden.Core.Ids;
using Golden.Core.Testing;
using NUnit.Framework;

namespace Golden.Core.Tests.Containers
{
    public sealed class ContainerValidatorTests
    {
        private static string[] Problems(GameDefinition game) => ConfigValidator.Validate(game).Select(p => p.Path + ": " + p.Message).ToArray();

        private static GameDefinition With(ContainerDefinition bag) =>
            TestDefinitions.Game() with { Containers = TestDefinitions.Containers(bag), Market = TestDefinitions.Market() };

        [TestCase(0.0)]
        [TestCase(double.NaN)]
        [TestCase(double.PositiveInfinity)]
        public void CapacityFiniteAndAboveZero(double capacity)
        {
            CollectionAssert.AreEqual(new[] { "Container.small-bag.CapacityHair: must be finite and above 0" }, Problems(With(TestDefinitions.SmallBag() with { CapacityHair = capacity })));
        }

        [Test]
        public void TierOneOrMore()
        {
            CollectionAssert.AreEqual(new[] { "Container.small-bag.Tier: must be 1 or more" }, Problems(With(TestDefinitions.SmallBag() with { Tier = 0 })));
        }

        [Test]
        public void DisplayNameNotEmpty()
        {
            CollectionAssert.AreEqual(new[] { "Container.small-bag.DisplayName: is empty" }, Problems(With(TestDefinitions.SmallBag() with { DisplayName = "" })));
        }

        [Test]
        public void ThresholdsWithinRangeAndStrictlyAscending()
        {
            var game = TestDefinitions.Game() with { ContainerRules = new ContainerRules(new[] { 0.0, 0.9, 0.9, 1.1 }) };
            var message = "must be within 0 (exclusive) and 1 and above the previous";
            CollectionAssert.AreEqual(
                new[] { "ContainerRules.WarningThresholds[0]: " + message, "ContainerRules.WarningThresholds[2]: " + message, "ContainerRules.WarningThresholds[3]: " + message },
                Problems(game));
        }

        [Test]
        public void StartingContainerMustBeInTheCatalog()
        {
            var game = TestDefinitions.Game();
            var level = game.Level with { StartingContainerId = new ContainerId("bucket") };
            CollectionAssert.AreEqual(new[] { "Level.StartingContainerId: unknown container bucket" }, Problems(game with { Level = level }));
        }
    }
}
