using System.Collections;
using Golden.Core.Scenarios;
using Golden.DevTools.Scenarios;
using Golden.Runtime.Root;
using Golden.Runtime.Tests.Player;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.TestTools;

namespace Golden.Runtime.Tests.Scenarios
{
    /// <summary>docs/specs/11-playground.md section 8: <c>phase1-loop</c> passes with <see cref="PlayerScenarioWorld"/> in <c>Playground.unity</c>.</summary>
    public sealed class Phase1LoopPlayModeTests : InputTestFixture
    {
        private const int MaxFrames = 60 * 60 * 4;
        private const string LibraryPath = "Assets/DevTools/Scenarios/ScenarioLibrary.asset";

        public override void TearDown()
        {
            Time.timeScale = 1f;
            PlayerTestSupport.RestoreTime();
            GameRoot.RandomSeedOverride = null;
            SaveIsolation.Reset();
            base.TearDown();
        }

        [UnityTest]
        public IEnumerator Phase1LoopPassesWithThePlayer()
        {
            // One storage for the whole run, so newGame's delete and saveAndReload's load act on the same save.
            var storage = new Golden.Core.Services.Fakes.InMemorySaveStorage();
            GameRoot.SaveStorageOverride = () => storage;
            // The simulation run uses SeededRandom(1) (TestDefinitions.Services), so both runs meet the same finds.
            GameRoot.RandomSeedOverride = 1;
            yield return new PlayerTestSupport().Load();
#if UNITY_EDITOR
            var library = UnityEditor.AssetDatabase.LoadAssetAtPath<ScenarioLibrary>(LibraryPath);
#else
            ScenarioLibrary? library = null;
            Assert.Ignore("the scenario library loads through the AssetDatabase, which only the Editor has");
#endif
            Assert.IsTrue(library!.TryGet("phase1-loop", out var scenario));
            using var world = new PlayerScenarioWorld(() => Object.FindAnyObjectByType<GameRoot>());
            var runner = new ScenarioRunner(scenario, world);
            var status = StepStatus.RUNNING;
            for (var frame = 0; frame < MaxFrames && status == StepStatus.RUNNING; frame++)
            {
                yield return null;
                status = runner.Update(Time.deltaTime);
            }

            Assert.AreEqual(StepStatus.PASSED, status, $"step {runner.FailedStepIndex}: {runner.FailureDetail}");
            Debug.Log($"[Scenario] player tweezers {runner.Rates["tweezers"]:0.00} hair/s, lint roller {runner.Rates["lint-roller"]:0.00} hair/s");
        }
    }
}
