using Golden.Core.Definitions;
using Golden.Core.Testing;
using NUnit.Framework;
using UnityEngine;

namespace Golden.Config.Tests
{
    public sealed class DefinitionBuilderTests
    {
        private PlayerConfig _player = null!;
        private BalanceProfile _balance = null!;
        private LevelConfig _level = null!;
        private HairWorldConfig _hairWorld = null!;

        [SetUp]
        public void Create()
        {
            _player = ScriptableObject.CreateInstance<PlayerConfig>();
            _player.name = "PlaygroundPlayer";
            _player.Configure(TestDefinitions.Player());
            _balance = ScriptableObject.CreateInstance<BalanceProfile>();
            _balance.name = "PlaygroundBalance";
            _balance.Configure(_player);
            _hairWorld = ScriptableObject.CreateInstance<HairWorldConfig>();
            _hairWorld.name = "PlaygroundHairWorld";
            _hairWorld.Configure(0.1f, 0.01f);
            _balance.ConfigureHair(_hairWorld);
            _level = ScriptableObject.CreateInstance<LevelConfig>();
            _level.name = "PlaygroundLevel";
            _level.Configure("playground", "Playground", "playground", _balance);
            _level.ConfigureRooms(new[] { new RoomEntry("playground", "Playground") });
        }

        [TearDown]
        public void Destroy()
        {
            Object.DestroyImmediate(_level);
            Object.DestroyImmediate(_balance);
            Object.DestroyImmediate(_player);
            Object.DestroyImmediate(_hairWorld);
        }

        [Test]
        public void ConvertsEveryField()
        {
            var definition = DefinitionBuilder.Build(_level);
            Assert.AreEqual(TestDefinitions.Player(), definition.Player);
            Assert.AreEqual("playground", definition.Level.Id.Value);
            Assert.AreEqual("Playground", definition.Level.DisplayName);
            Assert.AreEqual("playground", definition.Level.SaveSlot);
            Assert.AreSame(_player, _balance.Player);
            Assert.AreSame(_balance, _level.BalanceProfile);
        }

        [Test]
        public void ConvertsDistinctValuesToTheirOwnMembers()
        {
            var distinct = new PlayerDefinition(1, 2, 3, 4, 5, 0.6, 7, 8, 9, 10);
            _player.Configure(distinct);
            Assert.AreEqual(distinct, _player.ToDefinition());
        }

        [Test]
        public void MissingBalanceProfileIsReported()
        {
            _level.Configure("playground", "Playground", "playground", null);
            var error = Assert.Throws<ConfigException>(() => DefinitionBuilder.Build(_level));
            CollectionAssert.AreEqual(new[] { new ConfigProblem("PlaygroundLevel.balanceProfile", "is not set") }, error!.Problems);
            StringAssert.Contains("PlaygroundLevel.balanceProfile: is not set", error.Message);
        }

        [Test]
        public void MissingPlayerIsReported()
        {
            _balance.Configure(null);
            var error = Assert.Throws<ConfigException>(() => DefinitionBuilder.Build(_level));
            CollectionAssert.AreEqual(new[] { new ConfigProblem("PlaygroundBalance.player", "is not set") }, error!.Problems);
        }

        [Test]
        public void EveryProblemIsCollectedBeforeThrowing()
        {
            _level.Configure("Not Valid", "Playground", "playground", null);
            var error = Assert.Throws<ConfigException>(() => DefinitionBuilder.Build(_level));
            CollectionAssert.AreEqual(new[]
            {
                new ConfigProblem("PlaygroundLevel.levelId", "invalid id Not Valid"),
                new ConfigProblem("PlaygroundLevel.balanceProfile", "is not set"),
            }, error!.Problems);
        }
    }
}
