using System.Collections.Generic;
using System.Linq;
using Golden.Core.Definitions;
using Golden.Core.Finds;
using Golden.Core.Testing;
using NUnit.Framework;
using UnityEngine;

namespace Golden.Config.Tests
{
    /// <summary>docs/specs/32-hair-finds.md sections 4.2 and 5.</summary>
    public sealed class FindsConfigTests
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
        public void TheDefaultsBuildTheTestDefinition()
        {
            Assert.AreEqual(TestDefinitions.Finds(), DefinitionBuilder.Build(_level).Finds);
        }

        [Test]
        public void ThePlaygroundAssetHoldsTheSpecValues()
        {
#if UNITY_EDITOR
            var asset = UnityEditor.AssetDatabase.LoadAssetAtPath<FindsConfig>("Assets/Config/Playground/PlaygroundFinds.asset");
            Assert.IsNotNull(asset, "PlaygroundFinds.asset");
            Assert.AreEqual(TestDefinitions.Finds(), asset!.ToDefinition());
            foreach (var path in new[] { "Assets/Config/Playground/PlaygroundBalance.asset", "Assets/Config/House/HouseBalance.asset" })
            {
                Assert.AreSame(asset, UnityEditor.AssetDatabase.LoadAssetAtPath<BalanceProfile>(path).Finds, path);
            }
#endif
        }

        [Test]
        public void CoinValuesRoundDownToACent()
        {
            var config = ConfigFixture.Create<FindsConfig>(_created, "OtherFinds");
            config.Configure(50, 0.04f, 0.01f, 1.239f, 10.5f, 30, 0.9f, 1.5f);
            var definition = config.ToDefinition();
            Assert.AreEqual(1.23m, definition.CoinValue);
            Assert.AreEqual(10.5m, definition.BundleValue);
        }

        [Test]
        public void MissingFindsIsReported()
        {
            _balance.ConfigureFinds(null);
            var error = Assert.Throws<ConfigException>(() => DefinitionBuilder.Build(_level));
            CollectionAssert.AreEqual(new[] { "PlaygroundBalance.finds: is not set" }, error!.Problems.Select(p => p.Path + ": " + p.Message));
        }

        [TestCase(0, 0.04, 0.01, 1, 10, 30, 0.9, 1.5, "Finds.HairPerRoll")]
        [TestCase(50, 0.04, 0.01, 1, 10, 0, 0.9, 1.5, "Finds.FirstCoinHair")]
        [TestCase(50, 0.04, 0.01, 1, 10, 30, 0, 1.5, "Finds.PopSeconds")]
        [TestCase(50, 0.04, 0.01, 1, 10, 30, 0.9, -1, "Finds.MagnetMeters")]
        [TestCase(50, -0.1, 0.01, 1, 10, 30, 0.9, 1.5, "Finds.CoinChance")]
        [TestCase(50, 0.04, -0.01, 1, 10, 30, 0.9, 1.5, "Finds.BundleChance")]
        [TestCase(50, 0.6, 0.5, 1, 10, 30, 0.9, 1.5, "Finds")]
        [TestCase(50, 0.04, 0.01, 0, 10, 30, 0.9, 1.5, "Finds.CoinValue")]
        [TestCase(50, 0.04, 0.01, 1, 0.001, 30, 0.9, 1.5, "Finds.BundleValue")]
        public void InvalidValuesAreReported(double perRoll, double coin, double bundle, double coinValue, double bundleValue, double first, double pop, double magnet, string path)
        {
            var finds = new FindsDefinition(perRoll, coin, bundle, (decimal)coinValue, (decimal)bundleValue, first, pop, magnet);
            var problems = ConfigValidator.Validate(TestDefinitions.Game() with { Finds = finds });
            CollectionAssert.AreEqual(new[] { path }, problems.Select(p => p.Path));
        }
    }
}
