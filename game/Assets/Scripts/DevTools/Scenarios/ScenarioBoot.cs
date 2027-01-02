using System;
using Golden.Core.Scenarios;
using Golden.Core.Services.Fakes;
using Golden.Runtime.Root;
using UnityEngine;
using UnityEngine.InputSystem;

namespace Golden.DevTools.Scenarios
{
    /// <summary>Runs the scenario named by <c>-scenario &lt;name&gt;</c> in a development player and logs its verdict (docs/specs/11-playground.md rule 3.4).</summary>
    public sealed class ScenarioBoot : MonoBehaviour
    {
        private const string ScenarioFlag = "-scenario";
        private const string QuitFlag = "-quit-on-complete";
        private const int FrameRate = 60;

        [SerializeField] private ScenarioLibrary? library;

        /// <summary>The boot that runs the scenario, on its own object that survives scene reloads.</summary>
        [Unity.Scripting.LifecycleManagement.NoAutoStaticsCleanup]
        private static ScenarioBoot? s_running;

        private string? _name;
        private bool _quit;
        private PlayerScenarioWorld? _world;
        private ScenarioRunner? _runner;

        /// <summary>The scenario's status: <c>RUNNING</c> until it ends, and while no scenario was asked for.</summary>
        public StepStatus Status { get; private set; } = StepStatus.RUNNING;

        /// <summary>The random seed of every scenario run, the simulation world's own.</summary>
        internal const long ScenarioSeed = 1;

        /// <summary>The scenario named on the command line, or null.</summary>
        internal static string? RequestedScenario(string[] args)
        {
            var index = Array.IndexOf(args, ScenarioFlag);
            return index >= 0 && index + 1 < args.Length ? args[index + 1] : null;
        }

        /// <summary>Sets the run up before the first scene loads, so <c>GameRoot</c> starts on an in-memory save and the owner's playground save is never touched.</summary>
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
        private static void PrepareRun()
        {
            if (RequestedScenario(Environment.GetCommandLineArgs()) == null)
            {
                return;
            }

            Application.targetFrameRate = FrameRate;
            Time.captureDeltaTime = 1f / FrameRate;
            Application.runInBackground = true;
            // A batch-mode player never has focus; the scenario's virtual devices must keep working without it.
            InputSystem.settings.backgroundBehavior = InputSettings.BackgroundBehavior.IgnoreFocus;
            var storage = new InMemorySaveStorage();
            GameRoot.SaveStorageOverride = () => storage;
            // The simulation run of a scenario uses SeededRandom(1) (TestDefinitions.Services); the same seed gives the player run the same finds.
            GameRoot.RandomSeedOverride = ScenarioSeed;
        }

        private void Awake()
        {
            var args = Environment.GetCommandLineArgs();
            _name = RequestedScenario(args);
            _quit = Array.IndexOf(args, QuitFlag) >= 0;
        }

        /// <summary>Runs after every component's Update, as the PlayMode scenario test does.</summary>
        private void LateUpdate()
        {
            if (_name == null || Status != StepStatus.RUNNING)
            {
                return;
            }

            if (s_running == null)
            {
                if (library == null || !library.TryGet(_name, out _))
                {
                    Finish(StepStatus.FAILED, -1, "unknown scenario");
                    return;
                }

                // Scenarios reload the scene; the run moves to an object of its own that survives the reloads.
                var host = new GameObject("ScenarioRun");
                DontDestroyOnLoad(host);
                s_running = host.AddComponent<ScenarioBoot>();
                s_running.library = library;
                enabled = false;
                return;
            }

            if (s_running != this)
            {
                enabled = false;
                return;
            }

            if (_runner == null)
            {
                var root = FindAnyObjectByType<GameRoot>();
                if (root == null || root.Session == null || !library!.TryGet(_name, out var scenario))
                {
                    return;
                }

                _world = new PlayerScenarioWorld(() => FindAnyObjectByType<GameRoot>());
                _runner = new ScenarioRunner(scenario, _world);
            }

            var status = _runner.Update(Time.deltaTime);
            if (status != StepStatus.RUNNING)
            {
                Finish(status, _runner.FailedStepIndex, _runner.FailureDetail);
            }
        }

        private void Finish(StepStatus status, int step, string detail)
        {
            Status = status;
            Debug.Log(status == StepStatus.PASSED ? $"[Scenario] PASS {_name}" : $"[Scenario] FAIL {_name} step {step}: {detail}");
            _world?.Dispose();
            _world = null;
            if (_quit)
            {
                Application.Quit(status == StepStatus.PASSED ? 0 : 1);
            }
        }
    }
}
