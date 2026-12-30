using System.Collections;
using System.Linq;
using System.Text.RegularExpressions;
using Golden.Config;
using Golden.Core.Testing;
using Golden.Runtime.Root;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;

namespace Golden.Runtime.Tests.Root
{
    /// <summary>docs/specs/01-architecture-and-data-model.md section 8: the composition root.</summary>
    public sealed class GameRootTests
    {
        private static LevelConfig ValidLevel()
        {
            var player = ScriptableObject.CreateInstance<PlayerConfig>();
            player.Configure(TestDefinitions.Player());
            var balance = ScriptableObject.CreateInstance<BalanceProfile>();
            balance.name = "TestBalance";
            balance.Configure(player);
            var level = ScriptableObject.CreateInstance<LevelConfig>();
            level.name = "TestLevel";
            level.Configure("test-level", "Test Level", "test-level", balance);
            RuntimeConfigFixture.Complete(balance, level);
            return level;
        }

        private static GameRoot Start(LevelConfig? level, MonoBehaviour[] consumers, out ConfigErrorScreen screen)
        {
            var go = new GameObject("TestRoot");
            go.SetActive(false);
            screen = go.AddComponent<ConfigErrorScreen>();
            var root = go.AddComponent<GameRoot>();
            root.Configure(level, consumers, screen);
            go.SetActive(true);
            return root;
        }

        [UnityTest]
        public IEnumerator PlaygroundStartsASession()
        {
            LogAssert.Expect(LogType.Log, "[Session] Started level playground");
            yield return SceneManager.LoadSceneAsync("Playground", LoadSceneMode.Single);
            var root = Object.FindAnyObjectByType<GameRoot>();
            Assert.IsNotNull(root);
            Assert.IsNotNull(root.Session);
            Assert.AreEqual("playground", root.Session!.State.LevelId.Value);

            var before = root.Session.State.ActivePlaytimeSeconds;
            for (var i = 0; i < 5; i++)
            {
                yield return null;
            }

            Assert.Greater(root.Session.State.ActivePlaytimeSeconds, before);
        }

        [Test]
        public void MissingBalanceProfileShowsErrorScreen()
        {
            var level = ScriptableObject.CreateInstance<LevelConfig>();
            level.name = "BrokenLevel";
            level.Configure("broken", "Broken", "broken", null);
            LogAssert.Expect(LogType.Error, "[Config] BrokenLevel.startingEquipment: is not set");
            LogAssert.Expect(LogType.Error, "[Config] BrokenLevel.startingContainer: is not set");
            LogAssert.Expect(LogType.Error, "[Config] BrokenLevel.balanceProfile: is not set");

            var root = Start(level, new MonoBehaviour[0], out var screen);

            Assert.IsNull(root.Session);
            CollectionAssert.AreEqual(
                new[] { "BrokenLevel.startingEquipment", "BrokenLevel.startingContainer", "BrokenLevel.balanceProfile" },
                screen.Shown.Select(p => p.Path));
            Object.Destroy(root.gameObject);
        }

        [Test]
        public void MissingLevelAndWrongConsumerAreReported()
        {
            var host = new GameObject("NotAConsumer").AddComponent<BoxCollider>().gameObject.AddComponent<ConfigErrorScreen>();
            LogAssert.Expect(LogType.Error, "[Config] TestRoot.level: is not set");
            LogAssert.Expect(LogType.Error, new Regex(@"^\[Config\] TestRoot\.consumers\[0\]: ConfigErrorScreen does not implement IGameRootConsumer$"));
            LogAssert.Expect(LogType.Error, "[Config] TestRoot.consumers[1]: is not set");

            var root = Start(null, new MonoBehaviour[] { host, null! }, out var screen);

            Assert.IsNull(root.Session);
            Assert.AreEqual(3, screen.Shown.Count);
            Object.Destroy(root.gameObject);
            Object.Destroy(host.gameObject);
        }

        [Test]
        public void InvalidDefinitionIsReported()
        {
            var level = ValidLevel();
            level.Configure("test-level", "", "test-level", level.BalanceProfile);
            LogAssert.Expect(LogType.Error, "[Config] Level.DisplayName: is empty");

            var root = Start(level, new MonoBehaviour[0], out var screen);

            Assert.IsNull(root.Session);
            Assert.AreEqual("Level.DisplayName", screen.Shown.Single().Path);
            Object.Destroy(root.gameObject);
        }

        [Test]
        public void ConsumersReceiveTheSession()
        {
            var consumer = new GameObject("Consumer").AddComponent<RecordingConsumer>();
            LogAssert.Expect(LogType.Log, "[Session] Started level test-level");

            var root = Start(ValidLevel(), new MonoBehaviour[] { consumer }, out var screen);

            Assert.IsNotNull(root.Session);
            Assert.AreSame(root.Session, consumer.Bound.Single());
            CollectionAssert.IsEmpty(screen.Shown);
            Object.Destroy(root.gameObject);
            Object.Destroy(consumer.gameObject);
        }
    }
}
