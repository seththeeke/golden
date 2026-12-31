using System.Collections.Generic;
using System.Linq;
using Golden.Core.Testing;
using NUnit.Framework;
using UnityEngine;

namespace Golden.Config.Tests
{
    public sealed class EquipmentConfigTests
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
            foreach (var tool in new[] { TestDefinitions.Tweezers(), TestDefinitions.LintRoller(), TestDefinitions.HandheldVacuum(), TestDefinitions.BackpackVacuum() })
            {
                var config = ConfigFixture.Create<EquipmentConfig>(_created, tool.DisplayName);
                config.Configure(tool);
                Assert.AreEqual(tool, config.ToDefinition());
            }
        }

        [Test]
        public void TheCatalogAndStartingToolConvert()
        {
            var definition = DefinitionBuilder.Build(_level);
            CollectionAssert.AreEqual(new[] { TestDefinitions.Tweezers(), TestDefinitions.LintRoller() }, definition.Equipment.Items);
            Assert.AreEqual("tweezers", definition.Level.StartingEquipmentId.Value);
        }

        [Test]
        public void DuplicateInvalidAndMissingToolsAreReported()
        {
            var again = ConfigFixture.Create<EquipmentConfig>(_created, "Again");
            again.Configure(TestDefinitions.Tweezers());
            var bad = ConfigFixture.Create<EquipmentConfig>(_created, "Bad");
            bad.Configure(TestDefinitions.Tweezers());
            bad.Configure("Bad Id", "Bad", "", 1, default, default, 1, 0, 1, 0, 1);
            _balance.ConfigureEquipment(new[] { _balance.Equipment[0], again, bad, null! });
            CollectionAssert.AreEqual(
                new[] { "PlaygroundBalance.equipment[1]: duplicate id tweezers", "PlaygroundBalance.equipment[2]: invalid id Bad Id", "PlaygroundBalance.equipment[3]: is not set" },
                Problems());
        }

        [Test]
        public void MissingStartingEquipmentIsReported()
        {
            _level.ConfigureStartingEquipment(null);
            CollectionAssert.AreEqual(new[] { "PlaygroundLevel.startingEquipment: is not set" }, Problems());
        }

        [Test]
        public void InvalidStartingEquipmentIdIsReported()
        {
            var bad = ConfigFixture.Create<EquipmentConfig>(_created, "Bad");
            bad.Configure("Bad Id", "Bad", "", 1, default, default, 1, 0, 1, 0, 1);
            _level.ConfigureStartingEquipment(bad);
            CollectionAssert.AreEqual(new[] { "PlaygroundLevel.startingEquipment: invalid id Bad Id" }, Problems());
        }
    }
}
