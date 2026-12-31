using System.Collections.Generic;
using System.Linq;
using Golden.Core.Testing;
using NUnit.Framework;
using UnityEngine;

namespace Golden.Config.Tests
{
    public sealed class ContainerConfigTests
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

        private string[] Problems() =>
            Assert.Throws<ConfigException>(() => DefinitionBuilder.Build(_level)).Problems.Select(p => p.Path + ": " + p.Message).ToArray();

        [Test]
        public void ToDefinitionConvertsExactly()
        {
            var sack = ConfigFixture.Create<ContainerConfig>(_created, "LaundrySack");
            sack.Configure("laundry-sack", "Laundry Sack", 2, 500);
            Assert.AreEqual(TestDefinitions.LaundrySack(), sack.ToDefinition());
        }

        [Test]
        public void CatalogThresholdsAndStartingContainerConvert()
        {
            var definition = DefinitionBuilder.Build(_level);
            CollectionAssert.AreEqual(new[] { TestDefinitions.SmallBag(), TestDefinitions.LaundrySack() }, definition.Containers.Items);
            CollectionAssert.AreEqual(new[] { 0.75, 0.90, 1.00 }, definition.ContainerRules.WarningThresholds);
            Assert.AreEqual("small-bag", definition.Level.StartingContainerId.Value);
        }

        [Test]
        public void MissingStartingContainerIsReported()
        {
            _level.ConfigureStartingContainer(null);
            CollectionAssert.AreEqual(new[] { "PlaygroundLevel.startingContainer: is not set" }, Problems());
        }

        [Test]
        public void NullInvalidAndDuplicateContainersAreReported()
        {
            var bag = _balance.Containers[0];
            var bad = ConfigFixture.Create<ContainerConfig>(_created, "Bad");
            bad.Configure("Bad Id", "Bad", 1, 10);
            _balance.ConfigureContainers(new[] { bag, bag, bad, null! }, new[] { 1f });
            _level.ConfigureStartingContainer(bad);
            CollectionAssert.AreEqual(
                new[]
                {
                    "PlaygroundBalance.containers[1]: duplicate id small-bag",
                    "PlaygroundBalance.containers[2]: invalid id Bad Id",
                    "PlaygroundBalance.containers[3]: is not set",
                    "PlaygroundLevel.startingContainer: invalid id Bad Id",
                },
                Problems());
        }
    }
}
