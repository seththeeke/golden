using System.Collections.Generic;
using System.Linq;
using Golden.Core.Persistence;
using Golden.Core.Testing;
using NUnit.Framework;
using UnityEngine;

namespace Golden.Config.Tests
{
    public sealed class PersistenceConfigTests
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
        public void ConvertsThePersistenceValues()
        {
            Assert.AreEqual(TestDefinitions.Persistence(), DefinitionBuilder.Build(_level).Persistence);
        }

        [Test]
        public void ConvertsTheIntervalExactly()
        {
            var config = ConfigFixture.Create<PersistenceConfig>(_created, "OtherPersistence");
            config.Configure(0.1f);
            Assert.AreEqual(new PersistenceDefinition(0.1), config.ToDefinition());
            _balance.ConfigurePersistence(config);
            Assert.AreSame(config, _balance.Persistence);
            Assert.AreEqual(0.1, DefinitionBuilder.Build(_level).Persistence.AutosaveIntervalSeconds);
        }

        [Test]
        public void MissingPersistenceIsReported()
        {
            _balance.ConfigurePersistence(null);
            var error = Assert.Throws<ConfigException>(() => DefinitionBuilder.Build(_level));
            CollectionAssert.AreEqual(new[] { "PlaygroundBalance.persistence: is not set" }, error!.Problems.Select(p => p.Path + ": " + p.Message));
        }
    }
}
