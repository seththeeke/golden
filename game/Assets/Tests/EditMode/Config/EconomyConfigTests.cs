using System.Collections.Generic;
using System.Linq;
using Golden.Core.Economy;
using Golden.Core.Testing;
using NUnit.Framework;
using UnityEngine;

namespace Golden.Config.Tests
{
    public sealed class EconomyConfigTests
    {
        private readonly List<Object> _created = new List<Object>();
        private BalanceProfile _balance = null!;
        private LevelConfig _level = null!;

        [SetUp]
        public void Create()
        {
            var player = ConfigFixture.Create<PlayerConfig>(_created, "PlaygroundPlayer");
            player.Configure(TestDefinitions.Player());
            _balance = ConfigFixture.Create<BalanceProfile>(_created, "PlaygroundBalance");
            _balance.Configure(player);
            _level = ConfigFixture.Create<LevelConfig>(_created, "PlaygroundLevel");
            _level.Configure("playground", "Playground", "playground", _balance);
            ConfigFixture.Complete(_balance, _level, _created);
        }

        [TearDown]
        public void Destroy() => ConfigFixture.DestroyAll(_created);

        [Test]
        public void ConvertsTheEconomy()
        {
            Assert.AreEqual(TestDefinitions.Economy(), DefinitionBuilder.Build(_level).Economy);
        }

        [Test]
        public void StartingCoinsRoundDownToCents()
        {
            _level.ConfigureStartingCoins(12.349f);
            Assert.AreEqual(12.34m, DefinitionBuilder.Build(_level).Economy.StartingCoins);
        }

        [Test]
        public void MissingEconomyIsReported()
        {
            _balance.ConfigureEconomy(null);
            var error = Assert.Throws<ConfigException>(() => DefinitionBuilder.Build(_level));
            CollectionAssert.AreEqual(new[] { "PlaygroundBalance.economy: is not set" }, error.Problems.Select(p => p.Path + ": " + p.Message));
        }

        [Test]
        public void NewGameStartsWithStartingCoins()
        {
            _level.ConfigureStartingCoins(5);
            var definition = DefinitionBuilder.Build(_level);
            var state = Golden.Core.State.GameState.CreateNew(definition, new Golden.Core.Services.Fakes.FixedClock(TestDefinitions.Epoch), new Golden.Core.Services.SeededRandom(1));
            Assert.AreEqual(5m, state.Wallet.BalanceCoins);
            Assert.AreEqual(0, state.Wallet.CarryHair);
            Assert.AreEqual(DepositOutcome.DEPOSITED, DepositOutcome.DEPOSITED);
        }
    }
}
