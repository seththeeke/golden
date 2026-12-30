using Golden.Core.Services;
using Golden.Core.Testing;
using NUnit.Framework;

namespace Golden.Core.Tests.Economy
{
    public sealed class DepositInvariantTests
    {
        [Test]
        public void NoHairIsLostToRounding()
        {
            var session = TestDefinitions.Session();
            var random = new SeededRandom(11);
            var total = 0.0;
            for (var i = 0; i < 1000; i++)
            {
                total += session.Container.Add(random.NextDouble() * (random.NextDouble() < 0.5 ? 0.2 : 100));
                session.Economy.Deposit();
                var wallet = session.State.Wallet;
                Assert.AreEqual(total, ((double)wallet.BalanceCoins * 10) + wallet.CarryHair, 1e-6);
                Assert.Less(wallet.CarryHair, 0.01 * 10);
                Assert.AreEqual(decimal.Floor(wallet.BalanceCoins * 100), wallet.BalanceCoins * 100);
            }
        }
    }
}
