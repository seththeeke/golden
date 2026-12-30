using Golden.Core.Economy;
using NUnit.Framework;

namespace Golden.Core.Tests.Economy
{
    public sealed class CoinFormatTests
    {
        [TestCase("0", "0.0 coins")]
        [TestCase("9.57", "9.5 coins")]
        [TestCase("9.99", "9.9 coins")]
        [TestCase("1204", "1,204.0 coins")]
        public void Format(string coins, string expected)
        {
            Assert.AreEqual(expected, CoinFormat.Format(decimal.Parse(coins, System.Globalization.CultureInfo.InvariantCulture), "coins"));
        }

        [Test]
        public void FormatAmountHasNoName()
        {
            Assert.AreEqual("42.3", CoinFormat.FormatAmount(42.35m));
        }
    }
}
