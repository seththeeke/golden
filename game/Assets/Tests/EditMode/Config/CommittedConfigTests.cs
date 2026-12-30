using System.Linq;
using Golden.Core.Definitions;
using NUnit.Framework;
using UnityEditor;

namespace Golden.Config.Tests
{
    public sealed class CommittedConfigTests
    {
        [Test]
        public void EveryLevelConfigBuildsAndValidates()
        {
            var paths = AssetDatabase.FindAssets("t:LevelConfig", new[] { "Assets/Config" }).Select(AssetDatabase.GUIDToAssetPath).ToArray();
            CollectionAssert.Contains(paths, "Assets/Config/Playground/PlaygroundLevel.asset");
            foreach (var path in paths)
            {
                var definition = DefinitionBuilder.Build(AssetDatabase.LoadAssetAtPath<LevelConfig>(path));
                CollectionAssert.IsEmpty(ConfigValidator.Validate(definition), path);
            }
        }

        [Test]
        public void PlaygroundHudThresholdsAndMessagesAreValid()
        {
            var hud = AssetDatabase.LoadAssetAtPath<HudConfig>("Assets/Config/Playground/PlaygroundHud.asset");
            Assert.IsNotNull(hud);
            Assert.Greater(hud.MessageSeconds, 0f);
            Assert.Greater(hud.MaxMessages, 0);
            Assert.Greater(hud.ContainerAmberAt, 0f);
            Assert.Less(hud.ContainerAmberAt, hud.ContainerRedAt);
            Assert.LessOrEqual(hud.ContainerRedAt, 1f);
        }

        [Test]
        public void PlaygroundOffersTheLaundrySack()
        {
            var definition = DefinitionBuilder.Build(AssetDatabase.LoadAssetAtPath<LevelConfig>("Assets/Config/Playground/PlaygroundLevel.asset"));
            var sack = definition.Containers[new Golden.Core.Ids.ContainerId("laundry-sack")];
            Assert.AreEqual("Laundry Sack", sack.DisplayName);
            Assert.AreEqual(500, sack.CapacityHair);
        }

        [Test]
        public void PlaygroundPlayerMatchesTestDefinitions()
        {
            var player = AssetDatabase.LoadAssetAtPath<PlayerConfig>("Assets/Config/Playground/PlaygroundPlayer.asset");
            Assert.AreEqual(Golden.Core.Testing.TestDefinitions.Player(), player.ToDefinition());
        }
    }
}
