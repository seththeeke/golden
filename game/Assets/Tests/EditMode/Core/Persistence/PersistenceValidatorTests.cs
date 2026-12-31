using System.Linq;
using Golden.Core.Definitions;
using Golden.Core.Persistence;
using Golden.Core.Testing;
using NUnit.Framework;

namespace Golden.Core.Tests.Persistence
{
    public sealed class PersistenceValidatorTests
    {
        [Test]
        public void TestDefinitionsAutosaveEverySixtySeconds()
        {
            Assert.AreEqual(new PersistenceDefinition(60), TestDefinitions.Persistence());
            Assert.AreEqual(TestDefinitions.Persistence(), TestDefinitions.Game().Persistence);
            CollectionAssert.IsEmpty(ConfigValidator.Validate(TestDefinitions.Game()));
        }

        [TestCase(0)]
        [TestCase(-1)]
        [TestCase(double.NaN)]
        [TestCase(double.PositiveInfinity)]
        public void AutosaveIntervalMustBeFiniteAndAboveZero(double seconds)
        {
            var definition = TestDefinitions.Game() with { Persistence = new PersistenceDefinition(seconds) };
            CollectionAssert.AreEqual(
                new[] { "Persistence.AutosaveIntervalSeconds: must be finite and above 0" },
                ConfigValidator.Validate(definition).Select(p => p.Path + ": " + p.Message));
        }
    }
}
