using System.Collections;
using Golden.Core.Scenarios;
using Golden.DevTools.Scenarios;
using Golden.Runtime.Root;
using Golden.Runtime.Tests.Player;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;

namespace Golden.Runtime.Tests.Scenarios
{
    /// <summary>docs/specs/11-playground.md section 8: <c>phase1-loop</c> passes on <see cref="SimulationScenarioWorld"/> with the playground definition, built from <c>PlaygroundLevel</c> and the scene's zones and doors.</summary>
    /// <remarks>It loads the scene to collect the zones, which <c>Golden.Config.Tests</c> cannot reach, so it runs in PlayMode, as <c>HairZoneLoadTests</c> does.</remarks>
    public sealed class Phase1LoopSimulationTests
    {
        private const double FrameSeconds = 1.0 / 60.0;
        private const int MaxFrames = 60 * 60 * 5;
        private const string LibraryPath = "Assets/DevTools/Scenarios/ScenarioLibrary.asset";

        [TearDown]
        public void RestoreTime() => PlayerTestSupport.RestoreTime();

        [UnityTest]
        public IEnumerator Phase1LoopPassesOnThePlaygroundDefinition()
        {
            var player = new PlayerTestSupport();
            yield return player.Load();
            var definition = Object.FindAnyObjectByType<GameRoot>().Session!.Definition;
#if UNITY_EDITOR
            var library = UnityEditor.AssetDatabase.LoadAssetAtPath<ScenarioLibrary>(LibraryPath);
#else
            ScenarioLibrary? library = null;
            Assert.Ignore("the scenario library loads through the AssetDatabase, which only the Editor has");
#endif
            Assert.IsNotNull(library, $"{LibraryPath} is missing");
            Assert.IsTrue(library.TryGet("phase1-loop", out var scenario), "the library has no phase1-loop");
            Assert.IsFalse(library.TryGet("no-such-scenario", out _));
            var runner = new ScenarioRunner(scenario, new SimulationScenarioWorld(definition));

            var status = StepStatus.RUNNING;
            for (var frame = 0; frame < MaxFrames && status == StepStatus.RUNNING; frame++)
            {
                status = runner.Update(FrameSeconds);
            }

            Assert.AreEqual(StepStatus.PASSED, status, $"step {runner.FailedStepIndex}: {runner.FailureDetail}");
            Debug.Log($"[Scenario] tweezers {runner.Rates["tweezers"]:0.00} hair/s, lint roller {runner.Rates["lint-roller"]:0.00} hair/s");
        }
    }
}
