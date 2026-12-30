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
        public void PlaygroundPlayerMatchesTestDefinitions()
        {
            var player = AssetDatabase.LoadAssetAtPath<PlayerConfig>("Assets/Config/Playground/PlaygroundPlayer.asset");
            Assert.AreEqual(Golden.Core.Testing.TestDefinitions.Player(), player.ToDefinition());
        }
    }
}
