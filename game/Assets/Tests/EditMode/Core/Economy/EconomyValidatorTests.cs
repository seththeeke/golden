using System.Linq;
using Golden.Core.Definitions;
using Golden.Core.Economy;
using Golden.Core.Testing;
using NUnit.Framework;

namespace Golden.Core.Tests.Economy
{
    public sealed class EconomyValidatorTests
    {
        private static string[] Problems(EconomyDefinition economy) =>
            ConfigValidator.Validate(TestDefinitions.Game() with { Economy = economy }).Select(p => p.Path + ": " + p.Message).ToArray();

        [TestCase(0.0)]
        [TestCase(double.NaN)]
        [TestCase(double.PositiveInfinity)]
        public void HairPerCoinFiniteAndAboveZero(double rate)
        {
            CollectionAssert.AreEqual(new[] { "Economy.HairPerCoin: must be finite and above 0" }, Problems(TestDefinitions.Economy() with { HairPerCoin = rate }));
        }

        [TestCase("-1")]
        [TestCase("0.005")]
        public void StartingCoinsAtLeastZeroInCents(string coins)
        {
            var economy = TestDefinitions.Economy() with { StartingCoins = decimal.Parse(coins, System.Globalization.CultureInfo.InvariantCulture) };
            CollectionAssert.AreEqual(new[] { "Economy.StartingCoins: must be at least 0 and a multiple of 0.01" }, Problems(economy));
        }

        [Test]
        public void CurrencyNameNotEmpty()
        {
            CollectionAssert.AreEqual(new[] { "Economy.CurrencyName: is empty" }, Problems(TestDefinitions.Economy() with { CurrencyName = " " }));
        }
    }
}
